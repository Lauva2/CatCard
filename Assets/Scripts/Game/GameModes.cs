using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CatCard.UI;
using UnityEngine;

namespace CatCard
{
    public sealed partial class GameManager
    {
        internal PracticeSession Practice { get; private set; }
        internal ReplaySession Replay { get; private set; }
        internal float PlaybackSpeed => Replay?.Speed ?? 1;
        internal CardDeck Deck => deckHandle.Result.GetComponent<CardDeck>();
        private RummyRound resultRound;
        private int[] resultOrder;
        private HandSort resultSorting;
        private bool showingMove, singleStep;
        private float advanceIn;

        private async Task OpenTable(bool resume, bool returnFromReplay)
        {
            if (returnFromReplay) Round = resultRound;
            else if (Practice != null) Round = Practice.Round;
            else if (Replay != null) Round = Replay.Round;
            else if (resume)
            {
                if (!Progress.TryContinue(out var saved)) throw new InvalidOperationException("Invalid checkpoint");
                Round = saved;
            }
            else Round = Progress.NewRound();

            var hud = UI.OpenAsync<GameHudUI>();
            if (Replay != null)
            {
                var bar = await UI.OpenAsync<ReplayBarUI>(Replay);
                bar.Step += StepReplay;
                bar.Exit += ExitReplay;
                await hud;
                DisplayReplayPosition();
                return;
            }

            await Task.WhenAll(hud, UI.OpenAsync<HandUI>(), UI.CreateAsync<StockUI>());
            Table.BeginRound(Round);
            if (returnFromReplay)
            {
                Table.RestoreOrder(resultOrder, resultSorting);
                resultRound = null;
                resultOrder = null;
                await UI.OpenAsync<ResultUI>();
            }
            else if (Practice != null)
            {
                Table.RestoreOrder(Practice.Order, Practice.Sorting);
                await UI.OpenAsync<PracticeBarUI>();
            }
            else if (resume) Table.RestoreOrder(Progress.Order, Progress.Sorting);
            else
            {
                if (!string.IsNullOrEmpty(departure.id))
                {
                    Progress.CompanionId = departure.id;
                    Progress.AlternatePortrait = departure.alternate;
                    departure = default;
                }
                SaveRound();
            }
            Refresh();
        }

        internal void EditPractice()
        {
            if (Phase == GamePhase.Menu && !IsBlocked || Practice != null && Ready)
                ShowPopup<PracticeSetupUI>();
        }

        internal void ClosePracticeSetup() => UI.Hide<PracticeSetupUI>();

        internal void StartPractice(PracticeSession session)
        {
            if (session == null || Phase == GamePhase.Loading || !UI.IsOpen<PracticeSetupUI>()) return;
            Practice = session;
            Transition(GameScene, false);
        }

        private bool CanPractice => Practice != null && Ready && !Table.Holding;

        internal void PracticeUndo()
        {
            if (CanPractice && Practice.Undo()) DisplayPracticePosition();
        }

        internal void PracticeRedo()
        {
            if (CanPractice && Practice.Redo()) DisplayPracticePosition();
        }

        internal void PracticeRestart()
        {
            if (CanPractice && Practice.Restart()) DisplayPracticePosition();
        }

        private void DisplayPracticePosition()
        {
            Table.BeginRound(Round);
            Table.RestoreOrder(Practice.Order, Practice.Sorting);
            Refresh();
        }

        internal void PracticeBest()
        {
            if (!CanPractice || !Practice.SelectBest()) return;
            Table.RefreshSelection();
            Sound.Grab();
            Refresh();
        }

        internal void ReplayList()
        {
            if (Phase == GamePhase.Menu && UI.IsOpen<RecordUI>()) ShowPopup<ReplayListUI>();
        }

        internal void CloseReplayList() => UI.Hide<ReplayListUI>();

        internal void ReplayResult(bool bestOnly)
        {
            if (Phase == GamePhase.Results)
                StartReplay(Progress.Replays.Latest?.Open(bestOnly, Round.Stage));
        }

        internal void StartReplay(ReplaySession session)
        {
            if (session == null || Replay != null || Phase == GamePhase.Loading) return;
            if (Phase == GamePhase.Results)
            {
                // The last stage has no checkpoint. Keep the exact result in
                // memory so closing a replay never repeats the win or its rewards.
                resultRound = Round;
                resultOrder = new List<int>(Table.HandOrder).ToArray();
                resultSorting = Table.Sorting;
            }
            else if (Phase != GamePhase.Menu || !UI.IsOpen<ReplayListUI>()) return;
            Replay = session;
            Transition(GameScene, false);
        }

        private void ExitReplay()
        {
            if (Replay == null || Phase != GamePhase.Playing) return;
            // Exit is always available, including halfway through counting.
            if (counting != null) StopCoroutine(counting);
            counting = null;
            Replay = null;
            Transition(resultRound == null ? MenuScene : GameScene, false, returnFromReplay: true);
        }

        private void DisplayReplayPosition()
        {
            Round = Replay.Round;
            showingMove = singleStep = false;
            advanceIn = .55f;
            Table.BeginRound(Round);
            Refresh();
            UI.Find<ReplayBarUI>().Refresh();
        }

        private void StepReplay(int direction)
        {
            if (Phase != GamePhase.Playing || Replay == null || Table.Busy) return;
            if (direction > 0)
            {
                singleStep = Replay.HasNext;
                advanceIn = 0;
            }
            else if (direction == 0 ? Replay.Restart() : Replay.Back()) DisplayReplayPosition();
        }

        private void UpdateReplay()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { ExitReplay(); return; }
            if (Table.Busy || !Replay.HasNext || !singleStep && !Replay.Playing) return;
            advanceIn -= Time.unscaledDeltaTime * PlaybackSpeed;
            if (advanceIn > 0) return;
            bool nextStage = Replay.NextStage;
            bool swap = Replay.NextIsSwap;
            if (!showingMove && !nextStage)
            {
                showingMove = true;
                int mask = Replay.NextMask;
                if (swap && mask == 0) mask = (1 << Math.Min(Round.Hand.Count, Round.Pile.Count)) - 1;
                Round.SelectMask(mask);
                Table.RefreshSelection();
                Sound.Grab();
                advanceIn = swap ? .42f : .72f;
                return;
            }

            showingMove = singleStep = false;
            if (!Replay.Forward()) { ExitReplay(); return; }
            if (nextStage) { DisplayReplayPosition(); return; }
            if (swap) Sound.Release(Table.Surface);
            Table.Resolve();
            Refresh();
            UI.Find<ReplayBarUI>().Refresh();
            advanceIn = .65f;
        }
    }
}

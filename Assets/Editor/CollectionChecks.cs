using System;
using System.IO;
using System.Linq;
using CatCard.UI;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.UI;

namespace CatCard.EditorTools
{
    internal static class CollectionChecks
    {
        internal static void Validate()
        {
            ValidateViews();
            ValidatePractice();
            ValidateCollection();
        }

        private static void Check(bool pass, string message)
        {
            if (!pass) throw new InvalidDataException(message);
        }

        private static T Panel<T>(string name, UILayer layer) where T : UIBase
        {
            string path = "Assets/Prefabs/UI/" + name + ".prefab";
            var panel = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<T>();
            var group = AddressableAssetSettingsDefaultObject.Settings;
            Check(panel && panel.Layer == layer && group.FindAssetEntry(AssetDatabase.AssetPathToGUID(path))?.address == "UI/" + name,
                "Missing view, layer or address: " + name);
            return panel;
        }

        private static void ValidateViews()
        {
            var setup = Panel<PracticeSetupUI>("PracticeSetup", UILayer.Pop);
            Check(setup.start && setup.clear && setup.example && setup.dismiss && setup.chooseHand && setup.chooseTable &&
                setup.locations.Length == RummyRound.Locations.Length && setup.cards.Length == RummyRules.DeckSize &&
                setup.cards.All(c => c) && setup.cards.Distinct().Count() == setup.cards.Length, "Practice card editor");
            var practice = Panel<PracticeBarUI>("PracticeBar", UILayer.Common);
            Check(practice.undo && practice.redo && practice.restart && practice.edit && practice.best, "Practice controls");
            var list = Panel<ReplayListUI>("ReplayList", UILayer.Pop);
            Check(list.dismiss && list.empty && list.rows.Length == ReplayBook.Capacity &&
                list.rows.All(row => row.full && row.best && row.score), "Replay entries");
            var bar = Panel<ReplayBarUI>("ReplayBar", UILayer.Common);
            Check(bar.previous && bar.next && bar.toggle && bar.speed && bar.exit && bar.progress, "Replay controls");

            var book = Panel<AlbumUI>("Album", UILayer.Pop);
            var award = Panel<AchievementUI>("Achievement", UILayer.Top);
            Check(book.tabs.Length == 3 && book.spreads.Length == 3 && book.dismiss &&
                book.cats.Take(3).Select(cat => cat.rank).SequenceEqual(new[] { 11, 12, 13 }) &&
                book.cats.All(cat => cat.select && cat.portrait && !string.IsNullOrWhiteSpace(cat.nickname)) &&
                book.suits.Length == RummyRules.SuitCount, "Court portraits");
            Check(book.prints.Length == CollectionProgress.StyleCount && book.face && book.reverse &&
                book.faceHeader && book.backHeader && book.cats.All(cat => !cat.story.Contains("\\n")) &&
                book.prints.All(option => option.front && option.back && option.faceMark && option.backMark),
                "Independent front and back controls");
            Check(book.seals.Length == CollectionProgress.AwardCount && book.seals.All(s => s.design && s.select) &&
                award.designs.SequenceEqual(book.seals.Select(s => s.design)) && !award.ticket.blocksRaycasts &&
                !award.GetComponentsInChildren<Graphic>(true).Any(x => x.raycastTarget), "Non-blocking achievement ticket");

            var deck = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Cards/Deck.prefab").GetComponent<CardDeck>();
            for (int i = 0; i < book.prints.Length; i++)
            {
                Check(deck.SkinFront(i) && deck.SkinBack(i), "Missing skin " + i);
                if (i == 0) continue;
                Check(deck.Skin(i).paper && deck.Skin(i).inks.Length == RummyRules.SuitCount &&
                    deck.SkinFront(i) != deck.SkinFront(0) && deck.SkinBack(i) != deck.SkinBack(0), "Print plates " + i);
            }
        }

        private static void ValidatePractice()
        {
            var sample = PracticeSession.Example();
            var round = sample.Round;
            Check(round.IsPractice && sample.Best.Total == 93 && sample.SelectBest() && round.Selected == 25 &&
                round.Score == 0, "Practice solution should select without spending a turn");
            var reversed = round.Hand.AsEnumerable().Reverse().ToArray();
            sample.Remember(reversed, HandSort.Manual);
            Check(round.Play() && round.Score == 93 && sample.Undo() && round.Selected == 25 &&
                sample.Order.SequenceEqual(reversed) && sample.Redo() && round.Score == 93 &&
                sample.Restart() && round.Score == 0, "Restore score, selection and fan in practice");

            var data = new PlayerProgress();
            data.Remember(round, round.Hand, HandSort.Manual);
            data.RecordPlay(round, round.Hand);
            Check(!data.CanContinue && data.Plays == 0 && data.Replays.Count == 0, "Practice must stay out of progress");
            Check(!PracticeSession.TryCreate(0, new[] { 0, 1 }, new[] { 2 }, out _, out _) &&
                !PracticeSession.TryCreate(0, new[] { 0, 1, 2 }, new[] { 1 }, out _, out _), "Reject invalid custom boards");

            Check(PracticeSession.TryCreate(2, Array.Empty<int>(), new[] { 51, 49, 50 }, out var court, out _) &&
                court.Best.Total == 92 && court.Order[0] == 51, "Custom JQK order and points");
            Check(PracticeSession.TryCreate(0, Enumerable.Range(0, 51).ToArray(), new[] { 51 }, out var full, out _) &&
                full.SelectBest() && full.Round.Play() && full.Round.Hand.Count == 0 && !full.Round.CanSwap &&
                full.Round.Status == RoundStatus.Playing && full.Best == null && full.Undo(), "Practice final card");
        }

        private static int Record(CollectionProgress book, RummyRound round, params int[] actions)
        {
            int awards = 0;
            foreach (int action in actions)
            {
                round.SelectMask(Math.Abs(action));
                if (action < 0) Check(round.Swap(), "Invalid test exchange");
                else
                {
                    int[] before = round.Hand.AsEnumerable().Reverse().ToArray();
                    Check(round.Play(), "Invalid test play");
                    awards |= book.Record(round, before);
                }
            }
            return awards;
        }

        private static void ValidateCollection()
        {
            var book = new CollectionProgress { Front = 5, Back = 6 };
            var round = new RummyRound();
            Check(Record(book, round, -37, 255) == 6 && round.Score == 522 &&
                book.Times(11, 3) == 1 && book.High(12) == 522 && book.Finishes(13) == 1 &&
                book.Times(5, 0) == 0, "Simultaneous awards, only fresh cards counted");
            Check(Record(book, new RummyRound(), -37, 255) == 0 && book.Times(12, 3) == 2,
                "Repeated wins count without repeating a seal");
            Check(Record(book, new RummyRound(false, 66), 161, -66, 16, 82) == 1, "Pass by exactly nine");
            Check(Record(book, new RummyRound(false, 17), -200, 146, -97, 3, -137, 216) == 8,
                "Two melds change type in one turn");
            Check(book.Earn(Achievement.SleepingCat) != 0 && book.Earn(Achievement.SleepingCat) == 0,
                "Sleeping kitten award occurs once");
            var loaded = JsonUtility.FromJson<CollectionProgress>(JsonUtility.ToJson(book));
            loaded.Restore();
            Check(loaded.EarnedCount == 5 && loaded.Front == 5 && loaded.Back == 6 &&
                loaded.Times(12, 3) == book.Times(12, 3), "Restore collection, usage and mixed prints");

            var replays = new ReplayBook();
            replays.Remember(round, round.Hand, HandSort.Manual);
            var single = replays.Latest.Open(true);
            Check(single.Length == 1 && single.NextMask == 255 && single.Forward() && single.Round.Score == 522 &&
                single.Back() && single.Round.Score == 0 && !single.HasPrevious, "Best hand begins after the exchange");
        }
    }
}

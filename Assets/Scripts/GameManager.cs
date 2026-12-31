using System;
using System.Collections;
using System.Threading.Tasks;
using CatCard.UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace CatCard
{
    public enum GamePhase { Loading, Menu, Playing, Results }

    [DefaultExecutionOrder(-100), RequireComponent(typeof(UIManager), typeof(TableAudio))]
    public sealed partial class GameManager : MonoBehaviour
    {
        private const string MenuScene = "MainMenu", GameScene = "MainGame";
        public static GameManager Instance { get; private set; }
        public GamePhase Phase { get; private set; }
        public UIManager UI { get; private set; }
        public TableAudio Sound { get; private set; }
        public RummyRound Round { get; private set; }
        public CardTable Table { get; private set; }
        internal PlayerProgress Progress { get; private set; }
        public bool AcceptingInput => Phase == GamePhase.Menu || Phase == GamePhase.Playing && Replay == null;
        public bool IsBlocked => OtherPopup || UI.IsOpen<CompanionAlbumUI>();
        private bool OtherPopup => Phase == GamePhase.Loading || popupPending ||
                                 UI.IsOpen<PauseUI>() || UI.IsOpen<RulesUI>() || UI.IsOpen<ResultUI>() ||
                                 UI.IsOpen<SoundUI>() || UI.IsOpen<RecordUI>() || UI.IsOpen<NewGameUI>() ||
                                 UI.IsOpen<AlbumUI>() || UI.IsOpen<PracticeSetupUI>() || UI.IsOpen<ReplayListUI>();
        private Coroutine counting;
        internal bool IsCounting => counting != null;
        internal bool Ready => Replay == null && Phase == GamePhase.Playing && Round.Status == RoundStatus.Playing &&
                               !IsBlocked && Table && !Table.Busy;
        private AsyncOperationHandle<GameObject> deckHandle;
        private bool popupPending;
        internal bool PopupPending => popupPending;
        internal string SelectedCompanionId => Progress.CompanionId;
        internal bool SelectedAlternate => Progress.AlternatePortrait;
        private (string id, bool alternate) departure;
        private static bool enterTable;
        private float saveAt = float.PositiveInfinity;

        internal static void BootFromTable()
        {
            enterTable = true;
            SceneManager.LoadScene(MenuScene);
        }

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Progress = PlayerProgress.Load(Application.persistentDataPath);
            // The returning menu also contains a manager. Only the surviving one owns input.
            GetComponentInChildren<EventSystem>(true).gameObject.SetActive(true);
            Sound = GetComponent<TableAudio>();
            UI = GetComponent<UIManager>();
            UI.Register<MainMenuUI>("UI/MainMenu");
            UI.Register<CompanionAlbumUI>("UI/CompanionAlbum");
            UI.Register<GameHudUI>("UI/GameHud");
            UI.Register<HandUI>("UI/Hand");
            UI.Register<StockUI>("UI/Stock");
            UI.Register<PauseUI>("UI/Pause");
            UI.Register<RulesUI>("UI/Rules");
            UI.Register<ResultUI>("UI/Result");
            UI.Register<RecordUI>("UI/Record");
            UI.Register<SoundUI>("UI/Sound");
            UI.Register<NewGameUI>("UI/NewGame");
            UI.Register<CurtainUI>("UI/Curtain");
            UI.Register<PracticeSetupUI>("UI/PracticeSetup");
            UI.Register<PracticeBarUI>("UI/PracticeBar");
            UI.Register<ReplayListUI>("UI/ReplayList");
            UI.Register<ReplayBarUI>("UI/ReplayBar");
            UI.Register<AlbumUI>("UI/Album");
            UI.Register<AchievementUI>("UI/Achievement");
        }

        private void Start()
        {
            if (Instance != this) return;
            bool direct = enterTable;
            enterTable = false;
            Transition(direct ? GameScene : MenuScene, !direct, direct && Progress.CanContinue);
        }

        public void StartGame()
        {
            if (Phase == GamePhase.Menu && !IsBlocked) ShowPopup<CompanionAlbumUI>();
        }

        internal void DepartWithCompanion(string id, bool alternate)
        {
            if (Phase != GamePhase.Menu || OtherPopup || !UI.IsOpen<CompanionAlbumUI>() ||
                string.IsNullOrEmpty(id)) return;
            // The current checkpoint still owns its companion until the new table is ready.
            departure = (id, alternate);
            if (Progress.CanContinue) ShowPopup<NewGameUI>();
            else Transition(GameScene, false);
        }

        internal void ConfirmNewGame()
        {
            if (Phase == GamePhase.Menu && UI.IsOpen<NewGameUI>() && !string.IsNullOrEmpty(departure.id))
                Transition(GameScene, false);
        }

        internal void RequestQuit()
        {
            if (Phase == GamePhase.Menu && !IsBlocked) ShowPopup<NewGameUI>(NewGameUI.Prompt.Quit);
        }

        internal void ContinueGame()
        {
            if (Phase == GamePhase.Menu && !IsBlocked && Progress.CanContinue)
                Transition(GameScene, false, true);
        }

        internal void Records()
        {
            if (Phase == GamePhase.Menu && !IsBlocked) ShowPopup<RecordUI>();
        }

        internal void AudioSettings()
        {
            if ((Phase == GamePhase.Menu && !OtherPopup) || UI.IsOpen<PauseUI>())
                ShowPopup<SoundUI>();
        }

        public void ReturnToMenu()
        {
            if (Phase != GamePhase.Playing && Phase != GamePhase.Results) return;
            if (Replay != null) { ExitReplay(); return; }
            Practice = null;
            Transition(MenuScene, false);
        }

        private async void Transition(string scene, bool boot, bool resume = false, bool returnFromReplay = false)
        {
            FlushSave();
            Phase = GamePhase.Loading;
            try
            {
                if (!deckHandle.IsValid()) deckHandle = Addressables.LoadAssetAsync<GameObject>(CardDeck.Address);
                var cover = await UI.OpenAsync<CurtainUI>();
                if (!this) return;
                await cover.Fade(1, boot ? 0 : .14f);
                UI.CloseAll(typeof(CurtainUI));
                Round = null;
                if (!boot)
                {
                    var request = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
                    while (!request.isDone) await Task.Yield();
                }
                while (!deckHandle.IsDone) await Task.Yield();
                if (!this) return;
                if (deckHandle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException("Card deck load failed", deckHandle.OperationException);
                var deck = deckHandle.Result.GetComponent<CardDeck>();
                Table = FindObjectOfType<CardTable>();
                if (!Table || !deck || deck.Count != RummyRules.DeckSize)
                    throw new InvalidOperationException("Missing CardTable or incomplete CardDeck");
                bool menu = scene == MenuScene;
                Table.Initialize(this, deck, menu);
                if (menu)
                {
                    await UI.OpenAsync<MainMenuUI>();
                    if (returnFromReplay)
                    {
                        await UI.OpenAsync<RecordUI>();
                        await UI.OpenAsync<ReplayListUI>();
                    }
                }
                else await OpenTable(resume, returnFromReplay);
                if (!this) return;
                await cover.Fade(0, .20f);
                UI.Hide<CurtainUI>();
                Phase = menu ? GamePhase.Menu : returnFromReplay ? GamePhase.Results : GamePhase.Playing;
            }
            catch (Exception e)
            {
                if (!this) return;
                Debug.LogException(e);
                UI.Find<CurtainUI>()?.Fail();
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= saveAt) FlushSave();
            if (Phase == GamePhase.Loading) return;
            if (Replay != null)
            {
                UpdateReplay();
                return;
            }
            if (pendingAwards != 0) ShowPendingAchievement();
            if (Practice != null && Ready && !Table.Holding &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
            {
                if (Input.GetKeyDown(KeyCode.Z)) PracticeUndo();
                else if (Input.GetKeyDown(KeyCode.Y)) PracticeRedo();
            }
            if (!popupPending && Input.GetKeyDown(KeyCode.Escape))
            {
                if (UI.IsOpen<AlbumUI>()) UI.Hide<AlbumUI>();
                else if (UI.IsOpen<PracticeSetupUI>()) ClosePracticeSetup();
                else if (UI.IsOpen<ReplayListUI>()) CloseReplayList();
                else if (UI.IsOpen<NewGameUI>()) UI.Hide<NewGameUI>();
                else if (UI.IsOpen<RecordUI>()) UI.Hide<RecordUI>();
                else if (UI.IsOpen<SoundUI>()) UI.Hide<SoundUI>();
                else if (UI.IsOpen<CompanionAlbumUI>()) UI.Hide<CompanionAlbumUI>();
                else if (UI.IsOpen<RulesUI>()) UI.Hide<RulesUI>();
                else if (UI.IsOpen<PauseUI>()) UI.Hide<PauseUI>();
                else if (Phase == GamePhase.Playing && !Table.Busy)
                {
                    if (Table.Holding) Table.CancelGesture();
                    else if (Round.Selected != 0) ClearSelection();
                    else Pause();
                }
            }
            if (Phase == GamePhase.Playing && Round.Status != RoundStatus.Playing && !Table.Busy && !IsBlocked)
            {
                Phase = GamePhase.Results;
                if (Round.Status == RoundStatus.Passed) Sound.Victory();
                ShowPopup<ResultUI>();
            }
        }

        private async void ShowPopup<T>(object data = null) where T : UIBase
        {
            if (popupPending || Phase == GamePhase.Loading) return;
            popupPending = true;
            Table?.CancelGesture();
            try { await UI.OpenAsync<T>(data); }
            catch (Exception e) { Debug.LogException(e); }
            finally { popupPending = false; }
        }

        public void Rules()
        {
            if ((Phase == GamePhase.Menu && !IsBlocked) || UI.IsOpen<PauseUI>() || Ready)
                ShowPopup<RulesUI>();
        }

        public void Pause() { if (Ready) ShowPopup<PauseUI>(); }

        internal void InspectStock(bool show)
        {
            // Preloaded on entry to MainGame. Hiding supersedes a pending open.
            if (show && Ready) _ = UI.OpenAsync<StockUI>();
            else UI.Hide<StockUI>();
        }

        public void Toggle(int card)
        {
            if (!Ready) return;
            Round.Toggle(card);
            if (Round.IsSelected(card)) Sound.Grab(); else Sound.Release(Table.Surface);
            Table.RefreshSelection();
            OrderChanged();
            Refresh();
        }

        public void ClearSelection()
        {
            if (!Ready) return;
            Round.Clear();
            Sound.Release(Table.Surface);
            Table.RefreshSelection();
            OrderChanged();
            Refresh();
        }

        public void Hint()
        {
            if (!Ready) return;
            if (!Round.CanExtend)
            {
                if (!Round.CanPlay) Table.Reject();
                return;
            }
            Round.SelectHint();
            Table.RefreshSelection();
            Sound.Grab();
            OrderChanged();
            Refresh();
        }

        public void Submit()
        {
            if (!Ready) return;
            if (Round.CanRedraw) { Exchange(); return; }
            if (!Round.Play()) { Table.Reject(); return; }
            CompletePlay();
        }

        internal void SubmitTo(int card, int target)
        {
            if (!Ready) return;
            if (!Round.Play(card, target)) { Table.Reject(); return; }
            CompletePlay();
        }

        private void CompletePlay()
        {
            if (Practice == null) QueueAchievements(Progress.RecordPlay(Round, Table.HandOrder));
            Table.Resolve();
            SaveRound();
            Refresh();
        }

        internal void PlayLanded()
        {
            if (!IsCounting && Phase == GamePhase.Playing) counting = StartCoroutine(CountPlay());
        }

        private IEnumerator CountPlay()
        {
            try
            {
                var hud = UI.Find<GameHudUI>();
                if (hud) yield return hud.CountPlay();
                Table.DealRefill();
                if (hud) yield return hud.BankScore();
            }
            finally { counting = null; }
        }

        public void Exchange()
        {
            if (!Ready) return;
            if (!Round.Swap(Round.CanRedraw)) { Table.Reject(); return; }
            Sound.Release(Table.Surface);
            Table.Resolve();
            SaveRound();
            Refresh();
        }

        public void Next()
        {
            if (Phase != GamePhase.Results) return;
            if (Round.Status == RoundStatus.Failed) Round.Retry();
            else if (Round.Stage == RummyRound.Locations.Length - 1) Round = Progress.NewRound();
            else Round.Advance();
            ResumeRound();
        }

        public void Retry()
        {
            if (Phase != GamePhase.Playing || Table.Busy || Replay != null) return;
            if (Practice != null)
            {
                UI.Hide<PauseUI>();
                PracticeRestart();
                return;
            }
            Round.Retry();
            ResumeRound();
        }

        private void ResumeRound()
        {
            UI.Hide<ResultUI>();
            UI.Hide<PauseUI>();
            Phase = GamePhase.Playing;
            Table.BeginRound(Round);
            SaveRound();
            Refresh();
        }

        // Selections, sorting and slider movements may arrive in quick bursts.
        // Commit the final state once. Actual plays and deals save immediately.
        internal void OrderChanged()
        {
            if (Replay != null || Round == null) return;
            if (Practice != null)
            {
                Practice.Remember(Table.HandOrder, Table.Sorting);
                return;
            }
            Progress.Remember(Round, Table.HandOrder, Table.Sorting);
            saveAt = Time.unscaledTime + .25f;
        }

        private void SaveRound()
        {
            OrderChanged();
            FlushSave();
        }

        internal void SetSound(int music, int effects, bool mute)
        {
            Progress.Music = Mathf.Clamp(music, 0, 100);
            Progress.Effects = Mathf.Clamp(effects, 0, 100);
            Progress.Muted = mute;
            Sound.ApplyMix(Progress);
            UI.Find<MainMenuUI>()?.RefreshSound();
            UI.Find<PauseUI>()?.RefreshSound();
            saveAt = Time.unscaledTime + .25f;
        }

        internal void FlushSave()
        {
            if (float.IsPositiveInfinity(saveAt)) return;
            saveAt = Progress.Save(Application.persistentDataPath) ? float.PositiveInfinity : Time.unscaledTime + 15;
        }

        private void OnApplicationPause(bool paused) { if (paused) FlushSave(); }
        private void OnApplicationFocus(bool focused) { if (!focused) FlushSave(); }
        private void OnApplicationQuit() => FlushSave();

        public void Refresh()
        {
            UI.Find<GameHudUI>()?.Refresh();
            UI.Find<HandUI>()?.Refresh();
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (deckHandle.IsValid()) Addressables.Release(deckHandle);
        }
    }
}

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
    public sealed class GameManager : MonoBehaviour
    {
        private const string MenuScene = "MainMenu", GameScene = "MainGame";
        public static GameManager Instance { get; private set; }
        public GamePhase Phase { get; private set; }
        public UIManager UI { get; private set; }
        public TableAudio Sound { get; private set; }
        public RummyRound Round { get; private set; }
        public CardTable Table { get; private set; }
        public bool AcceptingInput => Phase == GamePhase.Menu || Phase == GamePhase.Playing;
        public bool IsBlocked => Phase == GamePhase.Loading || popupPending ||
                                 UI.IsOpen<PauseUI>() || UI.IsOpen<RulesUI>() || UI.IsOpen<ResultUI>();
        internal bool IsCounting { get; private set; }
        internal bool Ready => Phase == GamePhase.Playing && Round.Status == RoundStatus.Playing &&
                               !IsBlocked && Table && !Table.Busy;
        private AsyncOperationHandle<GameObject> deckHandle;
        private bool popupPending;
        private static bool enterTable;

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
            // The returning menu also contains a manager. Only the surviving one owns input.
            GetComponentInChildren<EventSystem>(true).gameObject.SetActive(true);
            Sound = GetComponent<TableAudio>();
            UI = GetComponent<UIManager>();
            UI.Register<MainMenuUI>("UI/MainMenu");
            UI.Register<GameHudUI>("UI/GameHud");
            UI.Register<HandUI>("UI/Hand");
            UI.Register<StockUI>("UI/Stock");
            UI.Register<PauseUI>("UI/Pause");
            UI.Register<RulesUI>("UI/Rules");
            UI.Register<ResultUI>("UI/Result");
            UI.Register<CurtainUI>("UI/Curtain");
        }

        private void Start()
        {
            if (Instance != this) return;
            bool direct = enterTable;
            enterTable = false;
            Transition(direct ? GameScene : MenuScene, !direct);
        }

        public void StartGame()
        {
            if (Phase == GamePhase.Menu && !IsBlocked) Transition(GameScene, false);
        }

        public void ReturnToMenu()
        {
            if (Phase == GamePhase.Playing || Phase == GamePhase.Results) Transition(MenuScene, false);
        }

        private async void Transition(string scene, bool boot)
        {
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
                    await UI.OpenAsync<MainMenuUI>();
                else
                {
                    Round = new RummyRound();
                    await Task.WhenAll(UI.OpenAsync<GameHudUI>(), UI.OpenAsync<HandUI>(), UI.CreateAsync<StockUI>());
                    Table.BeginRound(Round);
                    Refresh();
                }
                if (!this) return;
                await cover.Fade(0, .20f);
                UI.Hide<CurtainUI>();
                Phase = menu ? GamePhase.Menu : GamePhase.Playing;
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
            if (Phase == GamePhase.Loading) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (UI.IsOpen<RulesUI>()) UI.Hide<RulesUI>();
                else if (UI.IsOpen<PauseUI>()) UI.Hide<PauseUI>();
                else if (Phase == GamePhase.Playing && !Table.Busy)
                {
                    if (Table.Dragging) Table.CancelGesture();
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

        private async void ShowPopup<T>() where T : UIBase
        {
            if (popupPending || Phase == GamePhase.Loading) return;
            popupPending = true;
            Table?.CancelGesture();
            try { await UI.OpenAsync<T>(); }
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
            Refresh();
        }

        public void ClearSelection()
        {
            if (!Ready) return;
            Round.Clear();
            Sound.Release(Table.Surface);
            Table.RefreshSelection();
            Refresh();
        }

        public void Hint()
        {
            if (!Ready) return;
            if (Round.Selected == 0) Round.SelectHint(); else Round.Clear();
            Table.RefreshSelection();
            Sound.Grab();
            Refresh();
        }

        public void Submit()
        {
            if (!Ready) return;
            if (Round.CanRedraw) { Exchange(); return; }
            if (!Round.Play()) { Table.Reject(); return; }
            Table.Resolve();
            Refresh();
        }

        internal void PlayLanded()
        {
            if (!IsCounting) StartCoroutine(CountPlay());
        }

        private IEnumerator CountPlay()
        {
            IsCounting = true;
            try
            {
                var hud = UI.Find<GameHudUI>();
                if (hud) yield return hud.CountPlay();
                Table.DealRefill();
                if (hud) yield return hud.BankScore();
            }
            finally { IsCounting = false; }
        }

        public void Exchange()
        {
            if (!Ready) return;
            if (!Round.Swap(Round.CanRedraw)) { Table.Reject(); return; }
            Sound.Release(Table.Surface);
            Table.Resolve();
            Refresh();
        }

        public void Next()
        {
            if (Phase != GamePhase.Results) return;
            if (Round.Status == RoundStatus.Failed) Round.Retry();
            else if (Round.Stage == 2) Round = new RummyRound(false);
            else Round.Advance();
            ResumeRound();
        }

        public void Retry()
        {
            if (Phase != GamePhase.Playing || Table.Busy) return;
            Round.Retry();
            ResumeRound();
        }

        private void ResumeRound()
        {
            UI.Hide<ResultUI>();
            UI.Hide<PauseUI>();
            Phase = GamePhase.Playing;
            Table.BeginRound(Round);
            Refresh();
        }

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

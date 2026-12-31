using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatCard
{
    public enum HandSort { Manual, Rank, Suit }

    public sealed partial class CardTable : MonoBehaviour
    {
        [SerializeField] private Camera tableCamera;
        [SerializeField] private Light sunlight;
        [SerializeField] private Tabletop[] tabletops;
        [Header("Hand feel • 1600 × 900")]
        [SerializeField, Range(0, 8)] private float hoverDegrees = 4.8f;
        [SerializeField, Range(0, 12)] private float tiltDegrees = 6.5f;
        [SerializeField, Range(.08f, .45f)] private float pickupDelay = .2f;
        [SerializeField, Range(.02f, .09f)] private float selectTime = .036f;
        [SerializeField, Range(20, 75)] private float selectionRise = 50;
        [SerializeField, Range(.035f,.2f)] private float settleTime = .074f;
        [SerializeField, Range(.01f,.09f)] private float dragFollow = .031f;
        [SerializeField, Range(.15f,.5f)] private float dealDuration = .34f;
        [SerializeField, Range(3, 30)] private float dragThreshold = 10;
        [SerializeField, Range(.5f, 1.6f)] private float speed = 1;

        [Header("Fan")]
        [SerializeField, Range(145, 185)] private float cardWidth = 170f;
        [SerializeField, Range(108, 162)] private float handSpacing = 132f;
        [SerializeField, Range(.5f, 5)] private float fanDegrees = 3.65f;
        [SerializeField, Range(.02f, .09f)] private float dealInterval = .055f;

        private readonly CardView[] cards = new CardView[RummyRules.DeckSize], deck = new CardView[7];
        private const float StockDuration = .47f;
        private float stockAge = StockDuration;
        private float stockDwell;
        private const float InspectDelay = .22f;
        private readonly CardView[] tableViews = new CardView[RummyRules.DeckSize];
        private readonly CardView[] previews = new CardView[RummyRules.DeckSize];
        private int previewCount, ghostCount;
        private const float GhostDuration = .62f;
        private float ghostAge;
        private ulong related, borrowable;
        private float breathTime;
        internal ScoredPlay Preview { get; private set; }
        internal bool Proposing { get; private set; }
        private readonly List<int> order = new List<int>(8);
        private readonly List<int> faceUp = new List<int>(RummyRules.DeckSize);
        private readonly CardPose[] tablePoses = new CardPose[RummyRules.DeckSize];
        private ulong inFlight;
        private float openFanIn;
        private bool scoring;
        private float scoreShade;
        private readonly bool[] present = new bool[RummyRules.DeckSize];
        private readonly bool[] wasInHand = new bool[RummyRules.DeckSize];
        private readonly BoardLayout board = new BoardLayout();
        private static readonly int[] Showcase = { 36, 24, 51 }; // ♦J, ♥Q, ♣K
        private Tabletop environment;
        private GameManager game;
        private CardDeck gallery;
        private RummyRound round;
        private bool isMenu;
        private int hovered = -1, pressed = -1;
        private int lookingAt = -1;
        private float dwell;
        private bool dragging;
        private const float RockTime = .26f;
        private float hoverAge, pressedAt;
        private float cooling, travel, dragRoll, dragLean, gather;
        private int grip, grabSlot, gapSlot;
        private bool inserting, magnetic;
        private float gapX;
        private float dragWidth;
        private Vector2 origin, lastPointer, dragOffset, cursor, tilt, dragAnchor;
        private static float Scale => Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        private static Vector2 Center => new Vector2(Screen.width, Screen.height) * .5f;
        private static readonly CardPose Stack = new CardPose(623, 167, 112, .41f, -5, 0, 180);
        public bool Busy => cooling > 0 || game && game.IsCounting;
        internal bool PlayingCards => inFlight != 0;
        internal TableTap Surface => environment.tap;
        internal bool WasPlayed(int id) => wasInHand[id];
        internal Vector2 CountCard(int id, ScoreBeat beat, out float tagScale, out bool below)
        {
            scoring = true;
            bool compact = board.Rows > 1;
            cards[id].CountPoints(new ScoreMotion(beat, compact: compact));
            if (beat.Cue == ScoreCue.Card) cards[id].ReactToScore();
            var pose = tablePoses[id];
            pose.Location.x -= pose.CoveredEdge;
            // Use the empty space outside the rows. Allow for the card's
            // upward motion and keep the tag clear of the score counter.
            tagScale = Mathf.Clamp(pose.Width / 100, .74f, compact ? .78f : 1);
            below = compact && pose.Location.y < board.Height(board.Rows - 1) + .3f * pose.Width;
            if (below) return new Vector2(pose.Location.x, pose.Location.y - .61f * pose.Width - 23 * tagScale);
            bool topRow = pose.Location.y > board.Height(0) - .3f * pose.Width;
            if (!topRow)
            {
                // An interior row has no open edge. Stay between the two
                // printed corner indices instead of covering either rank.
                tagScale = .66f;
                return new Vector2(pose.Location.x, pose.Location.y + 5);
            }
            float top = pose.Location.y + .68f * pose.Width;
            return new Vector2(pose.Location.x, Mathf.Min(297 - 22 * tagScale, top + 39 * tagScale));
        }

        internal void CountGroups(ScoreBeat beat)
        {
            var cue = beat.Cue;
            bool typeBonus = cue == ScoreCue.Run || cue == ScoreCue.Set;
            bool allCards = typeBonus || beat.Tier == ScoreTier.Chord;
            int accents = 0, played = RummyRules.Count(round.LastPlay.Mask);
            foreach (var group in round.LastPlay.Groups)
            {
                if (typeBonus && RummyRules.IsRun(group) != (cue == ScoreCue.Run)) continue;
                int fresh = 0;
                foreach (int id in group) if (WasPlayed(id)) fresh++;
                if (fresh == 0 || (cue == ScoreCue.Formation && fresh < 3)) continue;

                // The type bonus includes the whole meld. During a large award
                // the old cards can move with it but only the new cards light up.
                int count = allCards ? group.Length : fresh;
                int index = 0;
                foreach (int id in group)
                {
                    bool added = WasPlayed(id);
                    if (!allCards && !added) continue;
                    float position = count > 1 ? (float)index / (count - 1) : .5f;
                    var motion = new ScoreMotion(beat, position, board.Rows > 1, typeBonus || added);
                    // Two reflections for the entire hand, however many melds it contains.
                    int edge = 0;
                    if (added && motion.Gilded)
                    {
                        accents++;
                        edge = accents == 1 ? 1 : accents == played ? -1 : 0;
                    }
                    cards[id].CountPoints(motion, edge);
                    index++;
                }
            }
        }

        public IReadOnlyList<int> HandOrder => order;
        public bool Dragging => dragging;
        internal bool Holding => pressed >= 0;
        public HandSort Sorting { get; private set; }
        // The top of a raised card can already overlap the drop zone.
        private bool OverTable => dragging && cursor.y > -24 && cursor.y - origin.y > dragThreshold;

        private void Awake() => SetSurface(0);

        private void Start()
        {
            // An artist may press Play while editing MainGame. Use the same boot path as a build.
            if (!GameManager.Instance && gameObject.scene.name == "MainGame")
                GameManager.BootFromTable();
        }

        public void Initialize(GameManager manager, CardDeck prefab, bool menu)
        {
            game = manager;
            gallery = prefab;
            isMenu = menu;
            if (menu) game.Sound.SetSurface(environment.lighting);
            if (!menu)
            {
                for (int i = 0; i < deck.Length; i++)
                {
                    var view = deck[i] = Spawn(0);
                    view.CastShadow = i == 0;
                    view.FollowTime = .029f;
                    view.Snap(StockPose(i));
                    view.name = "Deck " + i;
                }
                return;
            }
            for (int i = 0; i < Showcase.Length; i++)
            {
                int id = Showcase[i];
                CardView v = Get(id);
                var pose = CoverPose(i, false);
                v.Snap(new CardPose(377, -124, 276, .54f + i * .13f, 9, 0, 180));
                v.Fly(pose, i * .066f, .48f, .82f);
            }
            Lock(.70f);
        }

        private void SetSurface(int stage)
        {
            var next = tabletops[stage];
            if (next == environment) return;
            foreach (var table in tabletops)
                if (table != next) table.gameObject.SetActive(false);
            environment = next;
            environment.Show(sunlight, tableCamera.aspect);
        }

        private CardView Spawn(int id)
        {
            var v = Instantiate(gallery[id], transform);
            v.BindPrint(gallery, game.Progress.Collection.Front, game.Progress.Collection.Back);
            v.name = "Card " + RummyRules.Name(v.CardId);
            v.FollowTime = settleTime;
            return v;
        }

        internal void RefreshPrints()
        {
            var style = game.Progress.Collection;
            foreach (var view in cards) if (view) view.BindPrint(gallery, style.Front, style.Back);
            foreach (var view in deck) if (view) view.BindPrint(gallery, style.Front, style.Back);
            foreach (var view in previews)
                if (view && view.Active) view.BindPrint(gallery, style.Front, style.Back);
        }

        private CardView Get(int id)
        {
            if (!cards[id]) cards[id] = Spawn(id);
            if (!cards[id].Active) cards[id].gameObject.SetActive(true);
            return cards[id];
        }

        public void BeginRound(RummyRound play)
        {
            round = play;
            SetSurface(round.Stage);
            environment.SetProgress(round.Score, round.Target, false);
            game.Sound.SetSurface(environment.lighting);
            order.Clear();
            Sorting = HandSort.Manual;
            inFlight = 0;
            scoring = false;
            scoreShade = 0;
            foreach (var card in cards) if (card) card.gameObject.SetActive(false);
            Arrange(true);
        }

        // Called directly after BeginRound, while the opening deal is still in the stock.
        internal void RestoreOrder(int[] handOrder, HandSort mode)
        {
            ApplyOrder(handOrder, mode);
            for (int i = 0; i < order.Count; i++) cards[order[i]].Target = HandPose(i);
        }

        private void ApplyOrder(int[] handOrder, HandSort mode)
        {
            if (handOrder == null || handOrder.Length != order.Count ||
                mode < HandSort.Manual || mode > HandSort.Suit) return;
            ulong seen = 0;
            foreach (int id in handOrder)
            {
                if (!order.Contains(id) || (seen & (1UL << id)) != 0) return;
                seen |= 1UL << id;
            }
            order.Clear();
            order.AddRange(handOrder);
            Sorting = mode;
            SortSlots();
        }

        public void RefreshSelection()
        {
            // A continued round deals the real board first. Showing the
            // proposal now would leave impressions of cards still in stock.
            if (cooling > 0) return;
            related = 0;
            int mask = round.RelatedMask;
            borrowable = round.BorrowableMask;
            for (int i = 0; i < round.Hand.Count; i++)
            {
                int id = round.Hand[i];
                if ((mask & (1 << i)) != 0) related |= 1UL << id;
                var view = cards[id];
                bool chosen = round.IsSelected(id) ||
                              game.Replay != null && round.CanRedraw && i < round.Pile.Count;
                if (chosen && !view.Chosen) view.SelectKick();
                view.Chosen = chosen;
            }
            if (game.Replay != null)
            {
                if (game.Replay.NextIsSwap) return;
                aim = game.Replay.NextTarget;
                UpdatePreview(game.Replay.NextDrag);
            }
            else UpdatePreview();
        }

        // Only the fan order changes. The solver's bit mask always indexes
        // round.Hand, even while the cards slide into their new slots.
        internal void SortHand(HandSort mode)
        {
            if (isMenu || Busy || pressed >= 0) return;
            for (int i = 0; i < order.Count; i++) cards[order[i]].StartSort(i);
            Sorting = mode;
            SortSlots();
            game.Sound.Sort();
            game.OrderChanged();
        }

        private void SortSlots()
        {
            if (Sorting == HandSort.Rank) order.Sort(ByRank);
            else if (Sorting == HandSort.Suit) order.Sort(); // Card ID = suit * 13 + rank - 1.
        }

        private static int ByRank(int a, int b)
        {
            int byRank = RummyRules.Rank(a).CompareTo(RummyRules.Rank(b));
            return byRank != 0 ? byRank : a.CompareTo(b);
        }

        public void Resolve() => Arrange(false);

        private void Lock(float time)
        {
            cooling = time;
            CancelGesture();
        }

        private void Arrange(bool opening)
        {
            LookAt(-1);
            ClearPreview();
            related = borrowable = 0;
            breathTime = 0;
            faceUp.Clear();
            System.Array.Clear(tableViews, 0, tableViews.Length);
            System.Array.Clear(present, 0, present.Length);
            System.Array.Clear(wasInHand, 0, wasInHand.Length);
            foreach (int id in order) wasInHand[id] = true;
            // Deal into the vacated slots in stock order. Cards that the player
            // arranged by hand stay in place through a swap or a refill.
            int leaving = 0;
            for (int i = 0; i < order.Count; i++)
            {
                if (round.Hand.Contains(order[i])) continue;
                if (leaving < round.Drawn.Count)
                    order[i] = round.Drawn[leaving];
                else order.RemoveAt(i--);
                leaving++;
            }
            foreach (int id in round.Hand) if (!order.Contains(id)) order.Add(id);
            // Reapply the recorded order before placing survivors or starting
            // the refill. Retargeting them afterwards would open gaps mid-score.
            if (game.Replay != null) ApplyOrder(game.Replay.Order, game.Replay.Sorting);
            else SortSlots();

            // Table cards make room first. Played cards settle ahead of the refill.
            cooling = 0;
            LayoutBoard(round.Table, opening ? BoardChange.Deal : BoardChange.Resolve);
            // The save already needs the final hand order. Until the refill flies in,
            // centre just the surviving cards, without gaps for the unseen draws.
            int pending = inFlight != 0 ? round.Drawn.Count : 0;
            openFanIn = pending > 0 ? float.PositiveInfinity : 0;
            int kept = 0;
            float refill = opening ? .185f : .14f + leaving * .013f;
            if (inFlight != 0 && round.Status != RoundStatus.Playing) cooling += .45f * speed;
            if (opening || inFlight == 0) game.Sound.Shuffle();
            int draw = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int id = order[i];
                if (wasInHand[id])
                {
                    present[id] = true;
                    var view = cards[id];
                    view.Chosen = false;
                    view.Pointer = default;
                    view.FollowTime = settleTime;
                    view.Target = pending > 0 ? FanPose(kept++, order.Count - pending) : HandPose(i);
                    continue;
                }
                if (inFlight != 0)
                {
                    Get(id).gameObject.SetActive(false);
                    present[id] = true;
                    continue;
                }
                float delay = refill + draw++ * (opening ? dealInterval : .042f);
                Place(id, HandPose(i), delay, dealDuration, 1.18f + .06f * i);
            }

            stockAge = StockDuration;
            for (int i = 0; i < deck.Length; i++)
            {
                deck[i].gameObject.SetActive(round.Pile.Count > 0);
                deck[i].Target = StockPose(i);
            }

            int returning = 0;
            for (int id = 0; id < cards.Length; id++)
            {
                var v = cards[id];
                if (!v || !v.Active || present[id]) continue;
                v.Chosen = false;
                float delay = returning++ * .039f;
                v.Fly(Stack, delay, .31f, 1.62f);
                cooling = Mathf.Max(cooling, delay + .31f);
            }
            Lock(cooling + .025f);
        }

        internal void DealRefill()
        {
            scoring = false;
            bool passed = round.Status == RoundStatus.Passed;
            environment.SetProgress(round.Score, round.Target, passed);
            if (passed) cooling = Mathf.Max(cooling, .5f * speed);
            // Let the edge glints finish before the first refill crosses the board.
            float lead = round.LastPlay.Multiplier >= 4 ? ScoreBeat.AwardTail * speed : 0;
            // Open the slots as the incoming cards approach, not during the award.
            if (openFanIn > 0) openFanIn = lead + dealDuration * .35f;
            int draw = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int id = order[i];
                if (!wasInHand[id]) Place(id, HandPose(i), lead + draw++ * .035f, dealDuration, 1.18f + .06f * i);
            }
        }

        private void Place(int id, CardPose pose, float delay, float duration, float lift)
        {
            bool fromDeck = !cards[id] || !cards[id].Active;
            var view = Get(id);
            present[id] = true;
            view.Chosen = false;
            view.FollowTime = settleTime;
            view.Pointer = default;
            if (fromDeck) view.Snap(Stack);
            if ((inFlight & (1UL << id)) == 0 && Vector2.SqrMagnitude(view.Center - (Vector2)pose.Location) < 4)
            {
                view.Target = pose;
                return;
            }
            view.Fly(pose, delay, duration, lift, fromDeck);
            cooling = Mathf.Max(cooling, delay + duration);
        }

        private enum BoardChange { Deal, Resolve, Preview }

        private void ClearGhosts()
        {
            for (int i = previews.Length - ghostCount; i < previews.Length; i++)
                previews[i].gameObject.SetActive(false);
            ghostCount = 0;
        }

        private void ClearPreview()
        {
            guideLife = 0;
            ClearGhosts();
            for (int i = 0; i < previewCount; i++)
            {
                tableViews[previews[i].CardId] = null;
                previews[i].gameObject.SetActive(false);
            }
            previewCount = 0;
            Preview = null;
            Proposing = false;
        }

        private void UpdatePreview(int draggedCard = -1, bool showGhost = true)
        {
            var move = draggedCard >= 0 && aim >= 0 ? round.TargetPlay(draggedCard, aim) : round.Preview(draggedCard);
            bool proposing = draggedCard >= 0 || round.Selected != 0;
            if (Preview == move && guideLife <= 0)
            {
                Proposing = proposing;
                return;
            }
            LookAt(-1);
            ulong moved = (move?.MovedMask ?? 0) & ~(Preview?.MovedMask ?? 0);
            ClearPreview();
            Proposing = proposing;
            Preview = move;
            faceUp.Clear();
            // Record the resting places before the new layout moves them. Ghosts
            // occupy the far end of the pool and never enter the hit-test list.
            if (showGhost && moved != 0)
            {
                ghostAge = 0;
                for (int id = 0; id < cards.Length; id++)
                {
                    if ((moved & (1UL << id)) == 0) continue;
                    ghostCount++;
                    var ghost = PreviewCopy(previews.Length - ghostCount);
                    ghost.Preview(cards[id], gallery.PreviewPaper, tablePoses[id], true);
                }
            }
            LayoutBoard(move?.Groups ?? round.Table, BoardChange.Preview);
        }

        private CardView PreviewCopy(int index)
        {
            var copy = previews[index];
            if (!copy)
            {
                copy = previews[index] = Spawn(0);
                copy.name = "Preview " + index;
            }
            copy.gameObject.SetActive(true);
            return copy;
        }

        private CardView PreviewSlot(int id, CardPose pose)
        {
            if (!order.Contains(id))
            {
                cards[id].Target = pose;
                return cards[id];
            }
            var v = PreviewCopy(previewCount++);
            bool missing = guideLife > 0 && id != guideDrag && !round.IsSelected(id);
            v.Preview(cards[id], gallery.PreviewPaper, pose, missing: missing);
            return v;
        }

        private void LayoutBoard(int[][] groups, BoardChange change)
        {
            board.Fit(groups);
            int dealt = 0;
            for (int row = 0; row < board.Rows; row++)
            {
                float x = board.Left(row);
                float y = board.Height(row);
                for (int i = board.Begin(row); i < board.End(row); i++)
                {
                    for (int j = 0; j < groups[i].Length; j++)
                    {
                        int id = groups[i][j];
                        float angle = ((id * 17 + 3) % 11 - 5) * .26f;
                        float offset = ((id * 5 + 1) % 7 - 3) * .65f;
                        float elevation = .055f + (board.Stride < board.Width ? j * .047f : 0);
                        var pose = new CardPose(x, y + offset, board.Width, elevation, angle);
                        if (j + 1 < groups[i].Length)
                            pose.CoveredEdge = Mathf.Max(0, board.Width - board.Stride);
                        if (change == BoardChange.Preview)
                            tableViews[id] = PreviewSlot(id, pose);
                        else
                        {
                            if (change == BoardChange.Deal)
                                Place(id, pose, dealt++ * dealInterval, dealDuration, 1.12f);
                            else if (wasInHand[id])
                            {
                                inFlight |= 1UL << id;
                                bool held = cards[id].Height > 1.8f;
                                Place(id, pose, .018f + dealt++ * .033f, held ? .25f : .31f,
                                    held ? .41f : .86f + j * .054f);
                            }
                            else
                                Place(id, pose, 0, .24f, .16f + j * .038f);
                            tableViews[id] = cards[id];
                        }
                        tablePoses[id] = pose;
                        if (board.Width < 124 || RummyRules.Rank(id) >= 11) faceUp.Add(id);
                        x += board.Stride;
                    }
                    x += board.Gutter;
                }
            }
        }

        private CardPose HandPose(float index, bool selected = false) => FanPose(index, order.Count, selected);

        private CardPose FanPose(float index, int count, bool selected = false)
        {
            float degrees = (index - (count - 1) * .5f) * fanDegrees;
            float angle = degrees * Mathf.Deg2Rad;
            float radius = handSpacing / (fanDegrees * Mathf.Deg2Rad);
            float y = -154 - radius * (1 - Mathf.Cos(angle));
            return new CardPose(radius * Mathf.Sin(angle), y + (selected ? selectionRise : 0),
                cardWidth, .225f + .073f * index, -degrees, 7);
        }

        private CardPose CoverPose(int index, bool focus)
        {
            float u = index - (Showcase.Length - 1) * .5f;
            float phase = Time.unscaledTime * .85f + index * .53f;
            return new CardPose(336 + 224*u, 33 - 62*u*u + 3*Mathf.Sin(phase) + (focus ? 42 : 0),
                focus ? 292 : 264, focus ? 2.6f : .48f + .41f*index,
                (focus ? -11 : -16)*u + .56f*Mathf.Cos(phase), 5 + (focus ? tilt.y * 5 : 0), focus ? -tilt.x * 6 : 0);
        }

        private void Update()
        {
            if (!game || !gallery) return;
            if (!game.IsBlocked) environment.Tick(Mathf.Min(.05f, Time.unscaledDeltaTime), tableCamera.aspect);
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime) * speed * game.PlaybackSpeed;
            if (cooling > 0)
            {
                cooling -= dt;
                if (cooling <= 0 && !isMenu)
                {
                    for (int i = 0; i < cards.Length; i++)
                        if (cards[i] && !present[i]) cards[i].gameObject.SetActive(false);
                    if (round.Selected != 0) RefreshSelection();
                }
            }
            bool input = !Busy && !game.IsBlocked && game.AcceptingInput;
            if (input) ReadInput();
            else if (game.Replay == null) CancelGesture();

            if (isMenu)
            {
                for (int i = 0; i < Showcase.Length; i++)
                {
                    var v = cards[Showcase[i]];
                    bool focus = hovered == Showcase[i];
                    v.Target = CoverPose(i, focus);
                    v.Pointer = focus ? tilt : default;
                    v.Step(tableCamera, Scale, dt, focus ? 1 : 0);
                }
                return;
            }
            if (round == null) return;
            if (guideLife > 0)
            {
                if (guideLife <= dt) UpdatePreview(showGhost: false);
                else guideLife -= dt;
            }
            scoreShade = Mathf.MoveTowards(scoreShade, scoring ? .24f : 0, Time.unscaledDeltaTime * game.PlaybackSpeed * 1.75f);
            if (dragging) PrepareDrag(dt);
            hoverAge += dt;
            if (openFanIn > 0) openFanIn -= dt;
            int selectedIndex = 0;
            float left = 0;
            for (int i = 0; i < order.Count; i++)
            {
                var v = cards[order[i]];
                if (openFanIn > 0)
                {
                    if (!wasInHand[order[i]]) continue;
                }
                else AnimateHand(i, selectedIndex);
                if (v.Chosen) selectedIndex++;
                left = Mathf.Min(left, v.Target.Location.x - .62f * v.Target.Width);
            }
            environment.Watch(cursor, Mathf.Clamp01((208 - Screen.width / (2 * Scale) - left) / 136));
            ulong breathing = borrowable | (Preview?.MovedMask ?? 0);
            if (breathing != 0 && !game.IsBlocked) breathTime += dt;
            float breath = .5f + .5f * Mathf.Sin(breathTime * 3.2f);
            for (int i = 0; i < cards.Length; i++)
            {
                var v = cards[i];
                if (!v || !v.Active) continue;
                bool focus = i == lookingAt && dwell > .14f;
                bool inspecting = i == hovered && !dragging && !sweeping && !v.Sliding;
                float shade = tableViews[i] == v ? scoreShade : 0;
                ulong bit = 1UL << i;
                bool linked = (related & bit) != 0;
                float pulse = (breathing & bit) != 0 ? .32f + .68f * breath : 0;
                bool aimed = aim >= 0 && (i == aim || i == pressed || i == game.Replay?.NextDrag);
                float target = aimed ? (Preview != null ? 1 : -1) : 0;
                if (!v.Step(tableCamera, Scale, dt, focus ? 1 : inspecting ? .52f : 0, shade, linked, pulse, target)) continue;
                if (!present[i]) v.gameObject.SetActive(false);
                else if ((inFlight & (1UL << i)) != 0)
                {
                    v.MarkPlayed();
                    game.Sound.Land(true, Surface, v.Center.x);
                    inFlight &= ~(1UL << i);
                    if (inFlight == 0)
                    {
                        environment.React();
                        game.PlayLanded();
                    }
                }
                else game.Sound.Land(false, Surface, v.Center.x);
            }
            for (int i = 0; i < previewCount; i++)
            {
                var v = previews[i];
                v.Step(tableCamera, Scale, dt, v.CardId == lookingAt && dwell > .14f ? 1 : 0);
            }
            if (ghostCount > 0)
            {
                ghostAge += dt;
                if (ghostAge >= GhostDuration) ClearGhosts();
                else
                {
                    float opacity = Mathf.SmoothStep(.44f, 0, (ghostAge - .10f) / (GhostDuration - .10f));
                    for (int i = previews.Length - ghostCount; i < previews.Length; i++)
                    {
                        var ghost = previews[i];
                        ghost.Step(tableCamera, Scale, dt, 0);
                        ghost.FadeGhost(opacity);
                    }
                }
            }
            if (!game.IsBlocked) StepStock(dt);
        }

        private static CardPose StockPose(int layer)
        {
            var pose = Stack;
            pose.Location.z = .045f + .055f * layer;
            pose.Location.x += layer * .5f;
            pose.Location.y += layer * 1.5f;
            pose.Angles.z = -5 + (layer % 2 == 0 ? 1 : -1);
            return pose;
        }

        private void StepStock(float dt)
        {
            if (!deck[0].Active) return;
            bool tapping = stockAge < StockDuration;
            if (tapping) stockAge += dt;
            for (int i = 0; i < deck.Length; i++)
            {
                var v = deck[i];
                if (tapping)
                {
                    // Compress all layers first, then let the upper sheets
                    // slip out from the pile and spring back in sequence.
                    float depth = deck.Length - 1 - i;
                    float weight = i / (float)(deck.Length - 1);
                    float t = Mathf.Clamp01((stockAge - .045f - .019f * depth) / .29f);
                    float press = Mathf.Sin(Mathf.PI * Mathf.Clamp01(stockAge / .103f)) * weight;
                    float fan = Mathf.Sin(Mathf.PI * t) * weight * weight * weight;
                    var pose = StockPose(i);
                    pose.Location += new Vector3(-14 * fan, 18 * fan - 6 * press, .31f * fan - .115f * press);
                    pose.Angles.z += 10 * fan;
                    pose.Angles.x += 6 * fan;
                    pose.Width *= 1 - .045f * press;
                    pose.Bend = new Vector3(.09f, .045f, 0) * fan;
                    v.Target = pose;
                }
                v.Step(tableCamera, Scale, dt, 0);
            }
        }

        private bool OverStock(Ray ray)
        {
            if (isMenu || !deck[0].Active || Mathf.Abs(cursor.x - Stack.Location.x) > 110 ||
                Mathf.Abs(cursor.y - Stack.Location.y) > 132) return false;
            for (int i = deck.Length - 1; i >= 0; i--)
                if (deck[i].Hit(ray, out _)) return true;
            return false;
        }

        private void InspectStock(bool over)
        {
            if (!over)
            {
                if (stockDwell >= InspectDelay) game.InspectStock(false);
                stockDwell = 0;
            }
            else if (stockDwell < InspectDelay)
            {
                stockDwell += Mathf.Min(.05f, Time.unscaledDeltaTime);
                if (stockDwell >= InspectDelay) game.InspectStock(true);
            }
        }

        private void TapSurface(Ray ray, bool stock)
        {
            if (!isMenu)
            {
                // Pick just one sheet. A translucent preview has its own
                // view and never redirects a press to the original hand card.
                CardView hit = null;
                float side = 0;
                foreach (var v in tableViews)
                {
                    if (!v || !v.Active || hit && hit.Height >= v.Height || !v.Hit(ray, out var uv)) continue;
                    hit = v;
                    side = uv.x;
                }
                if (hit)
                {
                    if (hit.TapTable(side)) game.Sound.TapCard();
                    return;
                }
                if (lookingAt >= 0) return;
                if (stock)
                {
                    if (stockAge >= .16f)
                    {
                        stockAge = 0;
                        game.Sound.TapStock();
                    }
                    return;
                }
            }
            if (environment.TryTap(ray, game.Sound, out int pets) && pets == 10)
                game.PettedSleeper();
        }

        // Horizontal drags still reorder one card. As the hand rises, the other
        // selected cards gather around the grabbed one without losing their order.
        private void PrepareDrag(float dt)
        {
            Vector2 speedPx = (cursor - lastPointer) / Mathf.Max(dt, .001f);
            float response = 1 - Mathf.Exp(-dt * 20);
            dragRoll = Mathf.Lerp(dragRoll, Mathf.Clamp(-speedPx.x * .007f, -14, 14), response);
            dragLean = Mathf.Lerp(dragLean, Mathf.Clamp(speedPx.y * .002f, -5, 5), response);
            lastPointer = cursor;
            int count = round.SelectedCount;
            grip = 0;
            gather = 0;
            dragAnchor = cursor + dragOffset;
            dragWidth = cardWidth * 1.105f;
            if (aim >= 0)
            {
                // Keep the entire new meld readable. Leave a finger-width gap
                // below the last row, including on two-row, compact layouts.
                dragWidth = Mathf.Clamp(board.Width * 1.13f, 118, 143);
                float bottom = board.Height(board.Rows - 1) - .71f * board.Width;
                dragAnchor = new Vector2(cursor.x + 9, bottom - 10 - .72f * dragWidth);
                dragRoll *= 1 - response;
            }
            else if (magnetic)
            {
                // Draw the paper towards its own preview, never the pointer.
                // A short pull becomes a full snap only within a fingertip.
                Vector2 delta = (Vector2)tablePoses[pressed].Location - dragAnchor;
                dragAnchor += Vector2.ClampMagnitude(delta, 17);
                dragRoll *= 1 - response;
            }
            if (count > 1 && cards[pressed].Chosen)
            {
                foreach (int id in order)
                {
                    if (id == pressed) break;
                    if (cards[id].Chosen) grip++;
                }
                gather = Mathf.SmoothStep(0, 1, (cursor.y - origin.y - 18) / 91);
            }
            float reach = gather * Mathf.Min(cardWidth, dragWidth) * .54f;
            dragAnchor.x = Mathf.Clamp(dragAnchor.x, -692 + grip * reach, 692 - (count - 1 - grip) * reach);
            dragAnchor.y = Mathf.Clamp(dragAnchor.y, -280, 308);
        }

        // Reserve the whole slot, even when the pointer stops halfway between
        // two cards. Its neighbours ease a little farther out as it approaches.
        private float DisplaySlot(int i)
        {
            if (!inserting || i == grabSlot) return i;
            int slot = i;
            if (i > grabSlot && i <= gapSlot) slot--;
            if (i < grabSlot && i >= gapSlot) slot++;
            int side = slot - gapSlot;
            if (Mathf.Abs(side) != 1) return slot;
            float distance = Mathf.Abs(gapX - HandPose(slot).Location.x) / handSpacing;
            return slot + side * (.075f + .12f * Mathf.Clamp01(1 - distance));
        }

        private void AnimateHand(int i, int selectedIndex)
        {
            int id = order[i];
            var v = cards[id];
            bool active = hovered == id, held = dragging && pressed == id;
            bool selected = v.Chosen;
            var pose = HandPose(DisplaySlot(i), selected);
            bool following = dragging && selected && gather > 0;
            bool inspecting = active && !dragging && !sweeping && !v.Sliding;
            v.Pointer = inspecting ? tilt : default;
            v.FollowTime = held ? dragFollow : following || inserting ? dragFollow * 1.32f :
                selected || inspecting ? selectTime : settleTime;
            if (held)
            {
                pose = new CardPose(dragAnchor.x, dragAnchor.y, dragWidth, 2.08f + .5f * gather,
                    dragRoll, 10 + dragLean, -dragRoll * .54f);
                pose.Bend = new Vector3(.121f, .079f + dragLean * .006f, dragRoll * .006f);
            }
            else
            {
                // Entry rock decays into pointer-driven tilt. Only selection moves
                // the centre in screen space. Lift a little in depth for edge clearance.
                if (inspecting)
                {
                    float t = Mathf.Clamp01(hoverAge / RockTime);
                    float pitch = Mathf.Clamp(tilt.y, -1, 1);
                    float yaw = Mathf.Clamp(tilt.x, -1, 1);
                    pose.Location.z += .155f;
                    if (t < 1)
                        pose.Angles.z += hoverDegrees * Mathf.Sin(2 * Mathf.PI * t) * (1 - .72f * t);
                    pose.Angles.x += pitch * tiltDegrees * .82f;
                    pose.Angles.y -= yaw * tiltDegrees;
                    pose.Angles.z -= yaw * 1.45f;
                    pose.Bend = new Vector3(.032f, .018f, yaw * .014f);
                }
                if (following)
                {
                    int d = selectedIndex - grip;
                    float distance = Mathf.Abs(d);
                    float width = Mathf.Min(cardWidth, dragWidth);
                    var anchor = new Vector3(dragAnchor.x + d * width * .54f,
                        dragAnchor.y - 7 * distance - d*d*1.65f, 2.32f - distance * .159f);
                    pose.Location = Vector3.Lerp(pose.Location, anchor, gather);
                    pose.Width = Mathf.Lerp(pose.Width, width, gather);
                    pose.Angles = Vector3.Lerp(pose.Angles, new Vector3(8, 0, -d * 4.1f + dragRoll * .37f), gather);
                    pose.Bend = new Vector3(.083f, .036f, 0) * gather;
                }
            }
            v.Target = pose;
        }

        private void ReadInput()
        {
            // Cancellation wins even if the left button was released in the
            // same frame. Escape is handled first by GameManager.
            if (Input.GetKeyDown(KeyCode.Escape)) return;
            if (!isMenu && Input.GetMouseButtonDown(1))
            {
                if (Holding) CancelGesture();
                else if (round.Selected != 0) game.ClearSelection();
                return;
            }
            var pixel = (Vector2)Input.mousePosition;
            bool obstructed = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            Pointer(pixel, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), obstructed,
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            if (isMenu || game.IsBlocked || Busy) return;
            if (pressed >= 0) return;
            for (int i = 0; i < order.Count; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) game.Toggle(order[i]);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) game.Submit();
            else if (Input.GetKeyDown(KeyCode.D)) game.Exchange();
            else if (Input.GetKeyDown(KeyCode.H)) game.Hint();
        }

        internal void Pointer(Vector2 pixel, bool down, bool up, bool overUI, bool shift = false)
        {
            cursor = (pixel - Center) / Scale;
            if (pressed < 0)
            {
                var ray = tableCamera.ScreenPointToRay(pixel);
                if (down && !isMenu) environment.CheckStroke(ray);
                int next = overUI ? -1 : Pick(ray);
                LookAt(!overUI && next < 0 ? SmallCardAt(cursor) : -1);
                bool clear = !overUI && next < 0 && tableCamera.pixelRect.Contains(pixel);
                bool stock = clear && lookingAt < 0 && OverStock(ray);
                InspectStock(stock);
                if (down && clear) TapSurface(ray, stock);
                if (next >= 0 && next != hovered)
                {
                    hoverAge = 0;
                    game.Sound.Hover();
                }
                hovered = next;
                if (down && next >= 0 && isMenu && cards[next].TapTable(tilt.x))
                    game.Sound.TapCard();
                if (down && next >= 0 && !isMenu)
                {
                    pressedAt = Time.unscaledTime;
                    cards[next].StopSort();
                    pressed = next;
                    grabSlot = gapSlot = order.IndexOf(next);
                    origin = lastPointer = cursor;
                    dragOffset = cards[next].Center - cursor;
                    travel = dragRoll = dragLean = 0;
                    if (shift && !round.CanRedraw) BeginSweep(next);
                }
                return;
            }
            if (sweeping)
            {
                ContinueSweep(up, overUI);
                return;
            }
            travel = Mathf.Max(travel, (cursor - origin).magnitude);
            // A still hold lifts the card. Travel is required only to reorder or play.
            if (!dragging && (travel > dragThreshold || Time.unscaledTime - pressedAt >= pickupDelay))
            {
                dragging = true;
                game.Sound.Grab();
            }
            inserting = dragging && travel > dragThreshold && !OverTable && !overUI &&
                (!cards[pressed].Chosen || round.SelectedCount < 2 || cursor.y - origin.y < 35);
            if (inserting)
            {
                gapX = cursor.x + dragOffset.x;
                int last = gapSlot;
                while (gapSlot + 1 < order.Count && gapX > HandPose(gapSlot + .57f).Location.x) gapSlot++;
                while (gapSlot > 0 && gapX < HandPose(gapSlot - .57f).Location.x) gapSlot--;
                if (gapSlot != last) game.Sound.Hover();
            }
            bool drop = OverTable && !overUI && Mathf.Abs(cursor.x) < 550 && cursor.y < 323;
            if (dragging)
            {
                aim = drop ? TargetAt(pixel) : -1;
                UpdatePreview(drop ? pressed : -1, showGhost: drop);
            }
            magnetic = drop && Preview != null;
            if (!up) return;
            int card = pressed;
            int target = aim;
            aim = -1;
            bool tap = !dragging;
            bool reorder = inserting && grabSlot != gapSlot;
            pressed = -1;
            dragging = inserting = magnetic = false;
            if (tap && !overUI) game.Toggle(card);
            else if (drop)
            {
                if (Preview != null)
                {
                    if (target >= 0)
                    {
                        game.SubmitTo(card, target);
                        return;
                    }
                    if (!round.IsSelected(card)) game.Toggle(card);
                    game.Submit();
                }
                else
                {
                    // Reject only the sheets that actually left the fan. No
                    // speculative toggle to undo, even with a prior selection.
                    foreach (int id in order)
                        if (id == card || cards[card].Chosen && cards[id].Chosen) cards[id].Recoil();
                    UpdatePreview(showGhost: false);
                    Reject(card, target);
                }
            }
            else
            {
                if (reorder)
                {
                    order.RemoveAt(grabSlot);
                    order.Insert(gapSlot, card);
                    Sorting = HandSort.Manual;
                    game.OrderChanged();
                }
                game.Sound.Release(Surface);
            }
        }

        // Inspect the actual card in place. Hit-test against the resting layout
        // so the enlarged edge cannot steal focus from the next card.
        private int SmallCardAt(Vector2 point)
        {
            int best = -1;
            float closest = float.MaxValue;
            foreach (int id in faceUp)
            {
                var pose = tablePoses[id];
                var delta = (point - (Vector2)pose.Location) / pose.Width;
                if (Mathf.Abs(delta.x) > .51f || Mathf.Abs(delta.y) > .67f || delta.sqrMagnitude >= closest) continue;
                best = id;
                closest = delta.sqrMagnitude;
            }
            return best;
        }

        private void LookAt(int id)
        {
            if (lookingAt != id)
            {
                if (lookingAt >= 0)
                {
                    tableViews[lookingAt].Target = tablePoses[lookingAt];
                    tableViews[lookingAt].Pointer = default;
                }
                lookingAt = id;
                dwell = 0;
            }
            if (id < 0) return;
            dwell += Time.unscaledDeltaTime;
            if (dwell <= .14f) return;
            var pose = tablePoses[id];
            if (pose.Width >= 124)
            {
                tableViews[id].Pointer = (cursor - (Vector2)pose.Location) * 1.7f / pose.Width;
                return;
            }
            // Preserve the next rank and grow away from the other row.
            float width = Mathf.Min(131, pose.Width * 1.6f);
            float extra = width - pose.Width;
            pose.Location.x -= extra * .46f;
            pose.Location.y += (pose.Location.y > 153 ? 1 : -1) * extra * .46f;
            pose.Width = width;
            var direction = (cursor - (Vector2)pose.Location) / pose.Width;
            pose.Location.z = 1.35f;
            pose.Angles = new Vector3(4 + direction.y * 5, -direction.x * 7, pose.Angles.z * .28f);
            pose.Bend = new Vector3(.043f, .02f, 0);
            tableViews[id].Pointer = direction;
            tableViews[id].Target = pose;
        }

        private int Pick(Ray ray)
        {
            int best = -1;
            float height = float.MinValue;
            int n = isMenu ? Showcase.Length : order.Count;
            for (int i = 0; i < n; i++)
            {
                int id = isMenu ? Showcase[i] : order[i];
                var view = cards[id];
                if (view.Height < height || !view.Hit(ray, out var point, id == hovered ? .035f : 0)) continue;
                tilt = point;
                height = view.Height;
                best = id;
            }
            if (!isMenu && best < 0 && hovered >= 0 && order.Contains(hovered))
            {
                var pose = HandPose(order.IndexOf(hovered), cards[hovered].Chosen);
                Vector2 d = cursor - (Vector2)pose.Location;
                if (Mathf.Abs(d.x) <= handSpacing * .5f && Mathf.Abs(d.y) <= cardWidth * .695f) best = hovered;
            }
            return best;
        }

        internal int HoveredHand(out Vector2 anchor)
        {
            anchor = default;
            if (isMenu || hovered < 0 || pressed >= 0 || hoverAge < .18f || Busy ||
                cards[hovered].Sliding) return -1;
            var v = cards[hovered];
            anchor = v.Center + Vector2.up * (cardWidth * .72f + 33) * (v.Chosen ? -1 : 1);
            return hovered;
        }

        public void CancelGesture()
        {
            LookAt(-1);
            if (sweeping) FinishSweep(false);
            aim = -1;
            if (dragging || guideLife > 0) UpdatePreview(showGhost: false);
            InspectStock(false);
            pressed = hovered = -1;
            dragging = inserting = magnetic = false;
        }
        private void OnApplicationFocus(bool focus) { if (!focus) CancelGesture(); }
    }
}

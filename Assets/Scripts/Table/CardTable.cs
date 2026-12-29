using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatCard
{
    public sealed class CardTable : MonoBehaviour
    {
        [SerializeField] private Camera tableCamera;
        [SerializeField] private Light sunlight;
        [SerializeField] private Tabletop[] tabletops;
        [Header("Hand feel • 1600 × 900")]
        [SerializeField, Range(1, 1.28f)] private float hoverScale = 1.115f;
        [SerializeField, Range(0, 16)] private float tiltDegrees = 9;
        [SerializeField, Range(20, 75)] private float selectionRise = 43;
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
        private readonly List<int> order = new List<int>(8);
        private readonly float[] fanOffsets = new float[RummyRound.HandSize];
        private readonly bool[] present = new bool[RummyRules.DeckSize];
        private readonly bool[] wasInHand = new bool[RummyRules.DeckSize];
        private readonly BoardLayout board = new BoardLayout();
        private static readonly int[] Showcase = { 20, 0, 31, 16 };
        private Tabletop environment;
        private GameManager game;
        private CardView prototype;
        private RummyRound round;
        private bool isMenu;
        private int hovered = -1, pressed = -1;
        private bool dragging;
        private float cooling, travel, dragRoll;
        private Vector2 origin, lastPointer, dragOffset, cursor, tilt;
        private static float Scale => Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        private static Vector2 Center => new Vector2(Screen.width, Screen.height) * .5f;
        private static readonly CardPose Stack = new CardPose(623, 167, 112, .41f, -5, 0, 180);
        public bool Busy => cooling > 0;
        public IReadOnlyList<int> HandOrder => order;
        public bool Dragging => dragging;
        private bool OverTable => dragging && cursor.y > -24;

        private void Awake() => SetSurface(0);

        private void Start()
        {
            // An artist may press Play while editing MainGame. Use the same boot path as a build.
            if (!GameManager.Instance && gameObject.scene.name == "MainGame")
                GameManager.BootFromTable();
        }

        public void Initialize(GameManager manager, CardView prefab, bool menu)
        {
            game = manager;
            prototype = prefab;
            isMenu = menu;
            if (!menu)
            {
                for (int i = 0; i < deck.Length; i++)
                {
                    var view = deck[i] = Spawn();
                    view.Display(0);
                    var pose = Stack;
                    pose.Location.z = .045f + .055f * i;
                    pose.Location.x += i * .5f;
                    pose.Location.y += i * 1.5f;
                    pose.Angles.z = -5 + (i % 2 == 0 ? 1 : -1);
                    view.CastShadow = i == 0;
                    view.Snap(pose);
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

        private CardView Spawn()
        {
            var v = Instantiate(prototype, transform);
            v.FollowTime = settleTime;
            return v;
        }

        private CardView Get(int id)
        {
            if (!cards[id]) cards[id] = Spawn();
            cards[id].Display(id);
            return cards[id];
        }

        public void BeginRound(RummyRound play)
        {
            round = play;
            SetSurface(round.Stage);
            order.Clear();
            foreach (var card in cards) if (card) card.gameObject.SetActive(false);
            Arrange(true);
        }

        public void RefreshSelection()
        {
            foreach (int id in order) cards[id].Chosen = round.IsSelected(id);
            SpaceSelection();
        }

        // Raised cards draw above their right neighbours. Leave the next index visible
        // while keeping adjacent selected cards together as a single lifted packet.
        private void SpaceSelection()
        {
            float gap = Mathf.Max(0, cardWidth * 1.08f - handSpacing);
            float extra = 0;
            for (int i = 0; i < order.Count; i++)
            {
                if (i > 0 && cards[order[i-1]].Chosen && !cards[order[i]].Chosen) extra += gap;
                fanOffsets[i] = extra;
            }
            for (int i = 0; i < order.Count; i++) fanOffsets[i] -= extra * .5f;
        }

        public void Resolve()
        {
            environment.React();
            Arrange(false);
        }

        private void Lock(float time)
        {
            cooling = time;
            CancelGesture();
        }

        private void Arrange(bool opening)
        {
            System.Array.Clear(present, 0, present.Length);
            System.Array.Clear(wasInHand, 0, wasInHand.Length);
            System.Array.Clear(fanOffsets, 0, fanOffsets.Length);
            foreach (int id in order) wasInHand[id] = true;
            int leaving = order.RemoveAll(id => !round.Hand.Contains(id));
            foreach (int id in round.Hand) if (!order.Contains(id)) order.Add(id);

            // Table cards make room first. Played cards settle ahead of the refill.
            cooling = 0;
            LayoutBoard(round.Table, opening);
            float refill = opening ? .19f : .105f + leaving * .017f;
            int draw = 0;
            for (int i = 0; i < order.Count; i++)
            {
                int id = order[i];
                var pose = HandPose(i);
                if (wasInHand[id])
                {
                    present[id] = true;
                    cards[id].Chosen = false;
                    cards[id].Target = pose;
                    continue;
                }
                float delay = refill + draw++ * (opening ? dealInterval : .042f);
                Place(id, pose, delay, dealDuration, 1.18f + .06f * i);
            }

            int queued = Mathf.Min(round.Pile.Count, 3);
            for (int i = 0; i < queued; i++)
            {
                float u = i - (queued - 1) * .5f;
                var pose = new CardPose(624 + u * 59, 9 - u * u * 5, 70, .066f + .042f * i, -6 * u);
                Place(round.Pile[i], pose, opening ? .47f + i * .035f : .18f + i * .025f, .24f, .56f);
            }
            for (int i = 0; i < deck.Length; i++) deck[i].gameObject.SetActive(round.Pile.Count > 3);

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

        private void Place(int id, CardPose pose, float delay, float duration, float lift)
        {
            bool fromDeck = !cards[id] || !cards[id].Active;
            var view = Get(id);
            present[id] = true;
            view.Chosen = false;
            view.FollowTime = settleTime;
            view.Pointer = default;
            if (fromDeck) view.Snap(Stack);
            if (Vector2.SqrMagnitude(view.Center - (Vector2)pose.Location) < 4)
            {
                view.Target = pose;
                return;
            }
            view.Fly(pose, delay, duration, lift, fromDeck);
            cooling = Mathf.Max(cooling, delay + duration);
        }

        private void LayoutBoard(int[][] groups, bool opening)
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
                        if (opening)
                            Place(id, pose, dealt++ * dealInterval, dealDuration, 1.12f);
                        else if (wasInHand[id])
                            Place(id, pose, .025f + dealt++ * .036f, .30f, 1.03f + j * .055f);
                        else
                            Place(id, pose, 0, .24f, .16f + j * .038f);
                        x += board.Stride;
                    }
                    x += board.Gutter;
                }
            }
        }

        private CardPose HandPose(int index)
        {
            float degrees = (index - (order.Count - 1) * .5f) * fanDegrees;
            float angle = degrees * Mathf.Deg2Rad;
            float radius = handSpacing / (fanDegrees * Mathf.Deg2Rad);
            return new CardPose(radius * Mathf.Sin(angle) + fanOffsets[index], -154 - radius * (1 - Mathf.Cos(angle)),
                cardWidth, .225f + .073f * index, -degrees, 7);
        }

        private CardPose CoverPose(int index, bool focus)
        {
            float u = index - 1.5f;
            float phase = Time.unscaledTime * .85f + index * .53f;
            return new CardPose(325 + 145*u, 32 - 39*u*u + 3*Mathf.Sin(phase) + (focus ? 47 : 0),
                focus ? 338 : 305, focus ? 2.6f : .48f + .41f*index,
                -14.5f*u + .56f*Mathf.Cos(phase), 5 + (focus ? tilt.y * 5 : 0), focus ? -tilt.x * 6 : 0);
        }

        private void Update()
        {
            if (!game || !prototype) return;
            if (!game.IsBlocked) environment.Tick(Mathf.Min(.05f, Time.unscaledDeltaTime), tableCamera.aspect);
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime) * speed;
            if (Busy)
            {
                cooling -= dt;
                if (cooling <= 0 && !isMenu)
                    for (int i = 0; i < cards.Length; i++)
                        if (cards[i] && !present[i]) cards[i].gameObject.SetActive(false);
            }
            bool input = !Busy && !game.IsBlocked && game.AcceptingInput;
            if (input) ReadInput();
            else CancelGesture();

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
            for (int i = 0; i < order.Count; i++) AnimateHand(i, dt);
            for (int i = 0; i < cards.Length; i++)
            {
                var v = cards[i];
                if (!v || !v.Active) continue;
                if (!v.Step(tableCamera, Scale, dt, i == hovered ? 1 : 0)) continue;
                if (!present[i]) v.gameObject.SetActive(false);
                else game.Sound.Land();
            }
            foreach (var v in deck) if (v.Active) v.Step(tableCamera, Scale, dt, 0);
        }

        private void AnimateHand(int i, float dt)
        {
            int id = order[i];
            var v = cards[id];
            var pose = HandPose(i);
            bool active = hovered == id, held = dragging && pressed == id;
            bool selected = v.Chosen;
            v.Pointer = active ? tilt : default;
            v.FollowTime = held ? dragFollow : settleTime;
            if (held)
            {
                var target = cursor + dragOffset;
                Vector2 speedPx = (cursor - lastPointer) / Mathf.Max(dt, .001f);
                dragRoll = Mathf.Lerp(dragRoll, Mathf.Clamp(-speedPx.x * .007f, -14, 14),
                    1 - Mathf.Exp(-dt * 20));
                pose = new CardPose(Mathf.Clamp(target.x,-720,720), Mathf.Clamp(target.y,-280,335),
                    cardWidth * 1.105f, 2.08f, dragRoll, 10 + Mathf.Clamp(speedPx.y * .002f, -5, 5), -dragRoll*.7f);
                lastPointer = cursor;
            }
            else
            {
                if (selected)
                {
                    pose.Location.y += selectionRise;
                    pose.Location.z += .68f;
                    pose.Angles.z *= .55f;
                }
                if (active)
                {
                    pose.Width *= hoverScale;
                    pose.Location.y += selected ? 8 : 24;
                    pose.Location.z = 1.69f;
                    pose.Angles.x += tilt.y * tiltDegrees;
                    pose.Angles.y = -tilt.x * tiltDegrees;
                    pose.Angles.z *= .48f;
                }
                else if (hovered >= 0 && !dragging)
                {
                    int focus = order.IndexOf(hovered);
                    int d = i - focus;
                    if (d > 0)
                    {
                        float spacing = HandPose(focus + 1).Location.x - HandPose(focus).Location.x;
                        float gap = cardWidth * (1 + hoverScale) * .5f + 12 - spacing;
                        pose.Location.x += Mathf.Max(0, gap - 14 * (d - 1));
                    }
                    else pose.Location.x -= Mathf.Max(0, 31 + 12 * d);
                }
            }
            v.Target = pose;
        }

        private void ReadInput()
        {
            var pixel = (Vector2)Input.mousePosition;
            bool obstructed = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            Pointer(pixel, Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), obstructed);
            if (isMenu || game.IsBlocked || Busy) return;
            if (Input.GetMouseButtonDown(1))
            {
                if (pressed >= 0) CancelGesture();
                else if (round.Selected != 0) game.ClearSelection();
                return;
            }
            if (pressed >= 0) return;
            for (int i = 0; i < order.Count; i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) game.Toggle(order[i]);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) game.Submit();
            else if (Input.GetKeyDown(KeyCode.D)) game.Exchange();
            else if (Input.GetKeyDown(KeyCode.H)) game.Hint();
        }

        internal void Pointer(Vector2 pixel, bool down, bool up, bool overUI)
        {
            cursor = (pixel - Center) / Scale;
            if (pressed < 0)
            {
                int next = overUI ? -1 : Pick(tableCamera.ScreenPointToRay(pixel));
                if (next >= 0 && next != hovered) game.Sound.Hover();
                hovered = next;
                if (down && next >= 0 && !isMenu)
                {
                    pressed = next;
                    origin = lastPointer = cursor;
                    dragOffset = cards[next].Center - cursor;
                    travel = dragRoll = 0;
                }
                return;
            }
            travel = Mathf.Max(travel, (cursor - origin).magnitude);
            if (travel > dragThreshold && !dragging)
            {
                dragging = true;
                game.Sound.Grab();
            }
            if (dragging && !OverTable)
            {
                int from = order.IndexOf(pressed);
                float x = cursor.x + dragOffset.x;
                int to = from;
                while (to + 1 < order.Count && x > Mathf.Lerp(HandPose(to).Location.x, HandPose(to+1).Location.x, .57f)) to++;
                while (to > 0 && x < Mathf.Lerp(HandPose(to).Location.x, HandPose(to-1).Location.x, .57f)) to--;
                if (from != to)
                {
                    order.RemoveAt(from);
                    order.Insert(to, pressed);
                    SpaceSelection();
                    game.Sound.Hover();
                }
            }
            if (!up) return;
            int card = pressed;
            bool tap = !dragging, drop = OverTable && !overUI && Mathf.Abs(cursor.x) < 550 && cursor.y < 323;
            pressed = -1;
            dragging = false;
            if (tap && !overUI) game.Toggle(card);
            else if (drop)
            {
                if (!round.IsSelected(card)) game.Toggle(card);
                if (round.CanPlay) game.Submit();
                else Reject();
            }
            else
            {
                cards[card].Tap(-1);
                game.Sound.Release();
            }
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
                var pose = HandPose(order.IndexOf(hovered));
                if (round.IsSelected(hovered)) pose.Location.y += selectionRise;
                Vector2 d = cursor - (Vector2)pose.Location;
                if (Mathf.Abs(d.x) <= handSpacing * .5f && Mathf.Abs(d.y) <= cardWidth * .695f) best = hovered;
            }
            return best;
        }

        public void Reject()
        {
            foreach (int id in order) if (round.IsSelected(id)) cards[id].Nudge();
            game.Sound.Invalid();
        }

        internal void Tap(int id, bool selected)
        {
            if (cards[id]) cards[id].Tap(selected ? 1 : -1);
        }

        public void CancelGesture()
        {
            pressed = hovered = -1;
            dragging = false;
        }
        private void OnApplicationFocus(bool focus) { if (!focus) CancelGesture(); }
    }
}

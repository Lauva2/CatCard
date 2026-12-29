using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CatCard
{
    public sealed class CardTable : MonoBehaviour
    {
        [SerializeField] private Camera tableCamera;
        [Header("Hand feel • 1600 × 900")]
        [SerializeField, Range(1, 1.28f)] private float hoverScale = 1.13f;
        [SerializeField, Range(0, 16)] private float tiltDegrees = 9;
        [SerializeField, Range(20, 75)] private float selectionRise = 46;
        [SerializeField, Range(.035f,.2f)] private float settleTime = .082f;
        [SerializeField, Range(.01f,.09f)] private float dragFollow = .031f;
        [SerializeField, Range(.15f,.5f)] private float dealDuration = .28f;
        [SerializeField, Range(3, 30)] private float dragThreshold = 10;
        [SerializeField, Range(.5f, 1.6f)] private float speed = 1;

        private readonly CardView[] cards = new CardView[36], ghosts = new CardView[8], deck = new CardView[7];
        private readonly List<int> order = new List<int>(8);
        private readonly bool[] present = new bool[36];
        private readonly int[] rowStart = new int[13];
        private static readonly int[] Showcase = { 20, 0, 31, 16 };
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
        private static readonly CardPose Stack = new CardPose(624, 155, 110, .39f, -5, 0, 180);
        public bool Busy => cooling > 0;
        public IReadOnlyList<int> HandOrder => order;
        public bool Dragging => dragging;
        private bool OverTable => dragging && cursor.y > -40;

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
                v.Snap(new CardPose(405, -130, 225, 1.2f, 15, 0, 180));
                v.Fly(pose, i * .063f, .44f, .65f);
            }
            Lock(.67f);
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
            order.Clear();
            foreach (var card in cards) if (card) card.gameObject.SetActive(false);
            Arrange(true, true);
        }

        public void RefreshSelection() => Arrange(false, false);
        public void Resolve() => Arrange(true, false);

        private void Lock(float time)
        {
            cooling = time;
            CancelGesture();
        }

        private void Arrange(bool animate, bool opening)
        {
            System.Array.Clear(present, 0, present.Length);
            foreach (var g in ghosts) if (g) g.gameObject.SetActive(false);
            order.RemoveAll(id => !round.Hand.Contains(id));
            foreach (int id in round.Hand) if (!order.Contains(id)) order.Add(id);

            var move = round.Preview;
            LayoutBoard(move != null ? move.Groups : round.Table, move != null, animate, opening);
            for (int i = 0; i < order.Count; i++)
            {
                int id = order[i];
                Place(id, HandPose(i), animate, opening ? .11f + i * .045f : .08f + i * .019f);
                cards[id].Chosen = round.IsSelected(id);
            }
            int queued = Mathf.Min(round.Pile.Count, 3);
            for (int i = 0; i < queued; i++)
                Place(round.Pile[i], new CardPose(624 + (i - (queued - 1) * .5f) * 65,
                    12, 58, .065f), animate, i * .035f);
            for (int i = 0; i < deck.Length; i++) deck[i].gameObject.SetActive(round.Pile.Count > 3);

            for (int id = 0; id < cards.Length; id++)
            {
                var v = cards[id];
                if (!v || !v.Active || present[id]) continue;
                v.Chosen = false;
                if (animate) v.Fly(Stack, 0, .24f, .8f);
                else v.gameObject.SetActive(false);
            }
            if (animate) Lock(dealDuration + (opening ? .45f : .225f));
        }

        private void Place(int id, CardPose pose, bool animate, float delay)
        {
            bool wasPresent = cards[id] && cards[id].Active;
            var view = Get(id);
            present[id] = true;
            view.Chosen = false;
            view.FollowTime = settleTime;
            if (!wasPresent) view.Snap(Stack);
            if (animate)
            {
                float distance = Vector2.Distance(view.Center, pose.Location);
                if (distance > 3 || !wasPresent)
                    view.Fly(pose, wasPresent ? Mathf.Min(.10f, delay) : delay,
                        dealDuration, Mathf.Clamp(distance * .00145f, .22f, 1.38f));
                else view.Target = pose;
            }
            else view.Target = pose;
        }

        private void LayoutBoard(int[][] groups, bool preview, bool animate, bool opening)
        {
            // Pack whole melds into rows without ever wrapping one meld across two lines.
            int rows = 1;
            rowStart[0] = 0;
            float row = 0, longest = 0;
            for (int i = 0; i < groups.Length; i++)
            {
                float units = groups[i].Length * 1.045f;
                if (row > 0 && row + .3f + units > 11.6f)
                {
                    rowStart[rows++] = i;
                    row = 0;
                }
                row += (row > 0 ? .3f : 0) + units;
                longest = Mathf.Max(longest, row);
            }
            rowStart[rows] = groups.Length;
            float width = Mathf.Min(144, 980f / longest, 260f / (rows * 1.53f));
            int ghostCount = 0;
            for (int r = 0; r < rows; r++)
            {
                float units = -.3f;
                for (int i = rowStart[r]; i < rowStart[r+1]; i++) units += groups[i].Length * 1.045f + .3f;
                float x = -12 + (1.045f - units) * width * .5f;
                float y = 126 + ((rows-1)*.5f-r) * width * 1.53f;
                for (int i = rowStart[r]; i < rowStart[r+1]; i++)
                {
                    foreach (int id in groups[i])
                    {
                        var pose = new CardPose(x, y, width);
                        if (preview && round.IsSelected(id))
                        {
                            if (!ghosts[ghostCount]) ghosts[ghostCount] = Spawn();
                            var g = ghosts[ghostCount++];
                            g.Display(id, true);
                            g.Chosen = true;
                            g.Snap(pose);
                        }
                        else Place(id, pose, animate, opening ? (x + 520) * .00018f : (x + 520) * .00009f);
                        x += width * 1.045f;
                    }
                    x += width * .3f;
                }
            }
        }

        private CardPose HandPose(int index)
        {
            float u = index - (order.Count - 1) * .5f;
            return new CardPose(u * 159, -172 - 1.35f*u*u, 148, .265f + .011f*index, -u*1.85f, 7);
        }

        private CardPose CoverPose(int index, bool focus)
        {
            float t = Time.unscaledTime;
            float u = index - 1.5f;
            return new CardPose(316 + 149*u, 46 - 45*u*u + 6*Mathf.Sin(t*1.2f + index) + (focus ? 45 : 0),
                focus ? 322 : 289, focus ? 2.35f : .56f + .395f*index,
                -15*u + Mathf.Cos(t + index), 5 + Mathf.Sin(t*.8f + index)*2, focus ? tilt.x * 5 : 0);
        }

        private void Update()
        {
            if (!game || !prototype) return;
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
                if (cards[i] && cards[i].Active) cards[i].Step(tableCamera, Scale, dt, i == hovered ? 1 : 0);
            foreach (var g in ghosts) if (g && g.Active) g.Step(tableCamera, Scale, dt, 0);
            foreach (var v in deck) if (v.Active) v.Step(tableCamera, Scale, dt, 0);
        }

        private void AnimateHand(int i, float dt)
        {
            int id = order[i];
            var v = cards[id];
            var pose = HandPose(i);
            bool active = hovered == id, held = dragging && pressed == id;
            bool selected = round.IsSelected(id);
            v.Pointer = active ? tilt : default;
            v.FollowTime = held ? dragFollow : settleTime;
            if (held)
            {
                var target = cursor + dragOffset;
                dragRoll = Mathf.Lerp(dragRoll, Mathf.Clamp((lastPointer.x - cursor.x) * .32f, -12, 12),
                    1 - Mathf.Exp(-dt * 18));
                pose = new CardPose(Mathf.Clamp(target.x,-720,720), Mathf.Clamp(target.y,-280,335),
                    170, 1.45f, dragRoll, 12, -dragRoll*.7f);
                lastPointer = cursor;
            }
            else
            {
                if (selected)
                {
                    pose.Location.y += selectionRise;
                    pose.Location.z += .31f;
                    pose.Angles.z *= .55f;
                }
                if (active)
                {
                    pose.Width *= hoverScale;
                    pose.Location.y += selected ? 13 : 25;
                    pose.Location.z += .51f;
                    pose.Angles.x += tilt.y * tiltDegrees;
                    pose.Angles.y = -tilt.x * tiltDegrees;
                    pose.Angles.z *= .48f;
                }
                else if (hovered >= 0 && !dragging)
                {
                    int d = i - order.IndexOf(hovered);
                    pose.Location.x += Mathf.Sign(d)*Mathf.Max(0, 26 - Mathf.Abs(d)*7);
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
                float offset = (cursor.x + dragOffset.x) / 159f + (order.Count - 1) * .5f;
                if (Mathf.Abs(offset - from) > .57f)
                {
                    int to = Mathf.Clamp(Mathf.RoundToInt(offset), 0, order.Count - 1);
                    if (from != to)
                    {
                        order.RemoveAt(from);
                        order.Insert(to, pressed);
                        game.Sound.Hover();
                    }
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
                if (round.Preview != null) game.Submit();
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
                if (Mathf.Abs(d.x) <= 75 && Mathf.Abs(d.y) <= 106) best = hovered;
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

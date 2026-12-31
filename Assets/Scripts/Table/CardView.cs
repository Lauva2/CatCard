using UnityEngine;

namespace CatCard
{
    // XY is measured on a centred 1600x900 design surface. Z is height above the table.
    internal struct CardPose
    {
        public Vector3 Location;
        public Vector3 Angles;
        public Vector3 Bend;
        public float Width;
        public float CoveredEdge; // How much of the right edge sits under the next card.
        public CardPose(float x, float y, float width, float elevation = .065f, float fan = 0,
            float lean = 0, float turn = 0)
        {
            Location = new Vector3(x, y, elevation);
            Angles = new Vector3(lean, turn, fan);
            Bend = default;
            Width = width;
            CoveredEdge = 0;
        }
    }

    public sealed class CardView : MonoBehaviour
    {
        [SerializeField, Range(0, RummyRules.DeckSize - 1)] private int cardId;
        public int CardId => cardId;
        [SerializeField] private MeshRenderer body;
        [SerializeField] private MeshRenderer shadow;
        [SerializeField] private MeshRenderer gleam;
        private int gleamEdge;
        private static readonly int Face = Shader.PropertyToID("_Face");
        private static readonly int Back = Shader.PropertyToID("_Back");
        private static readonly int Selected = Shader.PropertyToID("_Selected");
        private static readonly int Link = Shader.PropertyToID("_Link");
        private static readonly int Aim = Shader.PropertyToID("_Aim");
        private static readonly int Missing = Shader.PropertyToID("_Missing");
        private static readonly int Linen = Shader.PropertyToID("_Linen");
        private static readonly int Plates = Shader.PropertyToID("_Plates");
        private static readonly int Parts = Shader.PropertyToID("_Parts");
        private static readonly int Court = Shader.PropertyToID("_Court");
        private static readonly int Suit = Shader.PropertyToID("_Suit");
        private static readonly int Ghost = Shader.PropertyToID("_Ghost");
        private static readonly int ScoreShade = Shader.PropertyToID("_ScoreShade");
        private static readonly int Foil = Shader.PropertyToID("_Foil");
        private static readonly int Slope = Shader.PropertyToID("_Slope");
        private static readonly int Tally = Shader.PropertyToID("_Tally");
        private static readonly int Glint = Shader.PropertyToID("_Glint");
        private static readonly int Lift = Shader.PropertyToID("_Lift");
        private static readonly int Bend = Shader.PropertyToID("_Bend");
        private MaterialPropertyBlock paperProps, shadowProps;
        private Vector3 velocity, turnVelocity;
        private float widthVelocity, shine, shake;
        private CardPose current, departure;
        private float flight, duration, arc, sweep;
        private float landedAge = 1;
        private const float SlideDuration = .224f;
        private float slideAge = SlideDuration, press, pressSide, kick;
        private ScoreMotion scoreMotion;
        private CourtMotion portrait;
        private CardSkin faceStyle;
        private float lastShade, lastAim;
        internal bool Sliding => slideAge < SlideDuration;
        private bool atRest, lastChosen, lastLinked, recoiling;
        private int lastWidth, lastHeight;
        private CardPose restingPose;
        private Matrix4x4 lastCamera;
        private bool waitInStack;
        internal bool CastShadow = true;
        internal CardPose Target;
        internal bool Chosen;
        internal Vector2 Pointer;
        internal float FollowTime;
        internal bool Active => gameObject.activeSelf;
        internal Vector2 Center => current.Location;
        internal float Height => current.Location.z;

        private void Awake()
        {
            paperProps = new MaterialPropertyBlock();
            shadowProps = new MaterialPropertyBlock();
        }

        internal void BindPrint(CardDeck deck, int front = 0, int back = 0)
        {
            faceStyle = deck.Skin(front);
            faceStyle.Apply(paperProps, cardId);
            var reverse = deck.SkinBack(back);
            if (reverse) paperProps.SetTexture(Back, reverse);
            paperProps.SetTexture(Linen, deck.Linen);
            int rank = RummyRules.Rank(cardId);
            if (rank >= 11 && !portrait.Printed && body.sharedMaterial != deck.PreviewPaper)
            {
                portrait = new CourtMotion(rank);
                paperProps.SetTexture(Plates, deck.Plates);
                paperProps.SetTexture(Parts, deck.Parts(rank));
                paperProps.SetFloat(Suit, RummyRules.Suit(cardId));
            }
            body.SetPropertyBlock(paperProps);
        }

        internal void ReactToScore() => portrait.Score();

        internal void Snap(CardPose pose)
        {
            Target = current = pose;
            portrait.Reset();
            flight = duration = widthVelocity = shine = shake = press = kick = 0;
            scoreMotion = default;
            gleamEdge = 0;
            gleam.enabled = false;
            slideAge = SlideDuration;
            landedAge = 1;
            atRest = false;
            waitInStack = false;
            body.enabled = true;
            shadow.enabled = CastShadow;
            velocity = turnVelocity = Vector3.zero;
            Pointer = default;
        }

        internal void Fly(CardPose to, float delay, float seconds, float lift, bool fromDeck = false)
        {
            portrait.Reset();
            Target = to;
            departure = current;
            flight = -delay;
            duration = seconds;
            arc = lift;
            // A refill may be requested after Update. Hide the pooled mesh
            // immediately so its old hand pose cannot flash for a frame.
            waitInStack = fromDeck;
            body.enabled = !waitInStack;
            shadow.enabled = CastShadow && !waitInStack;
            sweep = Mathf.Clamp((departure.Location.x - to.Location.x) * .055f, -36f, 36f);
            shake = press = kick = 0;
            scoreMotion = default;
            gleamEdge = 0;
            gleam.enabled = false;
            slideAge = SlideDuration;
            landedAge = 1;
            atRest = false;
            velocity = turnVelocity = Vector3.zero;
            widthVelocity = 0;
        }

        // Preview and ghost copies share paper, never a live card's transform.
        internal void Preview(CardView original, Material paper, CardPose pose, bool ghost = false, bool missing = false)
        {
            cardId = original.cardId;
            CastShadow = false;
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            body.sharedMaterial = paper;
            body.sortingOrder = ghost ? -1 : 0;
            paperProps.SetTexture(Face, original.body.sharedMaterial.GetTexture(Face));
            faceStyle = original.faceStyle;
            faceStyle.Apply(paperProps, cardId);
            paperProps.SetFloat(Ghost, ghost ? 0 : -1);
            paperProps.SetFloat(Missing, missing ? 1 : 0);
            if (ghost)
            {
                // Keep the impression just above the tabletop, beneath real cards.
                pose.Location.z = .018f;
                Snap(pose);
            }
            else
            {
                var from = pose;
                from.Width *= .93f;
                Snap(from);
                Fly(pose, 0, .125f, .025f);
            }
            // A UI click may arrive after Update. The pooled mesh still carries
            // the previous face and transform until Step applies both together.
            body.enabled = false;
        }

        internal void FadeGhost(float opacity)
        {
            paperProps.SetFloat(Ghost, opacity);
            body.SetPropertyBlock(paperProps);
        }

        internal void StartSort(int index)
        {
            departure = current;
            slideAge = -index * .013f;
            recoiling = false;
            velocity = turnVelocity = Vector3.zero;
            widthVelocity = 0;
            atRest = false;
        }

        internal void Recoil()
        {
            StartSort(0);
            recoiling = true;
        }

        internal void StopSort() => slideAge = SlideDuration;

        internal bool TapTable(float x)
        {
            if (press > .72f) return false;
            press = 1;
            pressSide = x < 0 ? -1 : 1;
            atRest = false;
            return true;
        }

        internal void Nudge() => shake = 1;
        internal void MarkPlayed() => landedAge = 0;
        internal void SelectKick() => kick = 1;
        internal void CountPoints(ScoreMotion motion, int edge = 0)
        {
            scoreMotion = motion;
            gleamEdge = edge;
            gleam.enabled = false;
            // A beat can start after Update. Show the edge in that same frame.
            paperProps.SetVector(Tally, scoreMotion.Ink);
            paperProps.SetFloat(Foil, 0);
            body.SetPropertyBlock(paperProps);
            landedAge = 1;
            atRest = false;
        }

        private void UpdateGleam()
        {
            // The two small glints sit in the printed face's local space on
            // opposite edges, clear of both corner indices even while tilted.
            float light = scoreMotion.Gleam(Time.unscaledTimeAsDouble, gleamEdge < 0);
            gleam.enabled = light > .04f;
            if (!gleam.enabled)
            {
                if (!scoreMotion.Active) gleamEdge = 0;
                return;
            }
            var tr = gleam.transform;
            tr.localPosition = new Vector3(.21f * gleamEdge, .715f * gleamEdge, -.044f);
            tr.localRotation = Quaternion.Euler(0, 0, gleamEdge * (18 - 22 * light));
            tr.localScale = Vector3.one * (light * (gleamEdge > 0 ? .36f : .285f));
        }

        // Returns true once, when this card makes contact at the end of a flight.
        internal bool Step(Camera cam, float pixelScale, float dt, float highlight, float shade = 0,
            bool linked = false, float pulse = 0, float aim = 0)
        {
            // After settling, the shader still receives changing room light.
            // The stationary mesh and material properties need no CPU updates.
            if (atRest && !portrait.Active && linked == lastLinked && pulse == 0 && shade == lastShade && aim == lastAim &&
                kick <= 0 && highlight == 0 && shake <= 0 && landedAge >= .34f &&
                Chosen == lastChosen && Target.Location == restingPose.Location && Target.Angles == restingPose.Angles &&
                Target.Width == restingPose.Width && Target.Bend == restingPose.Bend &&
                lastWidth == Screen.width && lastHeight == Screen.height && lastCamera == cam.cullingMatrix)
                return false;
            atRest = false;
            bool landed = false;
            if (Sliding)
            {
                // A short stagger across the fan. Cards travelling left take
                // the high path so crossing sheets never share a plane.
                slideAge += dt * (recoiling ? 1.2f : 1);
                float t = Mathf.Clamp01(slideAge / SlideDuration);
                float ease = recoiling ? 1 - (1 - t) * (1 - t) * (1 - 1.9f * t) : t * t * (3 - 2 * t);
                float hop = 4 * t * (1 - t);
                current.Location = Vector3.Lerp(departure.Location, Target.Location, ease);
                if (recoiling)
                {
                    // A small overshoot in the plane of the fan, never below it.
                    Vector2 delta = Target.Location - departure.Location;
                    current.Location += (Vector3)Vector2.ClampMagnitude(delta, 280) * Mathf.Max(0, ease - 1);
                    current.Location.z += .18f * hop;
                }
                else
                {
                    float travel = Mathf.Clamp((departure.Location.x - Target.Location.x) / 310, -1, 1);
                    current.Location.y += hop * (Chosen ? 5 : 7 + 9 * Mathf.Abs(travel));
                    current.Location.z += hop * (.12f + .66f * Mathf.Max(0, travel));
                }
                current.Angles = Vector3.Lerp(departure.Angles, Target.Angles, ease);
                current.Width = Mathf.Lerp(departure.Width, Target.Width, ease);
                current.Bend = Vector3.Lerp(departure.Bend, Target.Bend, ease);
            }
            else if (duration > 0)
            {
                flight += dt;
                if (waitInStack && flight < 0) return false;
                if (waitInStack)
                {
                    body.enabled = true;
                    shadow.enabled = CastShadow;
                    waitInStack = false;
                }
                float t = Mathf.Clamp01(flight / duration);
                // Start briskly, then decelerate along the arc. Finish the flip above
                // the surface so the card lands face-up without cutting through it.
                float eased = 1 - (1 - t) * (1 - t) * (1 + .68f * t);
                current.Location = Vector3.Lerp(departure.Location, Target.Location, eased);
                float h = 4 * t * (1 - t);
                float flip = Mathf.SmoothStep(0, 1, (t - .055f) / .695f);
                current.Location.z += arc * h * (1.18f - .36f * t);
                current.Location.y += (24 * arc + Mathf.Abs(sweep)) * h;
                current.Location.x -= sweep * h * .5f;
                current.Width = Mathf.Lerp(departure.Width, Target.Width, eased);
                current.Angles = Vector3.Lerp(departure.Angles, Target.Angles, eased);
                current.Angles.y = Mathf.Lerp(departure.Angles.y, Target.Angles.y, flip);
                current.Angles.x += 7 * arc * h;
                current.Angles.z += h * sweep * .26f;
                current.Bend = Vector3.Lerp(departure.Bend, Target.Bend, eased) +
                    new Vector3(.106f, .067f, sweep * .002f) * (arc * h);
                if (t >= 1)
                {
                    duration = 0;
                    landed = true;
                }
            }
            else
            {
                float tau = Mathf.Max(.01f, FollowTime);
                current.Location = Vector3.SmoothDamp(current.Location, Target.Location, ref velocity, tau, Mathf.Infinity, dt);
                current.Width = Mathf.SmoothDamp(current.Width, Target.Width, ref widthVelocity, tau, Mathf.Infinity, dt);
                current.Angles = Vector3.SmoothDamp(current.Angles, Target.Angles, ref turnVelocity, tau, Mathf.Infinity, dt);
                current.Bend = Vector3.Lerp(current.Bend, Target.Bend, 1 - Mathf.Exp(-dt * 26));
            }
            shake = Mathf.Max(0, shake - dt * 4.8f);
            shine = Mathf.Lerp(shine, highlight, 1 - Mathf.Exp(-dt * 23));
            kick = Mathf.Max(0, kick - dt / .16f);
            press = Mathf.Max(0, press - dt / .24f);
            float dip = Mathf.Sin(Mathf.Sqrt(1 - press) * Mathf.PI) * press;
            float contact = Mathf.Clamp01(landedAge / .34f);
            float bounce = Mathf.Sin(Mathf.Min(1, contact * 2) * Mathf.PI);
            if (pulse == 0 && !Sliding && !scoreMotion.Active && kick <= 0 && press <= 0 && duration == 0 && landedAge >= .34f && highlight == 0 && shake <= 0 &&
                shine < .001f && (current.Location - Target.Location).sqrMagnitude < .00001f &&
                Mathf.Abs(current.Width - Target.Width) < .002f &&
                (current.Angles - Target.Angles).sqrMagnitude < .00001f &&
                (current.Bend - Target.Bend).sqrMagnitude < .0000001f)
            {
                atRest = true;
                lastChosen = Chosen;
                lastLinked = linked;
                current = restingPose = Target;
                velocity = turnVelocity = Vector3.zero;
                widthVelocity = shine = 0;
                lastWidth = Screen.width;
                lastHeight = Screen.height;
                lastCamera = cam.cullingMatrix;
            }
            var pose = current;
            var glint = new Vector4(Pointer.x, shine, 2 * contact - .35f, 1 - contact);
            pose.CoveredEdge = Target.CoveredEdge;
            Vector4 ink = scoreMotion.Active ? scoreMotion.Sample(Time.unscaledTimeAsDouble, ref pose, ref glint) : default;
            Vector3 v = pose.Location;
            v.x += Mathf.Sin(shake * 16) * 7 * shake;
            v.y -= 4 * dip;
            v.z += bounce * .027f;
            var ray = cam.ScreenPointToRay(new Vector3(Screen.width * .5f + v.x * pixelScale,
                Screen.height * .5f + v.y * pixelScale, 0));
            Vector3 world = ray.GetPoint((v.z - ray.origin.y) / ray.direction.y);
            float depth = Vector3.Dot(cam.transform.forward, world - cam.transform.position);
            float width = pose.Width * pixelScale * depth * 2f /
                          (cam.projectionMatrix.m11 * Screen.height);
            transform.position = world;
            Vector3 a = pose.Angles;
            a.z -= pressSide * dip * 2.8f;
            a.z += kick * Mathf.Sin((1 - kick) * 2 * Mathf.PI) * 2.35f;
            body.transform.localRotation = Quaternion.Euler(90, 0, 0) *
                Quaternion.Euler(-a.x, a.y, a.z);
            body.transform.localScale = Vector3.one * (width * (1 - .059f * dip + .019f * pulse));
            paperProps.SetFloat(Selected, Chosen ? 1 : 0);
            paperProps.SetFloat(Link, linked ? .78f : pulse);
            paperProps.SetFloat(Aim, aim);
            if (portrait.Printed) paperProps.SetVector(Court, portrait.Step(dt, highlight > 0, Pointer));
            lastAim = aim;
            lastShade = shade;
            paperProps.SetFloat(ScoreShade, shade);
            paperProps.SetVector(Tally, ink);
            paperProps.SetFloat(Foil, scoreMotion.Gilded ? ink.w : 0);
            paperProps.SetVector(Glint, glint);
            // At first contact the centre stops while the edges are still moving.
            float curl = bounce * (1 - contact);
            paperProps.SetVector(Bend, pose.Bend + new Vector3(.061f, .043f, .018f) * curl);
            body.SetPropertyBlock(paperProps);
            if (gleamEdge != 0) UpdateGleam();
            if (!CastShadow)
            {
                if (!body.enabled) body.enabled = true;
                return landed;
            }
            float elevation = Mathf.Max(v.z, .01f);
            shadow.transform.localPosition = new Vector3(.2f * elevation, .004f - v.z, -.28f * elevation);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, a.z);
            shadow.transform.localScale = new Vector3(1.65f * Mathf.Max(.16f, Mathf.Abs(Mathf.Cos(a.y * Mathf.Deg2Rad))),
                2.07f, 1) * width;
            shadowProps.SetFloat(Lift, elevation);
            // Height gradient across the sheet in shadow-quad coordinates.
            shadowProps.SetVector(Slope, new Vector4(body.transform.right.y * width, body.transform.up.y * width, 0, 0));
            shadow.SetPropertyBlock(shadowProps);
            return landed;
        }

        public bool Hit(Ray ray, out Vector2 uv, float extra = 0)
        {
            Transform tr = body.transform;
            var plane = new Plane(tr.forward, tr.position);
            if (!plane.Raycast(ray, out float dist)) { uv = default; return false; }
            Vector3 local = tr.InverseTransformPoint(ray.GetPoint(dist));
            uv = new Vector2(local.x * 2, local.y * (24f / 17f));
            // The rounded corner should not intercept the card underneath it.
            float dx = Mathf.Max(0, Mathf.Abs(local.x) - .42f);
            float dy = Mathf.Max(0, Mathf.Abs(local.y) - .628333f);
            float radius = .08f + extra * .5f;
            return dx * dx + dy * dy <= radius * radius;
        }
    }
}

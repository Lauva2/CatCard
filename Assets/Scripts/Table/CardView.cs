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
        public CardPose(float x, float y, float width, float elevation = .065f, float fan = 0,
            float lean = 0, float turn = 0)
        {
            Location = new Vector3(x, y, elevation);
            Angles = new Vector3(lean, turn, fan);
            Bend = default;
            Width = width;
        }
    }

    public sealed class CardView : MonoBehaviour
    {
        [SerializeField, Range(0, RummyRules.DeckSize - 1)] private int cardId;
        public int CardId => cardId;
        [SerializeField] private MeshRenderer body;
        [SerializeField] private MeshRenderer shadow;
        private static readonly int Selected = Shader.PropertyToID("_Selected");
        private static readonly int Glint = Shader.PropertyToID("_Glint");
        private static readonly int Lift = Shader.PropertyToID("_Lift");
        private static readonly int Bend = Shader.PropertyToID("_Bend");
        private MaterialPropertyBlock paperProps, shadowProps;
        private Vector3 velocity, turnVelocity;
        private float widthVelocity, shine, shake, tap, tapAge;
        private CardPose current, departure;
        private float flight, duration, arc, sweep;
        private float landedAge = 1;
        private bool atRest, lastChosen;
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

        internal void Snap(CardPose pose)
        {
            Target = current = pose;
            flight = duration = widthVelocity = shine = shake = tap = 0;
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
            Target = to;
            departure = current;
            flight = -delay;
            duration = seconds;
            arc = lift;
            waitInStack = fromDeck && delay > 0;
            sweep = Mathf.Clamp((departure.Location.x - to.Location.x) * .055f, -36f, 36f);
            tap = shake = 0;
            landedAge = 1;
            atRest = false;
            velocity = turnVelocity = Vector3.zero;
            widthVelocity = 0;
        }

        internal void Nudge() => shake = 1;
        internal void MarkPlayed() => landedAge = 0;

        internal void Tap(float sign)
        {
            tap = sign;
            tapAge = 0;
        }

        // Returns true once, when this card makes contact at the end of a flight.
        internal bool Step(Camera cam, float pixelScale, float dt, float highlight)
        {
            // After settling, the shader still receives changing room light.
            // The stationary mesh and material properties need no CPU updates.
            if (atRest && highlight == 0 && shake <= 0 && tap == 0 && landedAge >= .34f &&
                Chosen == lastChosen && Target.Location == restingPose.Location && Target.Angles == restingPose.Angles &&
                Target.Width == restingPose.Width && Target.Bend == restingPose.Bend &&
                lastWidth == Screen.width && lastHeight == Screen.height && lastCamera == cam.cullingMatrix)
                return false;
            atRest = false;
            bool landed = false;
            if (duration > 0)
            {
                flight += dt;
                if (waitInStack && flight < 0)
                {
                    body.enabled = shadow.enabled = false;
                    return false;
                }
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
            Vector3 v = current.Location;
            v.x += Mathf.Sin(shake * 16) * 7 * shake;
            tapAge += dt;
            landedAge += dt;
            if (tapAge > .34f) tap = 0;
            float pop = tapAge > .34f ? 0 : tap * Mathf.Sin(tapAge * 26) * Mathf.Exp(-tapAge * 11);
            v.y += pop * 9;
            float contact = Mathf.Clamp01(landedAge / .34f);
            float bounce = Mathf.Sin(Mathf.Min(1, contact * 2) * Mathf.PI);
            v.z += bounce * .027f;
            if (duration == 0 && landedAge >= .34f && highlight == 0 && tap == 0 && shake <= 0 &&
                shine < .001f && (current.Location - Target.Location).sqrMagnitude < .00001f &&
                Mathf.Abs(current.Width - Target.Width) < .002f &&
                (current.Angles - Target.Angles).sqrMagnitude < .00001f &&
                (current.Bend - Target.Bend).sqrMagnitude < .0000001f)
            {
                atRest = true;
                lastChosen = Chosen;
                current = restingPose = Target;
                v = current.Location;
                velocity = turnVelocity = Vector3.zero;
                widthVelocity = shine = 0;
                lastWidth = Screen.width;
                lastHeight = Screen.height;
                lastCamera = cam.cullingMatrix;
            }
            var ray = cam.ScreenPointToRay(new Vector3(Screen.width * .5f + v.x * pixelScale,
                Screen.height * .5f + v.y * pixelScale, 0));
            Vector3 world = ray.GetPoint((v.z - ray.origin.y) / ray.direction.y);
            float depth = Vector3.Dot(cam.transform.forward, world - cam.transform.position);
            float width = current.Width * pixelScale * depth * 2f /
                          (cam.projectionMatrix.m11 * Screen.height);
            transform.position = world;
            Vector3 a = current.Angles;
            body.transform.localRotation = Quaternion.Euler(90, 0, 0) *
                Quaternion.Euler(-a.x, a.y, a.z);
            body.transform.localScale = Vector3.one * (width * (1 + .06f * pop));
            paperProps.SetFloat(Selected, Chosen ? 1 : 0);
            paperProps.SetVector(Glint, new Vector4(Pointer.x, shine, 2 * contact - .35f, 1 - contact));
            paperProps.SetVector(Bend, current.Bend + new Vector3(.03f * bounce, .09f * pop, 0));
            body.SetPropertyBlock(paperProps);
            if (!CastShadow) return landed;
            float elevation = Mathf.Max(v.z, .01f);
            shadow.transform.localPosition = new Vector3(.2f * elevation, .004f - v.z, -.28f * elevation);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, a.z);
            shadow.transform.localScale = new Vector3(1.65f * Mathf.Max(.16f, Mathf.Abs(Mathf.Cos(a.y * Mathf.Deg2Rad))),
                2.07f, 1) * width;
            shadowProps.SetFloat(Lift, elevation);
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

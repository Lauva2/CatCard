using UnityEngine;

namespace CatCard
{
    // XY is measured on a centred 1600x900 design surface. Z is real height above the felt.
    internal struct CardPose
    {
        public Vector3 Location;
        public Vector3 Angles;
        public float Width;
        public CardPose(float x, float y, float width, float elevation = .065f, float fan = 0,
            float lean = 0, float turn = 0)
        {
            Location = new Vector3(x, y, elevation);
            Angles = new Vector3(lean, turn, fan);
            Width = width;
        }
    }

    public sealed class CardView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer body;
        [SerializeField] private MeshRenderer shadow;
        private static readonly int Cell = Shader.PropertyToID("_Cell");
        private static readonly int Glint = Shader.PropertyToID("_Glint");
        private static readonly int Lift = Shader.PropertyToID("_Lift");
        private MaterialPropertyBlock paperProps, shadowProps;
        private Vector3 velocity, turnVelocity;
        private float widthVelocity, shine, shake, tap, tapAge;
        private int id;
        private bool ghost;
        private CardPose current, departure;
        private float flight, duration, arc;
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

        internal void Display(int card, bool preview = false)
        {
            if (!Active || id != card || ghost != preview)
            {
                id = card;
                ghost = preview;
                name = preview ? "Preview " + RummyRules.Name(id) : "Card " + RummyRules.Name(id);
                shadow.enabled = !preview;
                gameObject.SetActive(true);
            }
        }

        internal void Snap(CardPose pose)
        {
            Target = current = pose;
            flight = duration = widthVelocity = shine = shake = tap = 0;
            velocity = turnVelocity = Vector3.zero;
            Pointer = default;
        }

        internal void Fly(CardPose to, float delay, float seconds, float lift)
        {
            Target = to;
            departure = current;
            flight = -delay;
            duration = seconds;
            arc = lift;
            velocity = turnVelocity = Vector3.zero;
            widthVelocity = 0;
        }

        internal void Nudge() => shake = 1;

        internal void Tap(float sign)
        {
            tap = sign;
            tapAge = 0;
        }

        internal void Step(Camera cam, float pixelScale, float dt, float highlight)
        {
            if (duration > 0)
            {
                flight += dt;
                float t = Mathf.Clamp01(flight / duration);
                float eased = t * t * (3 - 2 * t);
                current.Location = Vector3.Lerp(departure.Location, Target.Location, eased);
                float h = 4 * t * (1 - t);
                current.Location.z += arc * h;
                current.Location.y += 28 * arc * h;
                current.Width = Mathf.Lerp(departure.Width, Target.Width, eased);
                current.Angles = Vector3.Lerp(departure.Angles, Target.Angles, eased);
                current.Angles.z += h * 7 * Mathf.Sign(departure.Location.x - Target.Location.x);
                if (t >= 1) duration = 0;
            }
            else
            {
                float tau = Mathf.Max(.01f, FollowTime);
                current.Location = Vector3.SmoothDamp(current.Location, Target.Location, ref velocity, tau, Mathf.Infinity, dt);
                current.Width = Mathf.SmoothDamp(current.Width, Target.Width, ref widthVelocity, tau, Mathf.Infinity, dt);
                current.Angles = Vector3.SmoothDamp(current.Angles, Target.Angles, ref turnVelocity, tau, Mathf.Infinity, dt);
            }
            shake = Mathf.Max(0, shake - dt * 4.8f);
            shine = Mathf.Lerp(shine, highlight, 1 - Mathf.Exp(-dt * 23));
            Vector3 v = current.Location;
            v.x += Mathf.Sin(shake * 16) * 7 * shake;
            tapAge += dt;
            float pop = tapAge > .34f ? 0 : tap * Mathf.Sin(tapAge * 33) * Mathf.Exp(-tapAge * 13);
            v.y += pop * 12;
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
            paperProps.SetVector(Cell, new Vector4(id % 6, 5 - id / 6, Chosen ? 1 : 0, ghost ? 1 : 0));
            paperProps.SetVector(Glint, new Vector4(Pointer.x, shine, 0, 0));
            body.SetPropertyBlock(paperProps);
            if (ghost || !shadow.enabled) return;
            float elevation = Mathf.Max(v.z, .01f);
            shadow.transform.localPosition = new Vector3(.2f * elevation, .004f - v.z, -.28f * elevation);
            shadow.transform.localRotation = Quaternion.Euler(90, 0, a.z);
            shadow.transform.localScale = new Vector3(1.65f * Mathf.Max(.16f, Mathf.Abs(Mathf.Cos(a.y * Mathf.Deg2Rad))),
                2.07f, 1) * width;
            shadowProps.SetFloat(Lift, Mathf.Clamp01(elevation / 1.15f));
            shadow.SetPropertyBlock(shadowProps);
        }

        public bool Hit(Ray ray, out Vector2 uv, float extra = 0)
        {
            Transform tr = body.transform;
            var plane = new Plane(tr.forward, tr.position);
            if (!plane.Raycast(ray, out float dist)) { uv = default; return false; }
            Vector3 local = tr.InverseTransformPoint(ray.GetPoint(dist));
            uv = new Vector2(local.x * 2, local.y * (24f / 17f));
            return Mathf.Abs(uv.x) <= 1 + extra && Mathf.Abs(uv.y) <= 1 + extra;
        }
    }
}

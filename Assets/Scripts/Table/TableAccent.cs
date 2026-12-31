using UnityEngine;

namespace CatCard
{
    // Each accent has its own pivot. Disabling the component leaves the sculpture
    // at rest. Position and rotation are relative to the authored pose in the prefab.
    public sealed class TableAccent : MonoBehaviour
    {
        public enum Kind { Kitten, Leaf, Yarn, Mouse, Tail, Bell, Cup, Feather, Lantern, Needle, Book, Button }
        public Kind kind;
        public float phase;
        public Transform[] joints = System.Array.Empty<Transform>();

        [Tooltip("Local touch path along the strap, loose thread, wire or leaf.")]
        public Transform pathRoot;
        public Vector3[] path = System.Array.Empty<Vector3>();
        public float pathRadius = .12f;

        private Vector3 rest;
        private Quaternion neutral;
        private Quaternion[] rotations;
        private float touchedAt = -10;

        internal void Bind()
        {
            rest = transform.localPosition;
            neutral = transform.localRotation;
            rotations = new Quaternion[joints.Length];
            for (int i = 0; i < joints.Length; i++) rotations[i] = joints[i].localRotation;
        }

        private static float Pulse(float t, float duration)
        {
            float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
            return s * s;
        }

        internal bool TryTouch(float age)
        {
            if (age - touchedAt < .27f) return false;
            touchedAt = age;
            return true;
        }

        internal bool Hit(Ray ray)
        {
            // The few moving pieces only need a handful of local hit volumes.
            // Using their live transforms keeps them aligned on wider tables.
            float scale = Mathf.Abs(transform.lossyScale.x);
            bool Hits(Vector3 centre, float radius) =>
                Vector3.Dot(centre - ray.origin, ray.direction) > 0 &&
                Vector3.Cross(centre - ray.origin, ray.direction).sqrMagnitude <= radius*radius*scale*scale;

            // Project a slender prop onto the plane of the pointer, so that
            // even a tap between the two ends hits its entire visible length.
            bool Along(Vector3 a, Vector3 b, float radius)
            {
                var line = b - a;
                var projected = Vector3.ProjectOnPlane(line, ray.direction);
                float t = Vector3.Dot(ray.origin - a, projected) / Mathf.Max(.00001f, projected.sqrMagnitude);
                return Hits(a + line * Mathf.Clamp01(t), radius);
            }

            if (pathRoot)
                for (int i = 1; i < path.Length; i++)
                    if (Along(pathRoot.TransformPoint(path[i-1]), pathRoot.TransformPoint(path[i]), pathRadius))
                        return true;

            bool hit;
            switch (kind)
            {
                case Kind.Cup:
                    hit = Hits(transform.TransformPoint(0, 0, .103f), 1.07f) ||
                          Hits(transform.TransformPoint(0, 0, .64f), .84f) ||
                          Hits(transform.TransformPoint(-1, 0, .54f), .29f);
                    break;
                case Kind.Feather:
                    var clasp = transform.TransformPoint(0, .10f, .09f);
                    hit = Along(clasp, transform.TransformPoint(.38f, 1.72f, .09f), .31f) ||
                          Along(clasp, transform.TransformPoint(-.30f, 1.4f, .06f), .27f);
                    break;
                case Kind.Needle:
                    hit = Along(transform.position, transform.TransformPoint(0, 1.70f, 0), .15f);
                    break;
                case Kind.Lantern:
                    hit = Along(transform.position, transform.TransformPoint(0, -.59f, 0), .13f) ||
                          Hits(transform.TransformPoint(0, -.59f, 0), .38f);
                    break;
                case Kind.Mouse:
                    hit = Hits(transform.TransformPoint(0, -.18f, .36f), .51f)
                       || Hits(transform.TransformPoint(0, .48f, .33f), .36f);
                    break;
                case Kind.Button: hit = Hits(transform.TransformPoint(0, 0, .06f), .26f); break;
                case Kind.Book:
                    var local = new Ray(transform.InverseTransformPoint(ray.origin),
                        transform.InverseTransformDirection(ray.direction));
                    hit = new Bounds(new Vector3(0, 0, .17f), new Vector3(2.24f, 2.74f, .34f)).IntersectRay(local);
                    break;
                case Kind.Yarn: hit = Hits(transform.position, .74f); break;
                case Kind.Bell: hit = Hits(transform.TransformPoint(0, -.33f, .092f), .35f); break;
                case Kind.Tail:
                    hit = false;
                    for (int i = 0; i < joints.Length && !hit; i++)
                    {
                        float t = (i + .5f) / joints.Length;
                        float x = .13f * Mathf.Sin(Mathf.PI*t) - .48f * t*t*t;
                        hit = Hits(joints[i].TransformPoint(x, .215f, .39f), .39f);
                    }
                    break;
                default: return false;
            }
            return hit;
        }

        // Toys block ambient light even directly beneath the key light.
        // Local Y follows the length of the imported Blender objects.
        internal void CastContact(Tabletop table)
        {
            var pivot = transform;
            switch (kind)
            {
                case Kind.Cup:
                    table.ContactShadow(pivot.position, pivot.position, 1.32f, .78f);
                    break;
                case Kind.Feather:
                    table.ContactShadow(pivot.position, pivot.TransformPoint(0, 1.58f, .09f), .43f, .49f);
                    break;
                case Kind.Needle:
                    table.ContactShadow(pivot.TransformPoint(0, .16f, 0), pivot.TransformPoint(0, 1.68f, 0), .14f, .63f);
                    break;
                case Kind.Mouse:
                    table.ContactShadow(pivot.TransformPoint(0, -.38f, 0), pivot.TransformPoint(0, .46f, 0),
                        .69f, .68f - Mathf.Clamp01(pivot.position.y * 5) * .5f);
                    break;
                case Kind.Book:
                    table.ContactShadow(pivot.TransformPoint(0, -.49f, 0), pivot.TransformPoint(0, .49f, 0), 1.41f, .51f);
                    break;
                case Kind.Button:
                    table.ContactShadow(pivot.position, pivot.position, .29f, .58f);
                    break;
                case Kind.Yarn:
                    table.ContactShadow(pivot.position, pivot.position, 1.02f, .73f);
                    break;
                case Kind.Bell:
                    var bell = pivot.TransformPoint(0, -.33f, .092f);
                    table.ContactShadow(bell, bell, .44f, .58f);
                    break;
                case Kind.Tail when joints.Length == 7:
                    // Follow the curve of the skinned mesh relative to its bones.
                    var middle = joints[3].TransformPoint(.09f, 0, 0);
                    var bend = joints[5].TransformPoint(-.074f, 0, 0);
                    var tip = joints[6].TransformPoint(-.39f, .32f, 0);
                    table.ContactShadow(joints[0].position, middle, .58f, .61f);
                    table.ContactShadow(middle, bend, .54f, .5f);
                    table.ContactShadow(bend, tip, .48f, .45f - Mathf.Clamp01(tip.y) * .33f);
                    break;
            }
        }

        internal void Pose(float time, float reaction, float amount, float push, float attention)
        {
            float t = time + phase;
            float response = Pulse(reaction, .58f);
            float pet = time - touchedAt;
            Vector3 offset = default, euler = default;
            switch (kind)
            {
                case Kind.Cup:
                    // Only the cup turns inside the stationary saucer.
                    euler.y = -7 * Mathf.Sin(13 * pet) * Mathf.Exp(-3.5f * pet);
                    break;
                case Kind.Feather:
                    float swish = Mathf.Sin(12*pet) * Mathf.Exp(-2.7f*pet);
                    euler.y = 3.4f * Mathf.Sin(1.9f*t) + 19*swish + 6*response;
                    euler.x = -2 * response - 6 * Mathf.Abs(swish);
                    break;
                case Kind.Needle:
                    euler.y = 3.7f * Mathf.Sin(14 * pet) * Mathf.Exp(-3.97f * pet);
                    break;
                case Kind.Lantern:
                    float swingTime = Mathf.Min(pet, reaction);
                    euler.y = 4.1f * Mathf.Sin(1.86f*t) + 19 * Mathf.Sin(10*swingTime)
                        * Mathf.Exp(-2.38f*swingTime);
                    break;
                case Kind.Leaf:
                    float wind = Mathf.Sin(1.35f * t) + .4f * Mathf.Sin(t * 2.1f) +
                                 3.8f * Mathf.Sin(11 * pet) * Mathf.Exp(-3.2f * pet);
                    euler = new Vector3(2.8f * wind, 4.2f * Mathf.Sin(t * .83f), 3.6f * wind);
                    break;
                case Kind.Button:
                    float flip = Pulse(pet, .42f);
                    offset.y = .12f * flip;
                    euler.x = -17 * flip;
                    euler.y = 36 * Mathf.Sin(14 * pet) * Mathf.Exp(-4 * pet);
                    break;
                case Kind.Book:
                    float nudge = Pulse(pet, .48f);
                    offset = new Vector3(-.088f, .054f, .069f) * nudge;
                    euler = new Vector3(-2.1f, -4.8f, 0) * nudge;
                    break;
                case Kind.Yarn:
                    // Blend a player's tap into the paw's push. Adding the
                    // full distances can roll the yarn into the first card.
                    amount = Mathf.Min(1, amount);
                    float roll = Mathf.Lerp(.25f * push + .062f * response, .42f, Pulse(pet, 1.35f));
                    offset.x = roll;
                    offset.z = .3f * push;
                    euler.z = -roll / .72f * Mathf.Rad2Deg;
                    euler.x = offset.z / .72f * Mathf.Rad2Deg;
                    break;
                case Kind.Mouse:
                    float hop = Pulse(t % 7.2f, 1.14f) + Pulse(pet, .49f);
                    offset = new Vector3(.035f * hop, .053f * hop + .024f * response + .17f * Pulse(pet, .49f), .18f * hop);
                    euler = new Vector3(-5 * hop, 8 * hop - 4 * response, -5 * hop);
                    break;
                case Kind.Tail:
                    // Successive joints follow the base with a delay, producing
                    // a travelling curl along a single weighted mesh.
                    for (int i = 0; i < joints.Length; i++)
                    {
                        float wave = Mathf.Sin(t * 1.17f - .6f * i);
                        float flick = Pulse(reaction - .042f * i, .63f) + 1.9f * Pulse(pet - .039f * i, .47f);
                        float yaw = (3.5f + i * .7f) * wave + (i - 2.5f) * 2.2f * flick;
                        joints[i].localRotation = rotations[i] * Quaternion.Euler(
                            amount * (flick + .65f * (1 + wave) + attention * .95f), 0, yaw * amount);
                    }
                    break;
                case Kind.Bell:
                    float tick = t % 6.83f;
                    float sway = Mathf.Sin(tick * 4.6f) * Mathf.Exp(-1.15f * tick);
                    float swing = Mathf.Sin(pet * 16) * Mathf.Exp(-3.2f * pet);
                    euler.y = 11 * sway + 10 * Mathf.Sin(reaction * 13) * Mathf.Exp(-4 * reaction) + 32 * swing;
                    euler.x = -16 * Mathf.Abs(swing);
                    euler.z = 3 * sway;
                    break;
            }
            // FBX preserves the local Blender pivots. Local Y runs along the
            // limb, Z is vertical and X is mirrored on import.
            transform.localPosition = rest + neutral * (new Vector3(-offset.x, offset.z, offset.y) * amount);
            transform.localRotation = neutral * Quaternion.Euler(new Vector3(-euler.x, euler.z, euler.y) * amount);
        }
    }
}

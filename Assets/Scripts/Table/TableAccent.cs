using UnityEngine;

namespace CatCard
{
    // Each accent has its own pivot. Disabling the component leaves the sculpture
    // at rest. Position and rotation are relative to the authored pose in the prefab.
    public sealed class TableAccent : MonoBehaviour
    {
        public enum Kind { Kitten, Leaf, Yarn, Mouse, Tail, Bell }
        public Kind kind;
        public float phase;
        public Transform[] joints = System.Array.Empty<Transform>();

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

        internal bool Touch(Ray ray, float age)
        {
            // The few moving pieces only need a handful of local hit volumes.
            // Using their live transforms keeps them aligned on wider tables.
            float scale = Mathf.Abs(transform.lossyScale.x);
            bool Hits(Vector3 centre, float radius) =>
                Vector3.Cross(centre - ray.origin, ray.direction).sqrMagnitude <= radius*radius*scale*scale;
            bool hit;
            switch (kind)
            {
                case Kind.Mouse:
                    hit = Hits(transform.TransformPoint(0, -.18f, .36f), .51f)
                       || Hits(transform.TransformPoint(0, .48f, .33f), .36f);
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
            if (hit) touchedAt = age;
            return hit;
        }

        // Toys block ambient light even directly beneath the key light.
        // Local Y follows the length of the imported Blender objects.
        internal void CastContact(Tabletop table)
        {
            var pivot = transform;
            switch (kind)
            {
                case Kind.Mouse:
                    table.ContactShadow(pivot.TransformPoint(0, -.38f, 0), pivot.TransformPoint(0, .46f, 0),
                        .69f, .68f - Mathf.Clamp01(pivot.position.y * 5) * .5f);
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

        internal void Pose(float time, float reaction, float amount)
        {
            float t = time + phase;
            float response = Pulse(reaction, .58f);
            float pet = time - touchedAt;
            Vector3 offset = default, euler = default;
            switch (kind)
            {
                case Kind.Leaf:
                    float wind = Mathf.Sin(1.35f * t) + .4f * Mathf.Sin(t * 2.1f);
                    euler = new Vector3(2.8f * wind, 4.2f * Mathf.Sin(t * .83f), 3.6f * wind);
                    break;
                case Kind.Yarn:
                    float roll = .16f * Pulse(t % 7.2f, 2.15f) + .062f * response + .42f * Pulse(pet, 1.35f);
                    offset.x = roll;
                    euler.z = -roll / .72f * Mathf.Rad2Deg;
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
                            amount * (flick + .65f * (1 + wave)), 0, yaw * amount);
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

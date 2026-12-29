using UnityEngine;

namespace CatCard
{
    // Each accent has its own pivot. Disabling the component leaves the sculpture
    // at rest. Position and rotation are relative to the authored pose in the prefab.
    public sealed class TableAccent : MonoBehaviour
    {
        public enum Kind { Paw, Leaf, Yarn, Mouse, Tail, Bell }
        public Kind kind;
        public float phase;
        public Transform[] joints = System.Array.Empty<Transform>();

        private Vector3 rest;
        private Quaternion neutral;
        private Quaternion[] rotations;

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

        // Feet and toys block ambient light even directly beneath the key light.
        // Local Y follows the length of the imported Blender objects.
        internal void CastContact(Tabletop table)
        {
            var pivot = transform;
            switch (kind)
            {
                case Kind.Paw:
                    table.ContactShadow(pivot.TransformPoint(0, -1.3f, 0), pivot.TransformPoint(0, .26f, 0),
                        .85f, .72f - Mathf.Clamp01(pivot.position.y * 4) * .6f);
                    break;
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
            Vector3 offset = default, euler = default;
            switch (kind)
            {
                case Kind.Paw:
                    // Reach, touch down, then draw the wrist back. Each toe flexes
                    // around its own knuckle, slightly later than the previous one.
                    float beat = t % 8.4f;
                    float reach = Pulse(beat, 2.1f);
                    float lift = Pulse(beat, .86f) + .7f * Pulse(beat - 1.24f, .78f);
                    offset = new Vector3(-.05f * reach, .135f * lift + .04f * response,
                        .43f * reach + .085f * response + .022f * Mathf.Sin(t * 1.72f));
                    euler = new Vector3(-7 * lift, -4 * reach, 4 * lift);
                    for (int i = 0; i < joints.Length; i++)
                    {
                        float press = Pulse(beat - .74f - .035f * i, .65f) + .6f * response;
                        joints[i].localRotation = rotations[i] * Quaternion.Euler(
                            (4 * lift - 4 * press) * amount, 0, (i - 1.5f) * press * 4 * amount);
                    }
                    break;
                case Kind.Leaf:
                    float wind = Mathf.Sin(1.35f * t) + .4f * Mathf.Sin(t * 2.1f);
                    euler = new Vector3(2.8f * wind, 4.2f * Mathf.Sin(t * .83f), 3.6f * wind);
                    break;
                case Kind.Yarn:
                    float roll = .16f * Pulse(t % 7.2f, 2.15f) + .062f * response;
                    offset.x = roll;
                    euler.z = -roll / .72f * Mathf.Rad2Deg;
                    break;
                case Kind.Mouse:
                    float hop = Pulse(t % 7.2f, 1.14f);
                    offset = new Vector3(.035f * hop, .053f * hop + .024f * response, .18f * hop);
                    euler = new Vector3(-5 * hop, 8 * hop - 4 * response, -5 * hop);
                    break;
                case Kind.Tail:
                    // Successive joints follow the base with a delay, producing
                    // a travelling curl along a single weighted mesh.
                    for (int i = 0; i < joints.Length; i++)
                    {
                        float wave = Mathf.Sin(t * 1.17f - .6f * i);
                        float flick = Pulse(reaction - .042f * i, .63f);
                        float yaw = (3.5f + i * .7f) * wave + (i - 2.5f) * 2.2f * flick;
                        joints[i].localRotation = rotations[i] * Quaternion.Euler(
                            amount * (flick + .65f * (1 + wave)), 0, yaw * amount);
                    }
                    break;
                case Kind.Bell:
                    float tick = t % 6.83f;
                    float sway = Mathf.Sin(tick * 4.6f) * Mathf.Exp(-1.15f * tick);
                    euler.y = 11 * sway + 10 * Mathf.Sin(reaction * 13) * Mathf.Exp(-4 * reaction);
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

using UnityEngine;

namespace CatCard
{
    // All marks and loose fibres share one pre-baked mesh. Unused footprints
    // cost no draw calls once the last tap has settled.
    [System.Serializable]
    public sealed class TableTap
    {
        public enum Surface { Walnut, Cardboard, Knit, Sill }
        public Surface material;
        public MeshRenderer effect;
        public AudioClip light, firm;
        [Range(0, 1)] public float volume = .4f;
        [Range(.35f, 1)] public float duration = .68f;

        public const int Capacity = 6;
        private static readonly int Hits = Shader.PropertyToID("_Hits");
        private static readonly int Finish = Shader.PropertyToID("_Finish");
        private readonly Vector4[] hits = new Vector4[Capacity];
        private MaterialPropertyBlock block;
        private int next;
        private float cooldown;

        internal void Clear()
        {
            if (effect) effect.enabled = false;
            System.Array.Clear(hits, 0, hits.Length);
            cooldown = 0;
            next = 0;
        }

        internal bool Play(Ray ray, float width, TableAudio sound)
        {
            if (cooldown > 0 || width <= 0 || ray.direction.y >= -.0001f) return false;
            float distance = -ray.origin.y / ray.direction.y;
            if (distance <= 0) return false;
            Vector3 p = ray.GetPoint(distance);
            // Store x in board space, so resizing the window keeps a print
            // attached to the same spot on the wood, cardboard or fabric.
            float x = p.x / width;
            float far = material == Surface.Sill ? 4.44f : 5.06f;
            if (Mathf.Abs(x) > 8.14f || p.z < -4.03f || p.z > far) return false;
            float corner = Mathf.Max(0, Mathf.Abs(x) - 7.66f);
            float end = Mathf.Max(0, Mathf.Abs(p.z - .52f) - 4.06f);
            if (corner * corner + end * end > .48f * .48f) return false;

            // Variation is deliberately independent of the deal RNG.
            float turn = Mathf.Repeat(next * .618f + .31f, 1) - .5f;
            hits[next] = new Vector4(x, p.z, 1, turn);
            if (sound) sound.TapSurface((next & 1) == 0 ? light : firm, volume,
                1 + turn * .11f, Mathf.Clamp(x / 8, -1, 1) * .31f);
            next = (next + 1) % Capacity;
            cooldown = .055f;
            if (effect)
            {
                effect.enabled = true;
                Tick(0, width);
            }
            return true;
        }

        internal void Tick(float dt, float width)
        {
            cooldown = Mathf.Max(0, cooldown - dt);
            if (!effect || !effect.enabled) return;
            bool visible = false;
            for (int i = 0; i < hits.Length; i++)
            {
                hits[i].z = Mathf.Max(0, hits[i].z - dt / duration);
                visible |= hits[i].z > 0;
            }
            effect.enabled = visible;
            if (!visible) return;
            if (block == null) block = new MaterialPropertyBlock();
            block.SetVector(Finish, new Vector4(width, (int)material, 0, 0));
            block.SetVectorArray(Hits, hits);
            effect.SetPropertyBlock(block);
        }
    }
}

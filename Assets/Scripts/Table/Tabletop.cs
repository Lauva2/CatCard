using UnityEngine;

namespace CatCard
{
    // The surface of each model is at y = 0,
    // the plane used for picking, landing and casting soft card contact shadows.
    public sealed class Tabletop : MonoBehaviour
    {
        public enum LightSetting { Afternoon, Sunset, Moonlight, Lamplight }
        public LightSetting lighting;
        public Transform furniture, props;
        public TableTap tap = new TableTap();
        public bool animate = true;
        [Range(0, 1)] public float windowLight = 1;
        [Range(0, 1.5f)] public float atmosphere = 1;
        [Range(0, 1.5f)] public float movement = 1;

        private static readonly int Window = Shader.PropertyToID("_CatWindow");
        private static readonly int Lamp = Shader.PropertyToID("_CatLamp");
        private static readonly int Room = Shader.PropertyToID("_CatRoom");
        private static readonly int Contact = Shader.PropertyToID("_CatContact");
        private TableAccent[] accents;
        private TableKitten visitor;
        private Renderer[] surfaces;
        private MaterialPropertyBlock shading;
        private readonly Vector4[] contacts = new Vector4[10];
        private int written;
        private (Transform pivot, Vector3 home, bool alignWithCards)[] anchors;
        private float age, width, reaction = 10, lanternTap = 10;
        private Light sun;

        public void Show(Light key, float aspect)
        {
            gameObject.SetActive(true);
            sun = key;
            tap.Clear();
            if (accents == null)
            {
                accents = props.GetComponentsInChildren<TableAccent>(true);
                foreach (var accent in accents) accent.Bind();
                visitor = props.GetComponentInChildren<TableKitten>(true);
                if (visitor) visitor.Bind();
                surfaces = System.Array.FindAll(furniture.GetComponentsInChildren<Renderer>(true),
                    r => r.sharedMaterial && r.sharedMaterial.HasProperty("_TableMap"));
                shading = new MaterialPropertyBlock();
                anchors = new (Transform, Vector3, bool)[props.childCount];
                for (int i = 0; i < anchors.Length; i++)
                {
                    var pivot = props.GetChild(i);
                    bool hangingLights = System.Array.Exists(accents, a =>
                        a.kind == TableAccent.Kind.Lantern && a.transform.IsChildOf(pivot));
                    anchors[i] = (pivot, pivot.localPosition, hangingLights);
                }
            }
            sun.color = lighting == LightSetting.Moonlight ? new Color(.75f,.85f,1) :
                lighting == LightSetting.Sunset ? new Color(1,.87f,.72f) :
                lighting == LightSetting.Lamplight ? new Color(1,.87f,.71f) : new Color(1,.95f,.87f);
            sun.shadowStrength = .86f;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .22f;
            sun.shadowCustomResolution = 2048;
            Tick(0, aspect);
        }

        public void React() => reaction = 0;

        public void Watch(Vector2 pointer, float clearance)
        {
            if (visitor && visitor.isActiveAndEnabled && animate)
                visitor.Watch(pointer, clearance, age);
        }

        public bool TryTap(Ray ray, TableAudio sound = null)
        {
            if (TryTouch(ray, out var kind, out bool blocked))
            {
                if (sound) sound.Touch(kind);
                return true;
            }
            return !blocked && tap.Play(ray, width, sound);
        }

        public bool TryTouch(Ray ray, out TableAccent.Kind kind) => TryTouch(ray, out kind, out _);

        // Test the visible silhouette even during a toy's cooldown. Repeated
        // taps on the cat or cup must not leak through to the table beneath.
        private bool TryTouch(Ray ray, out TableAccent.Kind kind, out bool blocked)
        {
            kind = TableAccent.Kind.Kitten;
            blocked = true;
            bool ready = animate && movement > 0;
            if (visitor && visitor.isActiveAndEnabled && visitor.Hit(ray))
            {
                if (!ready || !visitor.TryPet(age)) return false;
                return true;
            }
            foreach (var accent in accents)
            {
                if (!accent.gameObject.activeInHierarchy || !accent.Hit(ray)) continue;
                if (!ready || !accent.enabled || !accent.TryTouch(age)) return false;
                if (accent.kind == TableAccent.Kind.Lantern) lanternTap = 0;
                kind = accent.kind;
                return true;
            }
            blocked = false;
            return false;
        }

        public void Tick(float dt, float aspect)
        {
            // Extend the boards for wider displays, but never stretch the cat or toys.
            float ratio = aspect * (9f / 16f);
            if (!Mathf.Approximately(ratio, width))
            {
                width = ratio;
                furniture.localScale = new Vector3(ratio, 1, 1);
                float fit = Mathf.Min(1, ratio);
                // The lights hang above the score line. Keep them inside the
                // play area on ultrawide displays, clear of the pause button.
                foreach (var (pivot, home, alignWithCards) in anchors)
                {
                    var p = home;
                    p.x *= alignWithCards ? fit : ratio;
                    pivot.localPosition = p;
                    pivot.localScale = Vector3.one * fit;
                }
            }

            tap.Tick(dt, width);
            if (animate)
            {
                age += dt;
                reaction += dt;
                lanternTap += dt;
            }
            float side = lighting == LightSetting.Sunset ? -1 : 1;
            float breeze = windowLight * (Mathf.Sin(.51f * age) + .33f * Mathf.Sin(1.26f * age));
            // Slow movement of the window light is independent of the quicker
            // leaf shadows. Evaluate once here for the table, props and cards.
            float drift = .31f * Mathf.Sin(.17f * age) + .14f * Mathf.Sin(.061f * age);
            float transmission = .94f + .06f * Mathf.Cos(.36f * age);
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.55f * side + .028f * breeze, -1, -.54f));
            Shader.SetGlobalVector(Window, new Vector4(age, side, windowLight, lighting == LightSetting.Moonlight ? 1 : 0));
            Shader.SetGlobalVector(Lamp, new Vector4(width, breeze, drift, transmission));
            float pulse = Mathf.Min(reaction, lanternTap);
            float glow = 1 + movement * .72f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(pulse / .84f));
            Shader.SetGlobalVector(Room, new Vector4(atmosphere, movement,
                props.gameObject.activeInHierarchy ? glow : 0, lighting == LightSetting.Lamplight ? 1 : 0));
            written = 0;
            if (props.gameObject.activeSelf)
            {
                if (visitor && visitor.isActiveAndEnabled)
                    visitor.Pose(this, age, animate ? dt : 0, reaction, movement);
                foreach (var accent in accents)
                {
                    if (!accent.gameObject.activeInHierarchy) continue;
                    if (accent.enabled) accent.Pose(age, reaction, movement);
                    accent.CastContact(this);
                }
            }
            System.Array.Clear(contacts, written, contacts.Length - written);
            foreach (var surface in surfaces)
            {
                surface.GetPropertyBlock(shading);
                shading.SetVectorArray(Contact, contacts);
                surface.SetPropertyBlock(shading);
            }
        }

        // Up to five soft contacts on the wood or fabric. Supplying these per
        // renderer keeps the preview and the active game independent.
        internal void ContactShadow(Vector3 a, Vector3 b, float radius, float opacity)
        {
            if (written >= contacts.Length) return;
            float x = b.x - a.x, z = b.z - a.z;
            float lengthSquared = Mathf.Max(.00001f, x*x + z*z);
            radius *= Mathf.Min(1, width);
            contacts[written++] = new Vector4(a.x, a.z, x, z);
            contacts[written++] = new Vector4(x / lengthSquared, z / lengthSquared,
                1 / Mathf.Max(.00001f, radius * radius), opacity);
        }

        private void OnDisable()
        {
            tap.Clear();
            if (!Application.IsPlaying(gameObject)) return;
            Shader.SetGlobalVector(Window, Vector4.zero);
            Shader.SetGlobalVector(Lamp, Vector4.zero);
            Shader.SetGlobalVector(Room, Vector4.zero);
        }
    }
}

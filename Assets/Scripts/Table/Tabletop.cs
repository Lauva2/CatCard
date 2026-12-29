using UnityEngine;

namespace CatCard
{
    // The surface of each model is at y = 0,
    // the plane used for picking, landing and casting soft card contact shadows.
    public sealed class Tabletop : MonoBehaviour
    {
        public enum LightSetting { Afternoon, Sunset, Moonlight }
        public LightSetting lighting;
        public Transform furniture, props;
        public bool animate = true;
        [Range(0, 1)] public float windowLight = 1;
        [Range(0, 1.5f)] public float movement = 1;

        private static readonly int Window = Shader.PropertyToID("_CatWindow");
        private static readonly int Lamp = Shader.PropertyToID("_CatLamp");
        private static readonly int Contact = Shader.PropertyToID("_CatContact");
        private TableAccent[] accents;
        private TableKitten visitor;
        private float lastTouch = -1;
        private Renderer[] surfaces;
        private MaterialPropertyBlock shading;
        private readonly Vector4[] contacts = new Vector4[8];
        private int written;
        private Vector3[] anchors;
        private float age, width, reaction = 10;
        private Light sun;

        public void Show(Light key, float aspect)
        {
            gameObject.SetActive(true);
            sun = key;
            if (accents == null)
            {
                accents = props.GetComponentsInChildren<TableAccent>(true);
                foreach (var accent in accents) accent.Bind();
                visitor = props.GetComponentInChildren<TableKitten>(true);
                if (visitor) visitor.Bind();
                surfaces = System.Array.FindAll(furniture.GetComponentsInChildren<Renderer>(true),
                    r => r.sharedMaterial && r.sharedMaterial.HasProperty("_TableMap"));
                shading = new MaterialPropertyBlock();
                anchors = new Vector3[props.childCount];
                for (int i = 0; i < anchors.Length; i++) anchors[i] = props.GetChild(i).localPosition;
            }
            sun.color = lighting == LightSetting.Moonlight ? new Color(.75f,.85f,1) :
                lighting == LightSetting.Sunset ? new Color(1,.87f,.72f) : new Color(1,.95f,.87f);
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

        // A tap on a prop never participates in selecting, exchanging or playing cards.
        public bool TryTouch(Ray ray, out TableAccent.Kind kind)
        {
            kind = TableAccent.Kind.Kitten;
            if (!animate || movement <= 0 || !props.gameObject.activeInHierarchy || age - lastTouch < .54f)
                return false;
            if (visitor && visitor.isActiveAndEnabled && visitor.TryPet(ray, age))
            {
                lastTouch = age;
                return true;
            }
            foreach (var accent in accents)
            {
                if (!accent.isActiveAndEnabled || !accent.Touch(ray, age)) continue;
                kind = accent.kind;
                lastTouch = age;
                return true;
            }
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
                for (int i = 0; i < anchors.Length; i++)
                {
                    var pivot = props.GetChild(i);
                    var p = anchors[i];
                    p.x *= ratio;
                    pivot.localPosition = p;
                    pivot.localScale = Vector3.one * fit;
                }
            }

            if (animate)
            {
                age += dt;
                reaction += dt;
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

        // Up to four soft contacts on the wood or fabric. Supplying these per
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
            if (!Application.IsPlaying(gameObject)) return;
            Shader.SetGlobalVector(Window, Vector4.zero);
            Shader.SetGlobalVector(Lamp, Vector4.zero);
        }
    }
}

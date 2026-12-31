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
        [Tooltip("Optional bird and shooting star masks for the light on this table.")]
        public Texture2D skylight;
        public Transform reachingPaw;
        public TableTap tap = new TableTap();
        public bool animate = true;
        [Range(0, 1)] public float windowLight = 1;
        [Range(0, 1.5f)] public float atmosphere = 1;
        [Range(0, 1.5f)] public float movement = 1;

        private static readonly int Window = Shader.PropertyToID("_CatWindow");
        private static readonly int Lamp = Shader.PropertyToID("_CatLamp");
        private static readonly int Room = Shader.PropertyToID("_CatRoom");
        private static readonly int Contact = Shader.PropertyToID("_CatContact");
        private static readonly int SkyMask = Shader.PropertyToID("_SkyMask");
        private static readonly int SkyPass = Shader.PropertyToID("_SkyPass");
        private TableAccent[] accents;
        private TableKitten visitor;
        private Transform paw;
        private Renderer[] surfaces;
        private MaterialPropertyBlock shading;
        private readonly Vector4[] contacts = new Vector4[10];
        private int written;
        private (Transform pivot, Vector3 home, bool alignWithCards)[] anchors;
        private float age, width, reaction = 10, lanternTap = 10;
        private float progress, daylight, attentionGoal, wonAt = -10;
        internal float Attention { get; private set; }
        internal float WinTime => age - wonAt;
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
                if (reachingPaw) paw = Instantiate(reachingPaw, transform);
                surfaces = System.Array.FindAll(furniture.GetComponentsInChildren<Renderer>(true),
                    r => r.sharedMaterial && r.sharedMaterial.HasProperty("_TableMap"));
                shading = new MaterialPropertyBlock();
                if (skylight)
                    foreach (var surface in surfaces)
                    {
                        surface.GetPropertyBlock(shading);
                        shading.SetTexture(SkyMask, skylight);
                        surface.SetPropertyBlock(shading);
                    }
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

        // Only committed scores reach the table. Restoring a completed round
        // updates the light and gaze without replaying the winning gesture.
        internal void SetProgress(int score, int target, bool celebrate)
        {
            if (visitor) visitor.EndStrokes();
            progress = target > 0 ? Mathf.Clamp01((float)score / target) : 0;
            attentionGoal = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.67f, .92f, progress));
            wonAt = celebrate && animate ? age : -10;
        }

        internal void CheckStroke(Ray ray)
        {
            if (visitor && visitor.SleepingPets > 0 && !visitor.Hit(ray)) visitor.EndStrokes();
        }

        public void Watch(Vector2 pointer, float clearance)
        {
            if (visitor && visitor.isActiveAndEnabled && animate)
                visitor.Watch(pointer, clearance, age);
        }

        public bool TryTap(Ray ray, TableAudio sound = null) => TryTap(ray, sound, out _);

        internal bool TryTap(Ray ray, TableAudio sound, out int sleepingPets)
        {
            sleepingPets = 0;
            if (TryTouch(ray, out var kind, out bool blocked))
            {
                if (kind == TableAccent.Kind.Kitten && visitor) sleepingPets = visitor.SleepingPets;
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
                daylight = Mathf.Lerp(daylight, progress, 1 - Mathf.Exp(-dt * .76f));
                Attention = Mathf.Lerp(Attention, attentionGoal, 1 - Mathf.Exp(-dt * 4));
            }
            float side = lighting == LightSetting.Sunset ? -1 : 1;
            float breeze = windowLight * (Mathf.Sin(.51f * age) + .33f * Mathf.Sin(1.26f * age));
            // Slow movement of the window light is independent of the quicker
            // leaf shadows. Evaluate once here for the table, props and cards.
            float drift = .31f * Mathf.Sin(.17f * age) + .14f * Mathf.Sin(.061f * age);
            if (lighting == LightSetting.Afternoon) drift -= .84f * daylight;
            float transmission = .94f + .06f * Mathf.Cos(.36f * age);
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.55f * side + .028f * breeze, -1, -.54f));
            Shader.SetGlobalVector(Window, new Vector4(age, side, windowLight, lighting == LightSetting.Moonlight ? 1 : 0));
            Shader.SetGlobalVector(Lamp, new Vector4(width, breeze, drift, transmission));
            float pulse = Mathf.Min(reaction, lanternTap);
            float glow = 1 + movement * .72f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(pulse / .84f));
            Shader.SetGlobalVector(Room, new Vector4(atmosphere, movement,
                props.gameObject.activeInHierarchy ? glow : 0, lighting == LightSetting.Lamplight ? 1 : 0));
            written = 0;
            float push = paw ? Reach() : 0;
            if (props.gameObject.activeSelf)
            {
                if (visitor && visitor.isActiveAndEnabled)
                    visitor.Pose(this, age, animate ? dt : 0, reaction, movement);
                foreach (var accent in accents)
                {
                    if (!accent.gameObject.activeInHierarchy) continue;
                    if (accent.enabled) accent.Pose(age, reaction, movement, push, Attention);
                    accent.CastContact(this);
                }
            }
            System.Array.Clear(contacts, written, contacts.Length - written);
            Vector4 sky = skylight ? PassingLight() : Vector4.zero;
            foreach (var surface in surfaces)
            {
                surface.GetPropertyBlock(shading);
                shading.SetVectorArray(Contact, contacts);
                if (skylight) shading.SetVector(SkyPass, sky);
                surface.SetPropertyBlock(shading);
            }
        }

        private static float Rise(float time, float duration) => Mathf.SmoothStep(0, 1, time / duration);
        private float Cycle(float first, float period) => Mathf.Repeat(age - first, period);

        // Only the active table clock drives the gesture. Neither wall time
        // nor the shuffle RNG advances it when the game is paused.
        private float Reach()
        {
            bool wool = lighting == LightSetting.Lamplight;
            float t = Cycle(7.2f, 18.4f);
            float win = WinTime;
            // If the goal arrives mid-reach, fold it into the single victory
            // gesture. A second idle reach must not start behind the results.
            bool play = wool && (wonAt < 0 || t > win);
            float reach = play ? Rise(t, .52f) * (1 - Rise(t - .73f, .51f)) : 0;
            if (wonAt >= 0) reach *= 1 - Rise(win - .15f, .08f);
            float pat = Rise(win, .15f) * (1 - Rise(win - .25f, .18f));
            float press = Rise(win - .16f, .08f) * (1 - Rise(win - .24f, .12f));
            float amount = Mathf.Max(reach, pat);
            bool visible = props.gameObject.activeInHierarchy && movement > 0 && amount > .01f;
            if (paw.gameObject.activeSelf != visible) paw.gameObject.SetActive(visible);
            if (visible)
            {
                float fit = Mathf.Min(1, width);
                // The winning tap lands just beside the yarn, so the ball does
                // not hide the fingers. Keep the cuff beyond the near edge.
                float x = wool ? Mathf.Lerp(-6.22f, -5.5f, pat) : -5.5f;
                paw.localPosition = new Vector3(x * width + .11f * amount,
                    .67f + .19f * pat - .47f * press,
                    -5.17f + (1.54f + .47f * (1 - fit)) * amount + .09f * press);
                paw.localRotation = Quaternion.Euler(69.65f, 0, -24 + 12 * amount - 7 * press);
                paw.localScale = new Vector3(1 + .13f * press, 1 - .12f * press, 1) * (1.62f * fit);
                if (!wool) ContactShadow(paw.position, paw.position, .81f, .27f + .36f * press);
            }
            // A quick push, then the loose thread draws the ball gently back.
            return play ? Rise(t - .4f, .51f) * (1 - Rise(t - 1, 1.47f)) : 0;
        }

        private Vector4 PassingLight()
        {
            bool moon = lighting == LightSetting.Moonlight;
            float t = moon ? Cycle(8.7f, 23.7f) / 1.38f : Cycle(6.3f, 18.3f) / 1.94f;
            if (t >= 1) return Vector4.zero;
            float strength = Rise(t, .19f) * (1 - Rise(t - .72f, .28f))
                * atmosphere * windowLight * Mathf.Clamp01(movement);
            if (moon)
                return new Vector4(-3.2f - 4.8f * t, 3.62f - 2.2f * t, strength, 1);
            return new Vector4(-8.5f + 7.6f * t, 1.73f - 2.55f * t, -strength,
                .81f + .19f * Mathf.Sin(31 * t));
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

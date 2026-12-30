using UnityEngine;

namespace CatCard
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class TableAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip slide, deal, land, rustle, chirp;
        [SerializeField] private AudioClip musicLoop;
        [SerializeField, Range(0, 1)] private float musicVolume = .16f;
        private AudioSource chime, visitor, music;
        private readonly AudioSource[] paper = new AudioSource[4];
        private readonly AudioSource[] notes = new AudioSource[5];
        private readonly AudioSource[] taps = new AudioSource[3];
        private int tapVoice;
        private AudioClip bell;
        private float hoverTime, landingTime;
        private int voice, noteVoice;
        public bool Muted => chime.mute;

        private void Awake()
        {
            // Separate short paper transients from the longer ringing and cat
            // sounds. Changing the pitch of a new card cannot retune the bell.
            chime = Configure(GetComponent<AudioSource>());
            visitor = Configure(gameObject.AddComponent<AudioSource>());
            for (int i = 0; i < paper.Length; i++) paper[i] = Configure(gameObject.AddComponent<AudioSource>());
            for (int i = 0; i < notes.Length; i++) notes[i] = Configure(gameObject.AddComponent<AudioSource>());
            for (int i = 0; i < taps.Length; i++) taps[i] = Configure(gameObject.AddComponent<AudioSource>());
            bell = MakeBell();
            // GameManager persists from the menu through all three tables.
            music = Configure(gameObject.AddComponent<AudioSource>());
            music.clip = musicLoop;
            music.loop = true;
            music.volume = musicVolume;
            if (musicLoop) music.Play();
        }

        private static AudioSource Configure(AudioSource channel)
        {
            channel.playOnAwake = false;
            channel.spatialBlend = 0;
            channel.volume = .54f;
            return channel;
        }

        private static AudioClip MakeBell()
        {
            const int rate = 44100;
            int count = (int)(rate * .46f);
            var clip = AudioClip.Create("Collar bell", count, 1, rate, false);
            var data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float env = Mathf.Min(1, t * 500) * Mathf.Min(1, (count-i) / 120f);
                float w = 2 * Mathf.PI * t;
                data[i] = env * (.43f * Mathf.Sin(w * 659.255f) + .17f * Mathf.Sin(w * 988) +
                    .075f * Mathf.Sin(w * 1324)) * Mathf.Exp(-12*t);
            }
            clip.SetData(data, 0);
            return clip;
        }

        private static void Play(AudioSource source, AudioClip clip, float pitch, float volume)
        {
            if (!source || source.mute || !clip) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private void Paper(AudioClip clip, float pitch, float volume)
        {
            voice = (voice + 1) % paper.Length;
            Play(paper[voice], clip, pitch + (voice - 1.5f) * .038f, volume);
        }

        public void Hover()
        {
            if (Time.unscaledTime - hoverTime < .064f) return;
            hoverTime = Time.unscaledTime;
            Paper(slide, 1.27f, .18f);
        }

        public void Grab() => Paper(slide, .96f, .64f);
        internal void Land(bool played, TableTap surface, float x)
        {
            if (Time.unscaledTime - landingTime < (played ? .046f : .052f)) return;
            landingTime = Time.unscaledTime;
            if (played) Paper(land, .94f, .43f);
            else Paper(deal, 1.03f, .30f);
            Contact(surface, x, played ? .56f : .26f, played);
        }

        // Blend the crackle of the paper with a much softer response from the
        // actual tabletop. This plays no tap animation and consumes no tap slot.
        private void Contact(TableTap surface, float x, float weight, bool firm)
        {
            if (surface == null || Muted) return;
            bool fabric = surface.material == TableTap.Surface.Knit;
            float pitch = fabric ? .92f : surface.material == TableTap.Surface.Sill ? 1.08f : 1.17f;
            float gain = surface.volume * weight;
            TapSurface(firm ? surface.firm : surface.light, gain, pitch, Pan(x));
        }

        internal void Settle(TableTap surface, float x, bool accent)
        {
            Paper(land, accent ? .89f : 1.09f, accent ? .25f : .12f);
            Contact(surface, x, accent ? .44f : .24f, accent);
        }

        internal void Touch(TableAccent.Kind kind)
        {
            switch (kind)
            {
                case TableAccent.Kind.Kitten:
                    if (!visitor.isPlaying) Play(visitor, chirp, .98f, .51f);
                    break;
                case TableAccent.Kind.Cup:
                    Play(chime, bell, 1.52f, .26f);
                    break;
                case TableAccent.Kind.Button:
                case TableAccent.Kind.Needle:
                    Paper(land, 1.36f, .33f);
                    break;
                case TableAccent.Kind.Book:
                    Paper(land, .66f, .52f);
                    break;
                case TableAccent.Kind.Lantern:
                    Play(chime, bell, .86f, .35f);
                    break;
                case TableAccent.Kind.Bell:
                    Play(chime, bell, 1.12f, .54f);
                    break;
                default:
                    Paper(rustle, .82f, .29f);
                    break;
            }
        }

        internal void TapSurface(AudioClip clip, float gain, float pitch, float pan)
        {
            // Use independent voices so taps cannot retune a card, a bell or
            // the tail of the previous knock. The pan follows the actual hit.
            var channel = taps[tapVoice];
            tapVoice = (tapVoice + 1) % taps.Length;
            channel.panStereo = pan;
            Play(channel, clip, pitch, gain);
        }

        internal void Sort() => Paper(slide, 1.07f, .38f);
        internal void TapKey() => Paper(land, 1.31f, .32f);
        internal void TapCard() => Paper(deal, .93f, .29f);
        internal void TapStock() => Paper(rustle, 1.16f, .35f);
        public void Shuffle() => Paper(rustle, 1, .53f);
        internal void Release(TableTap surface)
        {
            Paper(land, 1.17f, .37f);
            Contact(surface, 0, .29f, false);
        }
        public void Invalid() => Paper(slide, .61f, .84f);
        // Eight card notes and up to five bonus beats. The last steps
        // resolve back down so even a long hand stays in the bell's range.
        private static readonly float[] Scale =
        {
            .595f, .668f, .794f, .891f, 1f, 1.189f, 1.335f, 1.587f,
            1.335f, 1.498f, 1.587f, 1.335f, 1.189f
        };

        private static float Pan(float x) => Mathf.Clamp(x / 1800, -.25f, .25f);

        private void Note(float pitch, float gain, float pan)
        {
            var source = notes[noteVoice];
            noteVoice = (noteVoice + 1) % notes.Length;
            source.panStereo = pan;
            Play(source, bell, pitch, gain);
        }

        internal void Point(int beat, float x, bool bonus, bool last)
        {
            // A rising G–A–C–D–E phrase, with a little weight on the held note.
            float gain = bonus ? .27f : last ? .285f : .205f + .008f * beat;
            Note(Scale[Mathf.Min(Scale.Length - 1, beat)], gain, Pan(x));
        }

        internal void Score(ScoreTier tier)
        {
            Paper(land, .79f, .4f);
            if (tier == ScoreTier.Paper)
            {
                Play(chime, bell, 1.189f, .32f);
                return;
            }
            // Resolve the melody on C. Add G below it for the gold tier.
            // The largest hands get a spread C major chord across the table.
            Play(chime, bell, 1.587f, tier == ScoreTier.Warm ? .46f : .35f);
            if (tier >= ScoreTier.Gold) Note(1.189f, .26f, .16f);
            if (tier == ScoreTier.Chord)
            {
                Note(.794f, .32f, -.18f);
                Note(1f, .23f, -.06f);
            }
        }

        public void Victory() => Play(chime, bell, 1.5f, .66f);

        public void ToggleMute()
        {
            bool mute = !Muted;
            music.mute = visitor.mute = chime.mute = mute;
            foreach (var channel in paper) channel.mute = mute;
            foreach (var channel in notes) channel.mute = mute;
            foreach (var channel in taps) channel.mute = mute;
        }

        private void OnDestroy()
        {
            if (bell) Destroy(bell);
        }
    }
}

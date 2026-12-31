using UnityEngine;

namespace CatCard
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class TableAudio : MonoBehaviour
    {
        [System.Serializable]
        private struct ClipPair
        {
            public AudioClip first, second;
            private bool alternate;

            public AudioClip Next()
            {
                alternate = !alternate;
                return alternate ? first : second;
            }
        }

        [SerializeField] private AudioClip slide, deal, land, rustle, chirp;
        [SerializeField] private ClipPair lift, brush, place, stack;
        [SerializeField] private AudioClip bell;
        [SerializeField] private AudioClip garden, rain, night, purr;
        [SerializeField] private AudioClip musicLoop;
        [SerializeField, Range(0, 1)] private float musicVolume = .16f;
        private AudioSource chime, visitor, music;
        private AudioSource ambience, outgoing;
        private float fadeIn, fadeOut, ambienceGain = .054f;
        private bool crossfading;
        private readonly AudioSource[] paper = new AudioSource[4];
        private readonly AudioSource[] notes = new AudioSource[5];
        private readonly AudioSource[] taps = new AudioSource[3];
        private int tapVoice;
        private float hoverTime = -1, landingTime = -1, liftTime = -1;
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
            // GameManager persists from the menu through all three tables.
            music = Configure(gameObject.AddComponent<AudioSource>());
            music.clip = musicLoop;
            music.loop = true;
            music.volume = musicVolume;
            ambience = Configure(gameObject.AddComponent<AudioSource>());
            outgoing = Configure(gameObject.AddComponent<AudioSource>());
            ambience.loop = outgoing.loop = true;
            if (GameManager.Instance) ApplyMix(GameManager.Instance.Progress);
            if (musicLoop) music.Play();
        }

        internal void SetSurface(Tabletop.LightSetting lighting)
        {
            var clip = lighting switch
            {
                Tabletop.LightSetting.Sunset => rain,
                Tabletop.LightSetting.Moonlight => night,
                Tabletop.LightSetting.Lamplight => purr,
                _ => garden
            };
            if (!clip || ambience.clip == clip) return;
            crossfading = true;

            // A quick return to the previous table can reverse the fade in
            // place. For a third table, replace the quieter of the two loops.
            if (outgoing.clip == clip || fadeIn >= fadeOut)
            {
                (ambience, outgoing) = (outgoing, ambience);
                (fadeIn, fadeOut) = (fadeOut, fadeIn);
                if (ambience.clip == clip) return;
            }
            ambience.Stop();
            ambience.clip = clip;
            fadeIn = 0;
            MixAmbience();
            ambience.Play();
        }

        private void Update()
        {
            if (!crossfading) return;
            float step = Time.unscaledDeltaTime / 1.1f;
            fadeIn = Mathf.Min(1, fadeIn + step);
            crossfading = fadeIn < 1;
            fadeOut = crossfading ? Mathf.Max(0, fadeOut - step) : 0;
            MixAmbience();
            if (fadeOut == 0 && outgoing.clip)
            {
                outgoing.Stop();
                outgoing.clip = null;
            }
        }

        private void MixAmbience()
        {
            ambience.volume = ambienceGain * Mathf.Sin(fadeIn * Mathf.PI * .5f);
            outgoing.volume = ambienceGain * Mathf.Sin(fadeOut * Mathf.PI * .5f);
        }

        private static AudioSource Configure(AudioSource channel)
        {
            channel.playOnAwake = false;
            channel.spatialBlend = 0;
            channel.volume = .54f;
            return channel;
        }

        private static void Play(AudioSource source, AudioClip clip, float pitch, float volume)
        {
            if (!source || source.mute || !clip) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }

        private void Paper(AudioClip clip, float pitch, float volume, float pan = 0)
        {
            voice = (voice + 1) % paper.Length;
            paper[voice].panStereo = pan;
            Play(paper[voice], clip, pitch + (voice - 1.5f) * .038f, volume);
        }

        public void Hover()
        {
            if (Time.unscaledTime - hoverTime < .064f) return;
            hoverTime = Time.unscaledTime;
            Paper(brush.Next(), 1.13f, .16f);
        }

        public void Grab()
        {
            if (Time.unscaledTime - liftTime < .036f) return;
            liftTime = Time.unscaledTime;
            Paper(lift.Next(), .97f, .60f);
        }

        internal void Land(bool played, TableTap surface, float x)
        {
            if (Time.unscaledTime - landingTime < (played ? .046f : .052f)) return;
            landingTime = Time.unscaledTime;
            if (played) Paper(place.Next(), .95f, .43f, Pan(x));
            else Paper(deal, 1.03f, .30f, Pan(x));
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
            Paper(place.Next(), accent ? .89f : 1.09f, accent ? .22f : .11f, Pan(x));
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

        internal void Sort() => Paper(brush.Next(), .84f, .38f);
        internal void TapKey() => Paper(land, 1.31f, .32f);
        internal void TapCard() => Paper(deal, .93f, .29f);
        internal void TapStock() => Paper(stack.Next(), 1.08f, .39f, .18f);
        public void Shuffle()
        {
            Paper(stack.Next(), .9f, .32f, .15f);
            Paper(rustle, 1, .43f);
        }
        internal void Release(TableTap surface)
        {
            Paper(place.Next(), 1.09f, .35f);
            Contact(surface, 0, .29f, false);
        }
        public void Invalid() => Paper(slide, .61f, .84f);
        // G4–A4–C5–D5–E5–G5–A5–C6, then a short descending answer.
        // Offsets are semitones from the recorded E5 bell.
        private static readonly int[] Melody = { -9, -7, -4, -2, 0, 3, 5, 8, 5, 3, 0, -2, 3 };

        private static float Pan(float x) => Mathf.Clamp(x / 1800, -.25f, .25f);

        private void Note(int semitones, float gain, float pan)
        {
            var source = notes[noteVoice];
            noteVoice = (noteVoice + 1) % notes.Length;
            source.panStereo = pan;
            Play(source, bell, Mathf.Pow(2, semitones / 12f), gain);
        }

        internal void Point(int beat, float x, bool bonus, bool last)
        {
            int offset = Melody[Mathf.Min(Melody.Length - 1, beat)];
            float gain = bonus ? .235f : last ? .285f : .205f + .008f * beat;
            Note(offset, gain, Pan(x));
            if (bonus) Note(offset - 12, .112f, -.12f);
        }

        internal void Score(ScoreTier tier)
        {
            Paper(land, .79f, .34f);
            // Start with C, add its fifth, then the third and a bright octave.
            Note(-4, .32f, tier == ScoreTier.Paper ? 0 : -.15f);
            if (tier >= ScoreTier.Warm) Note(3, .24f, .16f);
            if (tier >= ScoreTier.Gold) Note(0, .21f, -.04f);
            if (tier == ScoreTier.Chord) Note(8, .20f, .06f);
        }

        public void Victory() => Play(chime, bell, 1.5f, .66f);

        internal void ApplyMix(PlayerProgress settings)
        {
            bool mute = settings.Muted;
            music.mute = visitor.mute = chime.mute = mute;
            music.volume = musicVolume * (settings.Music * .01f);
            float mix = .54f * (settings.Effects * .01f);
            ambience.mute = outgoing.mute = mute;
            ambienceGain = mix * .1f;
            MixAmbience();
            visitor.volume = chime.volume = mix;
            foreach (var channel in paper) { channel.volume = mix; channel.mute = mute; }
            foreach (var channel in notes) { channel.volume = mix; channel.mute = mute; }
            foreach (var channel in taps) { channel.volume = mix; channel.mute = mute; }
        }
    }
}

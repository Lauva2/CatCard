using UnityEngine;

namespace CatCard
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class TableAudio : MonoBehaviour
    {
        [SerializeField] private AudioClip slide, deal, land, rustle, chirp;
        private AudioSource chime, visitor;
        private readonly AudioSource[] paper = new AudioSource[4];
        private AudioClip bell;
        private float hoverTime, landingTime;
        private int voice;
        public bool Muted => chime.mute;

        private void Awake()
        {
            // Separate short paper transients from the longer ringing and cat
            // sounds. Changing the pitch of a new card cannot retune the bell.
            chime = Configure(GetComponent<AudioSource>());
            visitor = Configure(gameObject.AddComponent<AudioSource>());
            for (int i = 0; i < paper.Length; i++) paper[i] = Configure(gameObject.AddComponent<AudioSource>());
            bell = MakeBell();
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
        public void Land(bool played)
        {
            if (Time.unscaledTime - landingTime < (played ? .046f : .052f)) return;
            landingTime = Time.unscaledTime;
            if (played) Paper(land, .94f, .55f);
            else Paper(deal, 1.03f, .34f);
        }

        internal void Touch(TableAccent.Kind kind)
        {
            switch (kind)
            {
                case TableAccent.Kind.Kitten:
                    if (!visitor.isPlaying) Play(visitor, chirp, .98f, .51f);
                    break;
                case TableAccent.Kind.Bell:
                    Play(chime, bell, 1.12f, .54f);
                    break;
                default:
                    Paper(rustle, .82f, .29f);
                    break;
            }
        }

        public void Shuffle() => Paper(rustle, 1, .53f);
        public void Release() => Paper(land, 1.17f, .43f);
        public void Invalid() => Paper(slide, .61f, .84f);
        public void Score(int multiplier) => Play(chime, bell, .76f + .13f * multiplier, .49f);
        public void Victory() => Play(chime, bell, 1.5f, .66f);

        public void ToggleMute()
        {
            bool mute = !Muted;
            visitor.mute = chime.mute = mute;
            foreach (var channel in paper) channel.mute = mute;
        }

        private void OnDestroy()
        {
            if (bell) Destroy(bell);
        }
    }
}

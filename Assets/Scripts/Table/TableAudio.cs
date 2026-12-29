using UnityEngine;

namespace CatCard
{
    // Short, deterministic paper and bell transients. No imported songs or sound packs.
    [RequireComponent(typeof(AudioSource))]
    public sealed class TableAudio : MonoBehaviour
    {
        private AudioSource source;
        private AudioClip paper, bell;
        private float hoverTime, landingTime;
        private int alternation;
        public bool Muted => source.mute;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = .48f;
            paper = Make(false);
            bell = Make(true);
        }

        private static AudioClip Make(bool musical)
        {
            const int rate = 44100;
            int count = (int)(rate * (musical ? .46f : .115f));
            var clip = AudioClip.Create(musical ? "Collar bell" : "Card slide", count, 1, rate, false);
            var data = new float[count];
            var rng = new System.Random(221);
            float low = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)rng.NextDouble() * 2 - 1;
                low = low * .8f + noise * .2f;
                float env = Mathf.Min(1, t * 500) * Mathf.Min(1, (count-i) / 120f);
                float w = 2*Mathf.PI*t;
                data[i] = env * (musical ?
                    (.43f*Mathf.Sin(w*659.255f)+.17f*Mathf.Sin(w*988)+.075f*Mathf.Sin(w*1324))*Mathf.Exp(-12*t) :
                    (.46f*low+.12f*noise+.28f*Mathf.Sin(w*(244-610*t)))*Mathf.Exp(-37*t));
            }
            clip.SetData(data, 0);
            return clip;
        }

        private void Play(AudioClip clip, float pitch, float volume)
        {
            if (!source || source.mute) return;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
        }
        public void Hover()
        {
            if (Time.unscaledTime - hoverTime < .045f) return;
            hoverTime = Time.unscaledTime;
            Play(paper, 1.5f + (alternation++ % 3)*.07f, .24f);
        }
        public void Grab() => Play(paper, 1.18f, .68f);
        public void Land()
        {
            if (Time.unscaledTime - landingTime < .055f) return;
            landingTime = Time.unscaledTime;
            Play(paper, 1.25f + (alternation++ % 4)*.06f, .23f);
        }
        public void Release() => Play(paper, .89f, .62f);
        public void Invalid() => Play(paper, .55f, .86f);
        public void Score(int multiplier) => Play(bell, .76f + .13f * multiplier, .5f);
        public void Victory() => Play(bell, 1.5f, .75f);
        public void ToggleMute() => source.mute = !source.mute;

        private void OnDestroy()
        {
            if (paper) Destroy(paper);
            if (bell) Destroy(bell);
        }
    }
}

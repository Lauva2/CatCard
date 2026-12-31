using UnityEngine;

namespace CatCard
{
    // The rigid parts are registered to the same print as the resting face.
    // Time is local to one card, so counting other cards cannot restart a blink.
    internal struct CourtMotion
    {
        private readonly int rank;
        private float dwell, age, look;
        private bool reacting, scoring;
        private Vector2 gaze;

        internal CourtMotion(int rank) : this() => this.rank = rank;
        internal bool Printed => rank != 0;
        internal bool Active => dwell > 0 || reacting || look > 0;

        internal void Reset()
        {
            age = dwell = look = 0;
            reacting = scoring = false;
            gaze = default;
        }

        internal void Score()
        {
            if (!Printed) return;
            scoring = reacting = true;
            age = 0;
        }

        private static float Pulse(float t, float start, float peak, float end) =>
            Mathf.SmoothStep(0, 1, (t - start) / (peak - start)) *
            Mathf.SmoothStep(1, 0, (t - peak) / (end - peak));

        internal Vector4 Step(float dt, bool over, Vector2 pointer)
        {
            dwell = over ? dwell + dt : 0;
            if (!reacting && dwell >= .20f && (dwell - dt < .20f || dwell > 4.2f))
            {
                reacting = true;
                dwell = .20f;
                age = 0;
            }
            if (reacting)
            {
                age += dt * (scoring ? 1.65f : 1);
                if (age >= .94f) reacting = scoring = false;
            }
            if (rank == 13)
            {
                bool track = dwell >= .20f;
                float raise = track ? 1 : scoring ? Pulse(age, 0, .32f, .90f) : 0;
                look = Mathf.MoveTowards(look, raise, dt * 5);
                if (look == 0) return default;
                float lift = Mathf.SmoothStep(0, 1, look);
                gaze = Vector2.Lerp(gaze, track ? Vector2.ClampMagnitude(pointer * 1.55f, 1) : Vector2.up * .75f,
                    1 - Mathf.Exp(-dt * 16));
                return new Vector4(rank, lift, gaze.x * lift, gaze.y * lift);
            }
            if (!reacting) return default;
            if (rank == 11)
            {
                float left = Pulse(age, 0, .084f, .20f) - .52f * Pulse(age, .18f, .24f, .36f);
                float right = Pulse(age, .14f, .23f, .38f);
                return new Vector4(rank, Pulse(age, .09f, .37f, .87f), left, right);
            }
            // Deliberately hold the closed drawing for a few frames at 30 Hz.
            float blink = Pulse(age, .07f, .21f, .52f);
            return new Vector4(rank, Pulse(age, 0, .40f, .94f), blink, 0);
        }
    }
}

using UnityEngine;

namespace CatCard
{
    internal enum ScoreCue { Card, Run, Set, Formation, Dual, Regroup, Award }
    internal enum ScoreTier { Paper, Warm, Gold, Chord }

    // One clock for the visible sheet, the floating value and the landing sound.
    // Insert the last card's pause at the apex without slowing its edges down.
    internal readonly struct ScoreBeat
    {
        internal const float AwardTail = .11f;
        internal const float Touchdown = .82f;
        internal readonly ScoreCue Cue;
        internal readonly ScoreTier Tier;
        private readonly double start;
        private readonly float duration, hold;
        internal double End => start + duration + hold;
        internal bool Active => duration > 0;

        internal ScoreBeat(ScoreCue cue, double start, float duration, float hold = 0, ScoreTier tier = ScoreTier.Paper)
        {
            Cue = cue;
            Tier = tier;
            this.start = start;
            this.duration = duration;
            this.hold = hold;
        }

        internal float Progress(double now)
        {
            float elapsed = (float)(now - start);
            return (elapsed - Mathf.Clamp(elapsed - .36f * duration, 0, hold)) / duration;
        }
    }

    // One short gesture per card. The sampler only changes the rendered copy
    // of the pose, leaving the layout, picking and deal springs untouched.
    internal struct ScoreMotion
    {
        private readonly ScoreBeat beat;
        private readonly float order;
        private readonly bool compact;
        internal readonly Vector4 Ink;
        internal bool Active => beat.Active;
        internal bool Gilded => beat.Tier >= ScoreTier.Gold;
        internal float Gleam(double now, bool late) =>
            Gilded ? Pulse((beat.Progress(now) - (late ? .32f : .04f)) / .63f) : 0;

        internal ScoreMotion(ScoreBeat beat, float order = 0, bool compact = false, bool illuminate = true)
        {
            this.beat = beat;
            this.order = order;
            this.compact = compact;
            switch (beat.Cue)
            {
                case ScoreCue.Card: Ink = new Vector4(1, .49f, .028f, 1); break;
                case ScoreCue.Run: Ink = new Vector4(.08f, .63f, 1, .68f); break;
                case ScoreCue.Set: Ink = new Vector4(.08f, .63f, 1, 1); break;
                case ScoreCue.Regroup: Ink = new Vector4(1, .16f, .06f, 1); break;
                case ScoreCue.Award:
                    Ink = illuminate ? new Vector4(1, .55f, .042f, 0) : default;
                    break;
                default: Ink = new Vector4(1, .25f, .085f, .25f); break;
            }
        }

        private static float Ease(float t, float a, float b) => Mathf.SmoothStep(0, 1, (t - a) / (b - a));

        private static float Pulse(float u)
        {
            u = Mathf.Clamp01(u);
            return 16 * u * u * (1 - u) * (1 - u);
        }

        internal Vector4 Sample(double now, ref CardPose pose, ref Vector4 glint)
        {
            float t = beat.Progress(now);
            var cue = beat.Cue;
            bool single = cue == ScoreCue.Card || cue == ScoreCue.Regroup;
            // The edge and label belong to exactly one beat. Let just the
            // elastic return of the paper finish under the next note.
            if (t >= (single ? 1.19f : 1))
            {
                this = default;
                return default;
            }

            var ink = Ink;
            float fadeAt = .65f;
            if (cue == ScoreCue.Award) return Award(t, ref pose, ref glint);
            if (single) Lift(t, ref pose, ref glint);
            else if (cue == ScoreCue.Run)
            {
                // A travelling crest follows the actual order of the run.
                float u = (t - .48f * order) / .52f;
                float wave = Pulse(u);
                pose.Location.y += Mathf.Min(11, pose.Width * .097f) * wave;
                pose.Location.z += .042f * wave;
                pose.Angles.x -= 3.6f * wave;
                pose.Angles.z += (1 - 2 * u) * 3.4f * wave;
                pose.Bend.y += .072f * wave;
                glint.z = 1.55f * u - .12f;
                glint.w = .8f * wave;
                ink.w = Mathf.Lerp(Ink.w, 1, wave);
            }
            else if (cue == ScoreCue.Set)
            {
                // Cards of the same rank open as a short, symmetrical fan.
                float fan = Pulse(t);
                float side = order * 2 - 1;
                float spread = side * fan;
                pose.Location.x += Mathf.Min(8, pose.Width * .076f) * spread;
                pose.Location.y += Mathf.Min(12, pose.Width * .11f) * (1 - .54f * side * side) * fan;
                pose.Location.z += .09f * fan;
                pose.Angles.z -= 5.6f * spread;
                pose.Angles.y += 3 * spread;
                pose.Angles.x -= 3 * fan;
                pose.Bend.x += .065f * fan;
                glint.z = 1.8f * t - .2f;
                glint.w = .65f * fan;
            }
            else
            {
                // Multipliers illuminate the contributors without replaying
                // their individual point gestures.
                float delay = cue == ScoreCue.Dual ? Mathf.Abs(2 * order - 1) : order;
                float u = (t - .34f * delay) / .66f;
                float sheen = Pulse(u);
                glint.z = 1.83f * u - .27f;
                glint.w = 1.2f * sheen;
                ink.w = Mathf.Lerp(Ink.w, 1, sheen);
                fadeAt = .74f;
                pose.Bend.y += .048f * sheen;
                pose.Location.y += 2.6f * sheen;
            }
            ink.w *= 1 - Ease(t, fadeAt, 1);
            return t >= 1 ? default : ink;
        }

        private Vector4 Award(float t, ref CardPose pose, ref Vector4 glint)
        {
            // Send one ripple out from the centre of each contributing meld.
            // Existing cards join the movement, but never flash or earn points.
            float side = 2 * order - 1;
            float u = (t - .24f * Mathf.Abs(side)) / .76f;
            float energy = Pulse(u);
            if (beat.Tier == ScoreTier.Chord)
            {
                float rise = Mathf.Min(15, pose.Width * (compact ? .088f : .155f));
                float settle = Pulse((t - .79f) / .21f);
                pose.Location.y += rise * energy - 2.1f * settle;
                pose.Location.z += .146f * energy;
                pose.Angles.z -= side * 2.3f * energy;
                pose.Angles.x -= 4.5f * energy;
                pose.Bend.x += .09f * energy;
                pose.Bend.y += .068f * settle;
            }
            if (Ink == Vector4.zero) return default;
            var ink = Ink;
            ink.w = (Gilded ? 1 : .46f) * Pulse(t);
            glint.z = 1.68f * u - .19f;
            glint.w = (Gilded ? 1.32f : .85f) * energy;
            return ink;
        }

        private void Lift(float t, ref CardPose pose, ref Vector4 glint)
        {
            bool regroup = beat.Cue == ScoreCue.Regroup;
            float overlap = pose.CoveredEdge;
            float side = overlap > 0 ? 1 : Mathf.Sign(pose.Location.x);
            if (regroup) side = -side;

            // The leading corner turns first. The centre follows up, then
            // accelerates back to the table as the trailing edge catches up.
            float edge = Ease(t, 0, .25f) - Ease(t, .30f, .65f);
            float fall = Mathf.Clamp01((t - .37f) / .46f);
            float up = Ease(t, .025f, .35f) * (1 - fall * fall * (1.5f - .5f * fall));
            float trail = Pulse((t - .39f) / .47f);
            float rock = side * (edge - .32f * trail);
            float touch = Pulse((t - ScoreBeat.Touchdown) / .20f);
            float rebound = Pulse((t - .98f) / .21f);

            // Extract the tucked edge first. Do not slide it back across
            // the neighbour's printed rank until the sheet has landed.
            float clear = Ease(t, 0, .17f) - Ease(t, .71f, 1.035f);
            pose.Location.x += overlap > 0
                ? -overlap * clear * (regroup ? 1.8f : 1.2f) - 2 * rock
                : pose.Width * .031f * rock;
            // On multi-row layouts keep the upper edge below the next row
            // or its point tag. Preserve the full tilt and shadow for depth.
            float lift = Mathf.Min(21, pose.Width * (compact ? .12f : .204f));
            pose.Location.y += lift * up - 2.6f * touch + .85f * rebound;
            pose.Location.z += Mathf.Min(.46f, pose.Width * .0045f) * up + .055f * edge;
            pose.Angles.x += -7.5f * up - 2.8f * edge + 2.5f * trail;
            pose.Angles.y += 7.6f * rock;
            pose.Angles.z += (regroup ? 6.3f : 4.15f) * rock + side * (.46f * touch - .24f * rebound);
            pose.Width *= 1 + (compact ? .034f : .074f) * up + .013f * edge - .011f * touch;
            // The centre lands first. The far corner flexes a little longer.
            pose.Bend += new Vector3(.064f * up + .048f * touch, .09f * (trail - edge) + .093f * touch,
                .064f * rock - .042f * side * touch);
            glint.z = 1.9f * t - .17f;
            glint.w = 1.1f * up;
        }
    }
}

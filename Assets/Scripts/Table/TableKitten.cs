using UnityEngine;

namespace CatCard
{
    // One illustrated actor on the 3D table. All poses use the same clock
    // as the table so a pause, retry or editor preview needs no Animator.
    [DisallowMultipleComponent]
    public sealed class TableKitten : MonoBehaviour
    {
        public Transform art, body, head, bell;
        public Transform[] ears;
        public SpriteRenderer[] eyes, paws;
        public SpriteRenderer mouth, heart, glint;
        public Sprite happy, asleep, meow, doze, curl, beans;

        private Sprite openEye, smile, mitten;
        private Vector3 bodyRest, headRest, pawRest;
        private readonly Vector3[] eyeRest = new Vector3[2];
        private Quaternion restTilt;
        private Vector2 target, look, lastPointer;
        private float lastLook, touched = -10, space, retreat, sleep;
        private float wakeAt;
        internal int SleepingPets { get; private set; }
        internal void EndStrokes() => SleepingPets = 0;

        internal void Bind()
        {
            bodyRest = body.localPosition;
            headRest = head.localPosition;
            restTilt = head.localRotation;
            pawRest = paws[1].transform.localPosition;
            for (int i = 0; i < 2; i++) eyeRest[i] = eyes[i].transform.localPosition;
            openEye = eyes[0].sprite;
            smile = mouth.sprite;
            mitten = paws[1].sprite;
        }

        internal void Watch(Vector2 pointer, float clearance, float age)
        {
            space = clearance;
            if ((pointer - lastPointer).sqrMagnitude < 16) return;
            lastPointer = pointer;
            target = Vector2.ClampMagnitude(new Vector2((pointer.x + 320) / 750, (pointer.y + 110) / 450), 1);
            // Give the pointer time to reach the sleeping kitten. A stroke
            // keeps it dozing, but moving around the table wakes it shortly.
            if (sleep > .64f && wakeAt <= 0) wakeAt = age + 1.6f;
            lastLook = age;
        }

        internal bool Hit(Ray ray)
        {
            var plane = new Plane(art.forward, art.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            var p = ray.GetPoint(distance);
            // Only the silhouette responds. Transparent corners, the heart
            // and the space between the ears pass through to the table.
            return Inside(head, p, .78f, .57f) || Inside(body, p, .96f, .47f)
                || Inside(ears[0], p, .23f, .34f) || Inside(ears[1], p, .23f, .34f)
                || Inside(paws[0].transform, p, .25f, .20f)
                || Inside(paws[1].transform, p, .28f, paws[1].sprite == beans ? .32f : .2f);
        }

        private static bool Inside(Transform part, Vector3 point, float width, float height)
        {
            Vector3 q = part.InverseTransformPoint(point);
            return q.x * q.x / (width * width) + q.y * q.y / (height * height) < 1;
        }

        internal bool TryPet(float age)
        {
            // Allow the paw to turn back over before starting another wave.
            if (age - touched < .82f) return false;
            if (eyes[0].sprite == asleep)
            {
                SleepingPets++;
                // The tenth stroke brings a little yawn before the eyes open.
                wakeAt = age + (SleepingPets == 10 ? .44f : 3.5f);
            }
            else SleepingPets = 0;
            lastLook = touched = age;
            target = Vector2.zero;
            return true;
        }

        private static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        private static float Hold(float t, float rise, float end, float fall) =>
            Ease(t / rise) * Ease(1 - (t - end) / fall);

        internal void Pose(Tabletop table, float time, float dt, float reaction, float movement)
        {
            float idle = time - lastLook;
            float pet = time - touched;
            float awake = Ease(reaction / .48f);
            float alert = table.Attention * Mathf.Clamp01(movement);
            float resting = time < wakeAt ? 1 : Ease((idle - 13) / 1.15f);
            sleep = Mathf.Lerp(sleep, resting * awake * (1 - alert), 1 - Mathf.Exp(-dt * 12));
            float nap = sleep * Mathf.Clamp01(movement);
            if (nap <= .64f)
            {
                SleepingPets = 0;
                wakeAt = 0;
            }
            float nod = Hold(reaction, .14f, .18f, .39f) * movement;
            float petting = Hold(pet, .19f, .52f, .34f) * Mathf.Clamp01(movement);
            float breath = Mathf.Lerp(Mathf.Sin(time * 2.45f), Mathf.Sin(time * 1.97f), nap) * movement;

            Vector2 focus = idle < 3 ? target : new Vector2(.32f, .18f * Mathf.Sin(.97f * time));
            focus = Vector2.Lerp(focus, new Vector2(.74f, .63f), alert * Ease((idle - .38f) / .6f));
            look = Vector2.Lerp(look, focus, 1 - Mathf.Exp(-dt * 11));
            Vector2 gaze = look * ((1 - nap) * (1 - petting) * movement);

            // Slide out of the way as soon as the left hand expands. The
            // return is slower so the cat does not follow every hover.
            retreat = Mathf.Lerp(retreat, space, 1 - Mathf.Exp(-dt * (space > retreat ? 36 : 8)));
            float peek = table.animate ? 1 - Ease((time - .07f) / .75f) : 0;
            float step = Mathf.Max(peek * 2.04f * movement, retreat * 1.44f);
            art.localPosition = new Vector3(-step, -.16f * step);
            body.localPosition = bodyRest + new Vector3(0, .014f * breath);
            head.localPosition = headRest + new Vector3(.04f * gaze.x + .024f * nod - .04f * petting,
                .024f * gaze.y + .022f * breath - .127f * nap + .086f * nod - .05f * petting + .088f * alert);
            head.localRotation = restTilt * Quaternion.Euler(0, 0, 4.5f * gaze.y + 4 * nap - 8 * petting + 6 * nod);
            bell.localRotation = Quaternion.Euler(0, 0, 14 * Mathf.Sin(pet * 19) * petting + 14 * nod);

            float blink = Hold((time + 1.77f) % 4.91f, .082f, .114f, .11f) * Mathf.Clamp01(movement);
            for (int i = 0; i < 2; i++)
            {
                float tick = (time + i * 2.56f) % 6.37f;
                float flick = Mathf.Sin(26 * tick) * Mathf.Exp(-10 * tick);
                float angle = 9 * nap - 6 * nod + 7 * petting + 13 * flick * movement - 7 * alert;
                ears[i].localRotation = Quaternion.Euler(0, 0, i == 0 ? angle : -angle);

                // A single wink on a successful play. Tapping and sleeping
                // use different curves, both drawn into the sprite atlas.
                float close = Mathf.Max(blink, i == 1 ? nod : 0);
                bool smiling = petting > .28f || close > .76f;
                var eye = eyes[i];
                eye.sprite = nap > .64f ? asleep : smiling ? happy : openEye;
                float squash = eye.sprite == openEye ? 1 - .82f * Mathf.Max(nap, close) : 1;
                eye.transform.localScale = new Vector3(1, squash, 1);
                eye.transform.localPosition = eyeRest[i] + (Vector3)(gaze * .038f);
            }

            mouth.sprite = nap > .64f ? doze : pet > .075f && pet < .39f && petting > .1f ? meow : smile;
            if (SleepingPets == 10 && pet > .07f) mouth.sprite = meow;
            // The paw turns edge-on as it lifts, then opens to reveal the pads.
            float win = table.WinTime;
            float raise = Hold(win, .13f, .16f, .085f);
            float pat = Hold(win - .17f, .075f, .09f, .17f) * Mathf.Clamp01(movement);
            float lift = Mathf.Max(Hold(pet, .21f, .43f, .31f), raise) * Mathf.Clamp01(movement);
            var paw = paws[1];
            paw.sprite = lift > .62f ? beans : lift > .15f ? curl : mitten;
            paw.transform.localPosition = pawRest + new Vector3(.35f * lift + .19f * pat,
                .23f * lift + .026f * nod - .075f * pat);
            paw.transform.localScale = new Vector3(1 + .11f * pat, 1 - .14f * pat, 1);
            paw.transform.localRotation = Quaternion.Euler(0, 0, -8 - (4 + 7 * Mathf.Sin(pet * 18)) * lift);
            ShowMark(heart, pet - .105f, .74f, movement);
            if (win < .49f) ShowMark(glint, win - .17f, .32f, movement);
            else ShowMark(glint, reaction, .48f, movement);
            table.ContactShadow(body.position, head.position, .96f, .47f);
            table.ContactShadow(paws[0].transform.position, paw.transform.position, .47f, .59f - .22f * lift);
        }

        private static void ShowMark(SpriteRenderer mark, float time, float duration, float amount)
        {
            float t = Mathf.Clamp01(time / duration);
            float alpha = Hold(t, .14f, .54f, .46f) * Mathf.Clamp01(amount);
            mark.enabled = alpha > .01f;
            if (!mark.enabled) return;
            mark.color = new Color(1, 1, 1, alpha);
            mark.transform.localScale = Vector3.one * (.58f + .36f * alpha);
            mark.transform.localPosition = new Vector3(.98f + .09f * t, .40f + .51f * t);
            mark.transform.localRotation = Quaternion.Euler(0, 0, -17 + t * 18);
        }
    }
}

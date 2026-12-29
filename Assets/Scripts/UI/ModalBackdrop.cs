using UnityEngine;
using UnityEngine.UI;

namespace CatCard.UI
{
    // The HUD lives on an overlay canvas. Sampling just the camera keeps its text
    // out of the background, even when a second dialog opens on top of Pause.
    public sealed class ModalBackdrop : RawImage
    {
        private RenderTexture snapshot;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying) return;
            var camera = Camera.main;
            if (!camera) return;

            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            int width = Mathf.Clamp(Mathf.RoundToInt(24 * camera.aspect), 1, 128);
            snapshot = new RenderTexture(width, 24, 0)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var frame = RenderTexture.GetTemporary(width * 8, 192, 24);
            var half = RenderTexture.GetTemporary(width * 4, 96);
            var quarter = RenderTexture.GetTemporary(width * 2, 48);
            try
            {
                frame.filterMode = half.filterMode = quarter.filterMode = FilterMode.Bilinear;
                camera.targetTexture = frame;
                camera.Render();
                Graphics.Blit(frame, half);
                Graphics.Blit(half, quarter);
                Graphics.Blit(quarter, snapshot);
                texture = snapshot;
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(frame);
                RenderTexture.ReleaseTemporary(half);
                RenderTexture.ReleaseTemporary(quarter);
            }
        }

        protected override void OnDisable()
        {
            if (snapshot)
            {
                texture = null;
                snapshot.Release();
                Destroy(snapshot);
                snapshot = null;
            }
            base.OnDisable();
        }
    }
}

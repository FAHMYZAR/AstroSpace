using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

namespace AstroSpace
{
    // Source pixels only. The virtual scene never contributes to metering.
    public sealed class FeedExposure
    {
        const string AutoKey = "AstroSpace.AutoDim", ManualKey = "AstroSpace.Dim";
        public bool Automatic { get; private set; } = PlayerPrefs.GetInt(AutoKey, 1) != 0;
        public float Manual { get; private set; } = PlayerPrefs.GetFloat(ManualKey, .23f);
        public float Dim { get; private set; } = .23f;
        float target = .23f, next;
        RenderTexture sample;
        Texture2D fallback;
        AsyncGPUReadbackRequest request;
        bool waiting, failed;

        public void Configure(bool automatic, float manual)
        {
            Automatic = automatic;
            Manual = Mathf.Clamp(manual, 0, .65f);
            PlayerPrefs.SetInt(AutoKey, Automatic ? 1 : 0);
            PlayerPrefs.SetFloat(ManualKey, Manual);
        }

        public static float Response(float luma) =>
            Mathf.Lerp(.08f, .23f, Mathf.InverseLerp(.10f, .45f, luma)) +
            .18f * Mathf.InverseLerp(.48f, .89f, luma);

        void Measure(Unity.Collections.NativeArray<Color32> pixels)
        {
            float sum = 0;
            foreach (var c in pixels) sum += .213f*c.r + .715f*c.g + .072f*c.b;
            target = Response(sum / (255 * pixels.Length));
        }

        public void Tick(Texture source, ARCameraManager ar = null)
        {
            Dim = Mathf.Lerp(Dim, Automatic ? target : Manual,
                1 - Mathf.Exp(-(Automatic ? 2.4f : 10) * Mathf.Min(Time.unscaledDeltaTime, .08f)));
            if (waiting && request.done)
            {
                waiting = false;
                if (request.hasError) failed = true;
                else Measure(request.GetData<Color32>());
            }
            if (!Automatic || waiting || Time.unscaledTime < next) return;
            next = Time.unscaledTime + .32f;
            if (ar)
            {
                if (!ar.TryAcquireLatestCpuImage(out var image)) return;
                using (image)
                {
                    var y = image.GetPlane(0);
                    int sum = 0;
                    for (int row = 1; row < 16; row += 2)
                    for (int col = 1; col < 24; col += 2)
                        sum += y.data[(row * image.height / 16) * y.rowStride + (col * image.width / 24) * y.pixelStride];
                    target = Response(sum / (96f * 255));
                }
                return;
            }
            if (!source) return;
            if (!sample) sample = new RenderTexture(12, 8, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, sample);
                if (!failed && SystemInfo.supportsAsyncGPUReadback)
                {
                    request = AsyncGPUReadback.Request(sample, 0, TextureFormat.RGBA32);
                    waiting = true;
                }
                else
                {
                    next += .40f;
                    if (!fallback) fallback = new Texture2D(12, 8, TextureFormat.RGBA32, false);
                    RenderTexture.active = sample;
                    fallback.ReadPixels(new Rect(0, 0, 12, 8), 0, 0, false);
                    Measure(fallback.GetRawTextureData<Color32>());
                }
            }
            finally { RenderTexture.active = previous; }
        }

        public void Release()
        {
            if (waiting && !request.done) request.WaitForCompletion();
            waiting = false;
            if (sample) { sample.Release(); Object.Destroy(sample); sample = null; }
            if (fallback) { Object.Destroy(fallback); fallback = null; }
        }
    }
}

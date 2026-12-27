using UnityEngine;

namespace AstroSpace
{
    [DisallowMultipleComponent]
    public sealed class AstroController : MonoBehaviour
    {
        public CosmosWorld World;
        public Camera ViewCamera;
        public AstroUI UI;
        public OrientationCamera Orientation;
        public bool Home { get; private set; } = true;
        public bool IsAR => Surface || Orientation && Orientation.Active;
        public bool Surface => surface != null && surface.Camera;
        public bool Placing => Surface ? !surface.Placed : placing;
        public bool CanPlace => Surface ? surface.Ready : placing && (!GyroActive || Orientation.Stable);
        public bool ShowsOrbits { get; private set; } = true;
        public float Direction { get; private set; }
        public Rect InspectionArea { get; set; }
        public FeedExposure Exposure => Orientation.Exposure;
        public bool ShowsLabels { get; private set; } = true;
        public bool Playing { get; private set; } = true;
        public bool LookingAtPortal { get; private set; }
        public float Zoom { get; private set; } = 30f;
        public float Pitch { get; private set; } = 84f;
        public CelestialBody Selected { get; private set; }
        public string Status { get; private set; } = "Visualisasi 3D";
        public Texture Preview;
        public float TargetPitch => targetPitch;
        private const float PortalDistance = 58f;
        private float yaw, targetYaw, targetPitch = 84f;
        private Camera standard;
        private Inspection inspection;
        private SurfaceSession surface;
        private Coroutine startup;
        private Pose skyAnchor = new Pose(Vector3.up * PortalDistance, Quaternion.identity);
        private float overviewZoom;
        private bool placing;
        private float renderedZoom = 30f;
        private Vector2 pendingDrag;
        private bool arMode;
        private int quality = 1;
        private AudioSource audioSource;
        private AudioSource ambient;
        private AudioClip ambientClip;
        private readonly System.Collections.Generic.Dictionary<(float, float), AudioClip> tones = new();
        private bool soundEnabled;
        private float sustainedLoad;

        private void Awake()
        {
            if (!ViewCamera) ViewCamera = Camera.main;
            standard = ViewCamera;
            if (!World) World = GetComponent<CosmosWorld>();
            if (!World) World = gameObject.AddComponent<CosmosWorld>();
            if (!Orientation) Orientation = gameObject.AddComponent<OrientationCamera>();
            Orientation.RestartFailed = CameraFailed;
            World.Initialize();
            if (World.Portal) World.Portal.position = Vector3.up * 58f;
            ApplyQuality();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            Preview = World.GetPreviewTexture();
            World.SetPreviewVisible(UI != null);
            if (UI) UI.Initialize(this);
        }

        public string LandingMessage { get; private set; }
        public bool SoundEnabled => soundEnabled;
        public bool GyroActive => Orientation.Tracking;

        public void Enter3D()
        {
            Home = false; StopAR(); World.SetPreviewVisible(false);
            if (skyAnchor.position == Vector3.up * PortalDistance) SetPitch(84f);
            else PointUp();
            Beep(760, .1f);
            UI?.ShowToast("Mode Visualisasi 3D. Seret untuk melihat sekeliling, cubit untuk zoom.");
        }
        public void GoHome() { StopAR(); Home = true; World.SetPreviewVisible(true); }
        private void CameraFailed()
        {
            Enter3D();
            LandingMessage = "Kamera tidak tersedia. Visualisasi 3D aktif.";
            UI?.ShowToast(LandingMessage);
        }
        public void EnterAR()
        {
            StopAR();
            arMode = true;
            Orientation.Begin(ViewCamera, success =>
            {
                if (!success) { CameraFailed(); return; }
                LandingMessage = "";
                Home = false;
                World.SetPreviewVisible(false);
                Beep(880, .12f);
                UI?.ShowToast(GyroActive ? "AR Langit · Ikuti arah portal atau pilih Tempel." : "Tanpa giroskop · Seret untuk mengarahkan portal.");
            });
        }

        public void EnterSurface()
        {
            StopAR();
            Home = false;
            World.SetPreviewVisible(false);
            surface = new SurfaceSession();
            startup = StartCoroutine(StartSurface());
        }

        System.Collections.IEnumerator StartSurface()
        {
            yield return surface.Begin();
            startup = null;
            if (surface.Denied) { CameraFailed(); yield break; }
            if (!Surface)
            {
                UI?.ShowToast("ARCore tidak tersedia. Mencoba AR Langit…");
                // Let ARCore release the camera before WebCamTexture opens it.
                yield return null;
                yield return null;
                EnterAR();
                yield break;
            }
            standard.enabled = false;
            ViewCamera = surface.Camera;
            World.SurfaceMode = true;
            SetZoom(26);
            renderedZoom = Zoom;
        }
        System.Collections.IEnumerator FallbackToSky()
        {
            startup = null; // StopAR must not stop this coroutine
            StopAR();
            yield return null;
            yield return null;
            startup = null;
            EnterAR();
        }
        public void ToggleAR()
        {
            if (IsAR || startup != null || arMode) { Enter3D(); return; }
            EnterAR();
        }
        private void StopAR()
        {
            ExitInspection();
            inspection?.Dispose();
            inspection = null;
            if (startup != null) StopCoroutine(startup);
            startup = null;
            surface?.End();
            surface = null;
            ViewCamera = standard;
            standard.enabled = true;
            World.SurfaceMode = false;
            World.Visible = true;
            arMode = placing = false;
            World.Portal.SetPositionAndRotation(skyAnchor.position, skyAnchor.rotation);
            Orientation?.End();
            World.SetPreviewVisible(UI != null && Home);
        }
        public void PinPortal()
        {
            ExitInspection();
            if (Surface) { surface.Reset(); return; }
            placing = true;
            PreviewAim();
        }
        private void PreviewAim()
        {
            var forward = ViewCamera.transform.forward;
            World.Portal.SetPositionAndRotation(forward * PortalDistance, Quaternion.FromToRotation(Vector3.down, -forward));
        }
        public void ConfirmPlacement()
        {
            if (!CanPlace) return;
            if (Surface)
            {
                if (!surface.Confirm()) { UI?.ShowToast("Anchor gagal. Pindai ulang permukaan."); return; }
            }
            else
            {
                skyAnchor = new Pose(World.Portal.position, World.Portal.rotation);
                placing = false;
            }
            Beep(820, .1f);
            UI?.ShowToast("Portal ditempatkan.");
        }
        public void CancelPlacement()
        {
            if (Surface) { Enter3D(); return; }
            placing = false;
            World.Portal.SetPositionAndRotation(skyAnchor.position, skyAnchor.rotation);
        }
        public void Zenith()
        {
            ExitInspection();
            if (Surface) { surface.Reset(); SetZoom(26); return; }
            skyAnchor = new Pose(Vector3.up * PortalDistance, Quaternion.identity);
            CancelPlacement();
            if (!GyroActive) SetPitch(75f);
            Beep(680, .08f); UI?.ShowToast("Anchor kembali ke zenit.");
        }
        public void PointUp()
        {
            if (Surface || GyroActive) return;
            var d = World.Portal.position.normalized;
            targetPitch = Mathf.Asin(d.y) * Mathf.Rad2Deg;
            targetYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            Beep(740, .1f);
        }
        public void SetScale(int scale)
        {
            Beep(520, .08f);
            ExitInspection();
            SetZoom(scale == 0 ? 26f : scale == 1 ? 54f : 84f);
            if (!IsAR) PointUp();
        }
        public void Select(CelestialBody body, bool close = false)
        {
            if (body == null || !body.Target || Placing || startup != null) return;
            if (Selected == null) overviewZoom = Zoom;
            else inspection.Hide();
            inspection ??= new Inspection(ViewCamera);
            inspection.Show(World, body);
            Selected = body;
            Zoom = close ? 32 : 50;
            pendingDrag = Vector2.zero;
            World.Playing = false;
            if (!PlayerPrefs.HasKey("AstroSpace.Inspected"))
            {
                UI?.ShowToast("Seret untuk memutar · Cubit untuk zoom · Ketuk dua kali untuk reset");
                PlayerPrefs.SetInt("AstroSpace.Inspected", 1);
            }
            Beep(close ? 940f : 720f, .09f);
        }
        public void Fit()
        {
            if (Selected == null) return;
            Zoom = 50;
            inspection.Reset();
        }
        public void Touch(bool down) => inspection?.Touch(down);
        private void ExitInspection()
        {
            if (Selected == null) return;
            Selected = null;
            inspection.Hide();
            Zoom = overviewZoom;
            World.Playing = Playing;
        }
        public void ResetView()
        {
            if (Selected != null) ExitInspection();
            else SetScale(Zoom > 68 ? 2 : Zoom > 38 ? 1 : 0);
            Beep(520, .08f);
        }
        public void SetZoom(float value) { Zoom = Mathf.Clamp(value, 0f, 100f); }
        public void SetPitch(float value) { targetPitch = Mathf.Clamp(value, -90f, 90f); }
        public void TogglePlaying() { Playing = !Playing; if (World) World.Playing = Playing; }
        public void ToggleLabels() { ShowsLabels = !ShowsLabels; }
        public void ToggleOrbits() { ShowsOrbits = !ShowsOrbits; }
        public void ToggleSound()
        {
            soundEnabled = !soundEnabled;
            EnsureAmbient();
            if (ambient != null && ambientClip != null)
            {
                if (soundEnabled) { ambient.clip = ambientClip; if (!ambient.isPlaying) ambient.Play(); ambient.volume = .05f; }
                else ambient.volume = 0f;
            }
            if (soundEnabled) PlayHudBeep(640, .12f);
        }
        private void EnsureAmbient()
        {
            if (ambient != null && ambientClip != null) return;
            const int rate = 22050, seconds = 2, count = rate * seconds;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
                samples[i] = .5f * Mathf.Sin(2f * Mathf.PI * 55f * i / rate) + .5f * (Mathf.Repeat(82.4f * i / rate, 1f) * 2f - 1f);
            ambientClip = AudioClip.Create("Astro ambient drone", count, 1, rate, false); ambientClip.SetData(samples, 0);
            ambient = gameObject.AddComponent<AudioSource>(); ambient.loop = true; ambient.clip = ambientClip; ambient.volume = 0f;
            ambient.Play();
        }
        private void Beep(float freq, float duration)
        {
            if (!soundEnabled) return;
            EnsureAmbient();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            var key = (freq, duration);
            if (!tones.TryGetValue(key, out var clip))
            {
                const int rate = 22050; int count = Mathf.Max(1, Mathf.RoundToInt(rate * duration));
                var samples = new float[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)rate;
                    samples[i] = Mathf.Sin(2f * Mathf.PI * freq * 1.125f * t) * .06f * Mathf.Exp(-t / duration);
                }
                clip = AudioClip.Create($"Astro beep {freq}", count, 1, rate, false); clip.SetData(samples, 0);
                tones[key] = clip;
            }
            audioSource.PlayOneShot(clip, 1f);
        }
        private void PlayHudBeep(float freq, float duration) => Beep(freq, duration);
        public void SetQuality(int value) { quality = Mathf.Clamp(value, 0, 3); ApplyQuality(); }
        private void ApplyQuality()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = quality == 0 ? 30 : 60;
            QualitySettings.antiAliasing = quality < 2 ? 0 : quality == 2 ? 2 : 4;
        }
        public void Drag(Vector2 delta)
        {
            if (Selected != null) inspection.Drag(delta);
            else if (!GyroActive && !Surface) pendingDrag += delta;
        }
        public void Pick(Vector2 screenPixels)
        {
            if (!ViewCamera || !World || Selected != null || Placing) return;
            var ray = ViewCamera.ScreenPointToRay(new Vector3(screenPixels.x, Screen.height - screenPixels.y, 0));
            var body = World.Pick(ray);
            if (body == null || body.Group == "galaxy")
            {
                float closest = Mathf.Max(20, Screen.dpi * .11f);
                foreach (var b in World.Bodies)
                {
                    if (!b.Target.gameObject.activeInHierarchy) continue;
                    var p = ViewCamera.WorldToScreenPoint(b.Target.position);
                    float distance = Vector2.Distance(screenPixels, new Vector2(p.x, Screen.height - p.y));
                    if (p.z > 0 && distance < closest) { closest = distance; body = b; }
                }
            }
            if (body != null) Select(body);
        }
        private void Update()
        {
            if (!ViewCamera || !World || Home) return;
            if (Application.isMobilePlatform && !Surface && quality > 0)
            {
                // Sustained slow frames only; ignore isolated hitches and OS interruptions.
                float frame = Time.unscaledDeltaTime;
                sustainedLoad = Mathf.Max(0, sustainedLoad + (frame > .024f && frame < .1f ? frame : -.05f));
                if (sustainedLoad > 4) { SetQuality(0); sustainedLoad = 0; }
            }
            if (pendingDrag.sqrMagnitude > 0)
            {
                if (!GyroActive && !Surface)
                {
                    targetYaw += pendingDrag.x * .0055f * Mathf.Rad2Deg;
                    targetPitch = Mathf.Clamp(targetPitch + pendingDrag.y * .0055f * Mathf.Rad2Deg, -90f, 90f);
                }
                pendingDrag = Vector2.zero;
            }
            var dt = Mathf.Min(Time.deltaTime, .075f);
            var steer = 1f - Mathf.Exp(-10f * dt);
            var follow = 1f - Mathf.Exp(-8f * dt);
            if (Selected == null)
            {
                renderedZoom += (Zoom - renderedZoom) * follow;
                Pitch += (targetPitch - Pitch) * steer;
                yaw += Shortest(targetYaw - yaw) * steer;
            }
            if (Surface)
            {
                surface.Tick(Exposure);
                if (surface.Failed)
                {
                    UI?.ShowToast("Kamera ARCore terputus. Mencoba AR Langit…");
                    startup = StartCoroutine(FallbackToSky());
                    return;
                }
                World.Visible = surface.Located || surface.Ready;
                if (World.Visible)
                    World.Portal.SetPositionAndRotation(surface.Pose.position + Vector3.up * .055f, surface.Pose.rotation);
            }
            else
            {
                ViewCamera.transform.position = Vector3.zero;
                World.Visible = !arMode || IsAR;
                if (GyroActive)
                {
                    World.Visible = Orientation.TryGetAttitude(out var attitude);
                    if (World.Visible) ViewCamera.transform.rotation = attitude;
                }
                else if (!arMode || IsAR) ViewCamera.transform.rotation = Quaternion.Euler(-Pitch, yaw, 0);
                if (placing && World.Visible) PreviewAim();
            }
            World.SetView(renderedZoom, Selected, ShowsOrbits, IsAR || arMode);
            UpdateDirection();
            Status = startup != null ? "Memulai ARCore…" :
                Surface ? (!surface.Tracking || surface.Placed && !surface.Located ? "Melacak ulang…" : "AR Permukaan") :
                IsAR ? (GyroActive && !Orientation.Stable ? "Menstabilkan…" : "AR Langit") : "Visualisasi 3D";
        }

        private void LateUpdate()
        {
            if (Selected != null) inspection.Frame(InspectionArea.width > 0 ? InspectionArea : Screen.safeArea, Zoom, Playing);
        }
        private bool InView(Vector3 point)
        {
            var p = ViewCamera.WorldToViewportPoint(point);
            return p.z > ViewCamera.nearClipPlane && p.z < ViewCamera.farClipPlane &&
                p.x > .02f && p.x < .98f && p.y > .08f && p.y < .93f;
        }
        private void UpdateDirection()
        {
            LookingAtPortal = Selected != null || Placing || !World.Visible || InView(World.Portal.position);
            if (LookingAtPortal) return;
            for (int i = 0; i < World.Bodies.Count; i++)
            {
                var t = World.Bodies[i].Target;
                if (t.gameObject.activeInHierarchy && InView(t.position)) { LookingAtPortal = true; return; }
            }
            var d = ViewCamera.transform.InverseTransformPoint(World.Portal.position);
            Direction = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        }
        private void OnApplicationPause(bool paused) => surface?.Pause(paused);
        private static float Shortest(float angle) => Mathf.Repeat(angle + 180f, 360f) - 180f;
        private void OnDestroy()
        {
            inspection?.Dispose();
            surface?.End();
            if (ambient) Destroy(ambient);
            if (ambientClip) Destroy(ambientClip);
            foreach (var tone in tones.Values) if (tone) Destroy(tone);
        }
    }
}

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
        public bool IsAR => Orientation != null && Orientation.Active;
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
        private float inspectYaw, inspectPitch;
        private float renderedZoom = 30f;
        private Vector2 pendingDrag;
        private Quaternion gyroOffset = Quaternion.identity;
        private bool gyroCalibrated, arMode;
        private int quality = 1;
        private AudioSource audioSource;
        private AudioSource ambient;
        private AudioClip ambientClip;
        private readonly System.Collections.Generic.Dictionary<(float, float), AudioClip> tones = new();
        private float pinchStartDistance, pinchStartZoom;
        private bool soundEnabled;

        private void Awake()
        {
            if (!ViewCamera) ViewCamera = Camera.main;
            if (!World) World = GetComponent<CosmosWorld>();
            if (!World) World = gameObject.AddComponent<CosmosWorld>();
            if (!Orientation) Orientation = gameObject.AddComponent<OrientationCamera>();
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
        public bool GyroActive => IsAR && Orientation.Tracking;

        public void Enter3D()
        {
            Home = false; StopAR(); World.SetPreviewVisible(false);
            SetPitch(84f); Beep(760, .1f);
            UI?.ShowToast("Mode Visualisasi 3D. Seret untuk melihat sekeliling, cubit untuk zoom.");
        }
        public void GoHome() { StopAR(); Home = true; Selected = null; World.SetPreviewVisible(true); }
        public void EnterAR()
        {
            if (IsAR) { EnterHomeExplore(); return; }
            arMode = true;
            if (Orientation == null) Orientation = gameObject.AddComponent<OrientationCamera>();
            Orientation.Begin(ViewCamera, success =>
            {
                if (!success)
                {
                    LandingMessage = "Izin kamera ditolak atau perangkat tanpa kamera. Pakai Visualisasi 3D untuk tetap menjelajah.";
                    Status = "Kamera tidak tersedia · gunakan Visualisasi 3D"; UI?.ShowToast(Status); StopAR(); return;
                }
                LandingMessage = "";
                EnterHomeExplore();
                ShowARStartedToast();
            });
        }
        public void ToggleAR()
        {
            if (IsAR) { StopAR(); Status = "Visualisasi 3D"; UI?.ShowToast("Kembali ke Visualisasi 3D"); return; }
            EnterAR();
        }
        private void EnterHomeExplore()
        {
            Home = false;
            gyroCalibrated = false;
            gyroOffset = Quaternion.identity;
            CalibrateGyro();
            SetPitch(84f);
        }
        // Map the current virtual view onto the phone's current physical attitude so the gyro
        // camera starts exactly where the 3D view left off, then stays world-locked as the phone moves.
        // Called every AR frame until the sensor reports a usable quaternion (the first reads after
        // Input.gyro.enabled = true are often 0,0,0,0, which would otherwise corrupt the offset).
        private void CalibrateGyro()
        {
            if (gyroCalibrated || Orientation == null || !Orientation.Tracking) return;
            if (!Orientation.TryGetAttitude(out var attitude)) return;
            gyroOffset = Quaternion.Inverse(attitude) * ViewCamera.transform.rotation;
            gyroCalibrated = true;
        }
        private void ShowARStartedToast() { Beep(880, .12f); UI?.ShowToast("Kamera AR aktif. Dongakkan HP ke atas untuk melihat galaksi."); }
        private void StopAR()
        {
            arMode = false;
            gyroCalibrated = false;
            Orientation?.End();
            World.SetPreviewVisible(UI != null && Home);
        }
        public void PinPortal()
        {
            var forward = ViewCamera.transform.forward;
            World.Portal.position = forward * PortalDistance;
            World.Portal.rotation = Quaternion.FromToRotation(Vector3.down, -forward);
            Selected = null;
            if (!GyroActive)
            {
                yaw = targetYaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                Pitch = targetPitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            Beep(820, .1f); UI?.ShowToast("Portal ditempel di bidang ini.");
        }
        public void Zenith()
        {
            World.Portal.SetPositionAndRotation(Vector3.up * PortalDistance, Quaternion.identity);
            Selected = null; yaw = targetYaw = 0f; ViewCamera.transform.position = Vector3.zero;
            if (!GyroActive) SetPitch(75f);
            Beep(680, .08f); UI?.ShowToast("Jangkar kembali ke langit-langit atas.");
        }
        public void SetScale(int scale)
        {
            Beep(520, .08f);
            SetZoom(scale == 0 ? 26f : scale == 1 ? 54f : 84f);
            Selected = null; ViewCamera.transform.position = Vector3.zero;
            if (!GyroActive) { targetPitch = 84f; targetYaw = 0f; }
        }
        public void Select(CelestialBody body, bool close = false)
        {
            if (body == null || !body.Target) return;
            if (Selected != body && body.Group == "solar")
            {
                var center = body.Target.position;
                var focusOffset = Quaternion.Inverse(World.Portal.rotation) * (World.Portal.position - center);
                inspectYaw = body.Id == "sun" ? .38f * Mathf.Rad2Deg : Mathf.Atan2(focusOffset.x, focusOffset.z) * Mathf.Rad2Deg + 32f;
                inspectPitch = body.Id == "saturn" ? .3f * Mathf.Rad2Deg : body.Id == "earth" ? .43f * Mathf.Rad2Deg : .19f * Mathf.Rad2Deg;
            }
            Selected = body;
            Zoom = body.Group == "solar" ? (close ? 6 : 16) : body.Group == "star" ? (close ? 25 : 42) : (close ? 48 : 68);
            Beep(close ? 940f : 720f, .09f);
        }
        public void ResetView()
        {
            int scale = Selected?.Id != "milkyway" && Selected?.Group == "galaxy" ? 2 : Selected?.Group == "star" || Selected?.Id == "milkyway" ? 1 : Zoom > 68 ? 2 : Zoom > 38 ? 1 : 0;
            if (!GyroActive) { targetPitch = 84f; targetYaw = 0f; }
            Selected = null; ViewCamera.transform.position = Vector3.zero;
            SetZoom(scale == 0 ? 26f : scale == 1 ? 54f : 84f);
            Beep(520, .08f);
        }
        public void SetZoom(float value) { Zoom = Mathf.Clamp(value, 0f, 100f); }
        public void SetPitch(float value) { targetPitch = Mathf.Clamp(value, -20f, 90f); }
        public void TogglePlaying() { Playing = !Playing; if (World) World.Playing = Playing; }
        public void ToggleLabels() { ShowsLabels = !ShowsLabels; }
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
        public void Drag(Vector2 delta) { pendingDrag += delta; }
        public void Pick(Vector2 screenPixels)
        {
            if (!ViewCamera || !World) return;
            var ray = ViewCamera.ScreenPointToRay(new Vector3(screenPixels.x, Screen.height - screenPixels.y, 0));
            var body = World.Pick(ray); if (body != null) Select(body);
        }
        private void Update()
        {
            if (!ViewCamera || !World) return;
            if (pendingDrag.sqrMagnitude > 0)
            {
                if (Selected != null && Selected.Group == "solar" && !GyroActive)
                {
                    inspectYaw -= pendingDrag.x * .009f * Mathf.Rad2Deg;
                    inspectPitch = Mathf.Clamp(inspectPitch + pendingDrag.y * .006f * Mathf.Rad2Deg, -75f, 75f);
                }
                else if (!GyroActive)
                {
                    targetYaw += pendingDrag.x * .0055f * Mathf.Rad2Deg;
                    targetPitch = Mathf.Clamp(targetPitch + pendingDrag.y * .0055f * Mathf.Rad2Deg, -45f, 89.5f);
                }
                pendingDrag = Vector2.zero;
            }
            var dt = Mathf.Min(Time.deltaTime, .075f);
            var steer = 1f - Mathf.Exp(-10f * dt);
            var follow = 1f - Mathf.Exp(-8f * dt);
            Zoom = Mathf.Clamp(Zoom, 0f, 100f);

            renderedZoom += (Zoom - renderedZoom) * follow;
            Pitch += (targetPitch - Pitch) * steer;
            yaw += Shortest(targetYaw - yaw) * steer;
            var gyroMode = arMode && Orientation != null && SystemInfo.supportsGyroscope;
            if (gyroMode)
            {
                // While the AR feed is paused/resuming hold the camera instead of handing control
                // back to the manual 3D orbit, which would rotate the view up to the zenith.
                if (IsAR && Orientation.Tracking)
                {
                    CalibrateGyro();
                    var hasAttitude = Orientation.TryGetAttitude(out var attitude);
                    if (gyroCalibrated && hasAttitude)
                        ViewCamera.transform.rotation = Quaternion.Slerp(ViewCamera.transform.rotation, attitude * gyroOffset, steer);
                }
            }
            else if (!Home)
            {
                if (Selected != null) UpdateFocusCamera(steer, follow);
                else ViewCamera.transform.SetPositionAndRotation(Vector3.Lerp(ViewCamera.transform.position, Vector3.zero, follow), Quaternion.Euler(-Pitch, yaw, 0));
            }
            World.SetView(renderedZoom, Selected, ShowsLabels, IsAR || arMode);
            ViewCamera.ResetProjectionMatrix();
            if (ViewCamera.aspect < .92f && Selected?.Group == "solar" && !GyroActive)
            {
                var projection = ViewCamera.projectionMatrix;
                projection[1, 2] -= .15f;
                ViewCamera.projectionMatrix = projection;
            }
            var toPortal = (World.Portal.position - ViewCamera.transform.position).normalized;
            LookingAtPortal = Selected != null || Vector3.Dot(ViewCamera.transform.forward, toPortal) > .38f;
            Status = IsAR ? (LookingAtPortal ? "Mode AR · Tertempel" : "Portal ada di atas") : "Visualisasi 3D";

            if (!Home && Input.touchCount == 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                float distance = Vector2.Distance(a.position, b.position);
                if (a.phase == TouchPhase.Began || b.phase == TouchPhase.Began || pinchStartDistance <= 0f)
                {
                    pinchStartDistance = distance;
                    pinchStartZoom = Zoom;
                }
                else if (a.phase == TouchPhase.Moved || b.phase == TouchPhase.Moved)
                    SetZoom(pinchStartZoom + (pinchStartDistance - distance) * .22f);
            }
            else
            {
                pinchStartDistance = 0f;
                if (!Home && Input.mouseScrollDelta.y != 0) SetZoom(Zoom - Mathf.Sign(Input.mouseScrollDelta.y) * 5f);
            }
        }
        private void UpdateFocusCamera(float steer, float follow)
        {
            if (Selected == null || !Selected.Target) { Selected = null; return; }
            var center = Selected.Target.position;
            float scale = World.Content ? World.Content.localScale.x : 1f;
            float distance;
            Vector3 offset;
            if (Selected.Group == "solar")
            {
                float radius = Selected.Radius * (Selected.Id == "saturn" ? 2.3f : Selected.Id == "uranus" ? 2.04f : 1f) * scale;
                float fill = .77f - .36f * Mathf.Min(1f, renderedZoom / 40f);
                float half = Mathf.Atan(Mathf.Tan(ViewCamera.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1f, ViewCamera.aspect) * fill);
                distance = radius / Mathf.Max(.1f, Mathf.Sin(half));
                float cp = Mathf.Cos(inspectPitch * Mathf.Deg2Rad);
                var localDirection = new Vector3(cp * Mathf.Sin(inspectYaw * Mathf.Deg2Rad), Mathf.Sin(inspectPitch * Mathf.Deg2Rad), cp * Mathf.Cos(inspectYaw * Mathf.Deg2Rad));
                offset = World.Portal.rotation * localDirection * distance;
            }
            else if (Selected.Group == "galaxy")
            {
                float radius = Selected.Radius * scale;
                float fill = Mathf.Clamp(1.32f - renderedZoom * .009f, .57f, .94f);
                float half = Mathf.Atan(Mathf.Tan(ViewCamera.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1f, ViewCamera.aspect) * fill);
                distance = radius / Mathf.Max(.1f, Mathf.Tan(half));
                offset = World.Portal.rotation * new Vector3(.08f, -.96f, .27f).normalized * distance;
            }
            else
            {
                distance = (Selected.ApproachDistance > 0 ? Selected.ApproachDistance : 16f) * Mathf.Max(.55f, scale);
                offset = -center.normalized * Mathf.Min(center.magnitude, distance);
            }
            var desiredPosition = center + offset;
            ViewCamera.transform.position = Vector3.Lerp(ViewCamera.transform.position, desiredPosition, follow);
            var look = center - ViewCamera.transform.position;
            if (look.sqrMagnitude > .001f)
            {
                var desiredRotation = Quaternion.LookRotation(look.normalized, World.Portal.up);
                ViewCamera.transform.rotation = Quaternion.Slerp(ViewCamera.transform.rotation, desiredRotation, steer);
            }
        }
        private static float Shortest(float angle) => Mathf.Repeat(angle + 180f, 360f) - 180f;
        private void OnDestroy()
        {
            if (ambient) Destroy(ambient);
            if (ambientClip) Destroy(ambientClip);
            foreach (var tone in tones.Values) if (tone) Destroy(tone);
        }
    }
}

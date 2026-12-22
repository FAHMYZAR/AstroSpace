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
        private bool gyroPrimed, arMode;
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
            gyroPrimed = false;
            SetPitch(84f);
        }
        // The AR camera takes the device attitude directly (no entry offset), so the Unity world is
        // the physical room: world up is real up, the default anchor sits on the real ceiling and a
        // pinned anchor stays on the same physical surface across AR sessions, like the reference.
        private void ShowARStartedToast() { Beep(880, .12f); UI?.ShowToast("Kamera AR aktif. Dongakkan HP ke atas untuk melihat galaksi."); }
        private void StopAR()
        {
            arMode = false;
            gyroPrimed = false;
            Orientation?.End();
            World.SetPreviewVisible(UI != null && Home);
        }
        public void PinPortal()
        {
            // Reference anchorPortalToCurrentAim: portal CEILING_Y units from the room origin along the
            // aimed direction, plane perpendicular to it, selection dropped and astronaut sent back to
            // the origin. The look direction itself is never rewritten.
            var forward = ViewCamera.transform.forward;
            World.Portal.position = forward * PortalDistance;
            World.Portal.rotation = Quaternion.FromToRotation(Vector3.down, -forward);
            Selected = null;
            Beep(820, .1f); UI?.ShowToast("Portal ditempel di bidang ini.");
        }
        public void Zenith()
        {
            // Reference resetAnchorToOverheadCeiling: anchor strictly overhead, astronaut back to the
            // origin, manual view only nudged to 75° (yaw untouched).
            World.Portal.SetPositionAndRotation(Vector3.up * PortalDistance, Quaternion.identity);
            Selected = null;
            if (!GyroActive) SetPitch(75f);
            Beep(680, .08f); UI?.ShowToast("Jangkar kembali ke langit-langit atas.");
        }
        // Guide button "Arahkan ke atas": only steers the manual look (the gyro owns the view in AR).
        public void PointUp() { SetPitch(78f); Beep(740, .1f); }
        public void SetScale(int scale)
        {
            Beep(520, .08f);
            SetZoom(scale == 0 ? 26f : scale == 1 ? 54f : 84f);
            Selected = null;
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
            Selected = null;
            if (!GyroActive) { targetPitch = 84f; targetYaw = 0f; }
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
            var live = gyroMode && IsAR && Orientation.Tracking;
            if (Selected != null && !Selected.Target) Selected = null;

            // Astronaut position: always driven toward the room origin (or toward the selected
            // object), in Visualisasi 3D and in AR alike — the reference drives state.camPos every
            // frame regardless of the gyroscope, which is what keeps a pinned anchor at the aimed spot.
            if (!Home)
            {
                var targetPosition = Vector3.zero;
                if (Selected != null) targetPosition = gyroMode ? ApproachPosition() : FocusPosition();
                ViewCamera.transform.position = Vector3.Lerp(ViewCamera.transform.position, targetPosition, follow);
            }

            if (gyroMode)
            {
                // While the AR feed is paused/resuming, hold the camera instead of handing control
                // back to the manual 3D orbit, which would rotate the view up to the zenith.
                if (live && Orientation.TryGetAttitude(out var attitude))
                {
                    if (!gyroPrimed) { ViewCamera.transform.rotation = attitude; gyroPrimed = true; }
                    else ViewCamera.transform.rotation = Quaternion.Slerp(ViewCamera.transform.rotation, attitude, steer);
                }
            }
            else if (!Home)
            {
                if (Selected != null) LookAtSelected(steer);
                else ViewCamera.transform.rotation = Quaternion.Euler(-Pitch, yaw, 0);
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
        // Reference fly-to for the manual 3D view: distance from the on-screen fill, offset in portal space.
        private Vector3 FocusPosition()
        {
            var center = Selected.Target.position;
            float scale = World.Content ? World.Content.localScale.x : 1f;
            if (Selected.Group == "solar")
            {
                float radius = Selected.Radius * (Selected.Id == "saturn" ? 2.3f : Selected.Id == "uranus" ? 2.04f : 1f) * scale;
                float fill = .77f - .36f * Mathf.Min(1f, renderedZoom / 40f);
                float half = Mathf.Atan(Mathf.Tan(ViewCamera.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1f, ViewCamera.aspect) * fill);
                float distance = radius / Mathf.Max(.1f, Mathf.Sin(half));
                float cp = Mathf.Cos(inspectPitch * Mathf.Deg2Rad);
                var localDirection = new Vector3(cp * Mathf.Sin(inspectYaw * Mathf.Deg2Rad), Mathf.Sin(inspectPitch * Mathf.Deg2Rad), cp * Mathf.Cos(inspectYaw * Mathf.Deg2Rad));
                return center + World.Portal.rotation * localDirection * distance;
            }
            if (Selected.Group == "galaxy")
            {
                float radius = Selected.Radius * scale;
                float fill = Mathf.Clamp(1.32f - renderedZoom * .009f, .57f, .94f);
                float half = Mathf.Atan(Mathf.Tan(ViewCamera.fieldOfView * Mathf.Deg2Rad * .5f) * Mathf.Min(1f, ViewCamera.aspect) * fill);
                float distance = radius / Mathf.Max(.1f, Mathf.Tan(half));
                return center + World.Portal.rotation * new Vector3(.08f, -.96f, .27f).normalized * distance;
            }
            return ApproachPosition();
        }
        // Reference approach used for stars and for every selection while the gyroscope owns the view:
        // walk toward the object until the stop distance, otherwise stay at the room origin.
        private Vector3 ApproachPosition()
        {
            var center = Selected.Target.position;
            float scale = World.Content ? World.Content.localScale.x : 1f;
            float stop = (Selected.ApproachDistance > 0 ? Selected.ApproachDistance : 16f) * Mathf.Max(.55f, scale);
            float distance = center.magnitude;
            return distance > stop ? center - center / distance * stop : Vector3.zero;
        }
        private void LookAtSelected(float steer)
        {
            var look = Selected.Target.position - ViewCamera.transform.position;
            if (look.sqrMagnitude <= .001f) return;
            var desiredRotation = Quaternion.LookRotation(look.normalized, World.Portal.up);
            ViewCamera.transform.rotation = Quaternion.Slerp(ViewCamera.transform.rotation, desiredRotation, steer);
            // Keep the manual look state in sync so dropping the selection continues from this view.
            var forward = ViewCamera.transform.forward;
            targetYaw = yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            targetPitch = Pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg, -89.5f, 89.5f);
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

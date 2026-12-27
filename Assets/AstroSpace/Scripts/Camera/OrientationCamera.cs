using System;
using System.Collections;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace AstroSpace
{
    // Rotation-only passthrough, not positional tracking or a plane anchor.
    public sealed class OrientationCamera : MonoBehaviour
    {
        public bool Active { get; private set; }
        public bool Tracking => Active && SystemInfo.supportsGyroscope;
        WebCamTexture feed;
        Transform surface;
        Material material;
        Coroutine request;
        Camera view;
        bool wanted;
        Action<bool> result;
        public Action RestartFailed;
        public FeedExposure Exposure { get; private set; }
        public bool Stable { get; private set; }
        Mesh quadMesh;
        Quaternion filtered, previous;
        int samples;
        float lensRatio, savedFov, lastFrame, oldInterval;
        bool gyroOwned;
#if UNITY_EDITOR
        public Texture TestFeed { get; set; }
        public bool TestDenied { get; set; }
#endif

        void Awake() => Exposure = new FeedExposure();

        public void Begin(Camera camera, Action<bool> callback)
        {
            End();
            view = camera;
            savedFov = camera.fieldOfView;
            result = callback;
            wanted = true;
            waitingForPermission = false;
            request = StartCoroutine(StartFeed());
        }

        IEnumerator StartFeed()
        {
            yield return null;
#if UNITY_EDITOR
            if (TestDenied) { Fail(); yield break; }
            if (TestFeed) { Show(TestFeed); yield break; }
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            yield return EnsureCameraPermission();
            if (!wanted || !Permission.HasUserAuthorizedPermission(Permission.Camera)) { Fail(); yield break; }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            if (!wanted || !Application.HasUserAuthorization(UserAuthorization.WebCam)) { Fail(); yield break; }
#endif
            if (!OpenCamera()) { Fail(); yield break; }
            float deadline = Time.realtimeSinceStartup + 8f;
            while ((feed.width <= 16 || !feed.didUpdateThisFrame) && Time.realtimeSinceStartup < deadline) yield return null;
            if (feed.width <= 16 || !feed.isPlaying || !feed.didUpdateThisFrame) { Fail(); yield break; }
            Show(feed);
        }

        void Show(Texture source)
        {
            lastFrame = Time.unscaledTime;
            lensRatio = LensRatio();
            if (!surface)
            {
                var shader = Shader.Find("AstroSpace/CameraFeed");
                if (!shader) { Fail(); return; }
                var quad = new GameObject("Camera passthrough");
                quad.AddComponent<MeshFilter>().sharedMesh = quadMesh = MakeQuad();
                var renderer = quad.AddComponent<MeshRenderer>();
                material = new Material(shader);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                surface = quad.transform;
                surface.SetParent(view.transform, false);
            }
            material.mainTexture = source;
            surface.gameObject.SetActive(true);
            Active = true;
            if (Tracking)
            {
                oldInterval = Input.gyro.updateInterval;
                gyroOwned = !Input.gyro.enabled;
                Input.gyro.enabled = true;
                Input.gyro.updateInterval = 1f / 60;
            }
            request = null;
            // Only the Begin() caller gets the startup callback; a resume restart must not re-run it.
            var callback = result;
            result = null;
            callback?.Invoke(true);
        }

        bool OpenCamera()
        {
            try
            {
                foreach (var d in WebCamTexture.devices)
                {
                    if (d.isFrontFacing) continue;
                    feed = new WebCamTexture(d.name, 1280, 720, 30);
                    feed.Play();
                    return true;
                }
            }
            catch (Exception e) { Debug.LogWarning("Kamera: " + e.Message); }
            return false;
        }

        // Horizontal half-angle tangent. Camera2 metadata is an estimate for a logical multi-lens device.
        static float LensRatio()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "camera");
                using var cc = new AndroidJavaClass("android.hardware.camera2.CameraCharacteristics");
                using var facing = cc.GetStatic<AndroidJavaObject>("LENS_FACING");
                using var size = cc.GetStatic<AndroidJavaObject>("SENSOR_INFO_PHYSICAL_SIZE");
                using var focal = cc.GetStatic<AndroidJavaObject>("LENS_INFO_AVAILABLE_FOCAL_LENGTHS");
                foreach (var id in manager.Call<string[]>("getCameraIdList"))
                {
                    using var lens = manager.Call<AndroidJavaObject>("getCameraCharacteristics", id);
                    using var side = lens.Call<AndroidJavaObject>("get", facing);
                    if (side.Call<int>("intValue") != 1) continue;
                    using var sensor = lens.Call<AndroidJavaObject>("get", size);
                    var lengths = lens.Call<float[]>("get", focal);
                    return Mathf.Clamp(sensor.Call<float>("getWidth") / (2 * lengths[0]), .4f, 1.3f);
                }
            }
            catch (AndroidJavaException) { }
#endif
            return Mathf.Tan(33 * Mathf.Deg2Rad);
        }

        internal static Mesh MakeQuad()
        {
            var mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-.5f, -.5f, 0f), new Vector3(.5f, -.5f, 0f), new Vector3(-.5f, .5f, 0f), new Vector3(.5f, .5f, 0f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            return mesh;
        }

        bool permissionDone, waitingForPermission;

        IEnumerator EnsureCameraPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Permission.HasUserAuthorizedPermission(Permission.Camera)) yield break;
            permissionDone = false;
            waitingForPermission = true;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => permissionDone = true;
            callbacks.PermissionDenied += _ => permissionDone = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            while (!permissionDone && wanted) yield return null;
            waitingForPermission = false;
#endif
            yield break;
        }

        void Fail()
        {
            request = null;
            var callback = result;
            result = null;
            End();
            if (callback != null) callback(false); else RestartFailed?.Invoke();
        }

        public void End()
        {
            wanted = false;
            waitingForPermission = false;
            result = null;
            if (request != null) { StopCoroutine(request); request = null; }
            Release();
        }

        void Release()
        {
            if (Tracking)
            {
                if (oldInterval > 0) Input.gyro.updateInterval = oldInterval;
                if (gyroOwned) Input.gyro.enabled = false;
            }
            if (view && Active) view.fieldOfView = savedFov;
            samples = 0;
            Stable = false;
            Exposure?.Release();
            Active = false;
            if (surface) surface.gameObject.SetActive(false);
            if (material) material.mainTexture = null;
            if (feed) { feed.Stop(); Destroy(feed); feed = null; }
        }

        void OnApplicationPause(bool pause)
        {
            if (!gameObject.scene.IsValid() || !wanted) return;
            // The system camera-permission dialog pauses the activity; keep this coroutine alive so
            // the granted result can continue straight into the camera feed and gyroscope startup.
            if (waitingForPermission) return;
            if (pause)
            {
                if (request != null) StopCoroutine(request);
                request = null;
                Release();
            }
            else if (request == null && !Active) request = StartCoroutine(StartFeed());
        }

        void OnDisable()
        {
            if (request != null) { StopCoroutine(request); request = null; }
            Release();
        }

        // Screen orientation relative to the device's natural portrait frame (counter-clockwise degrees).
        static float ScreenAngle()
        {
            switch (Screen.orientation)
            {
                case ScreenOrientation.LandscapeLeft: return 90f;
                case ScreenOrientation.LandscapeRight: return -90f;
                case ScreenOrientation.PortraitUpsideDown: return 180f;
                default: return 0f;
            }
        }

        static bool IsUsableAttitude(float normSquared) =>
            !float.IsNaN(normSquared) && normSquared > 0.25f && normSquared < 4f;

        // Right after Input.gyro.enabled = true (and for a frame or two on resume) the sensor can
        // still report the zero quaternion; never treat that as a real orientation.
        public bool TryGetAttitude(out Quaternion attitude)
        {
            // Hold the displayed pose between camera frames, even on a 120 Hz display.
            if (Stable && feed && !feed.didUpdateThisFrame) { attitude = filtered; return true; }
            var a = Input.gyro.attitude;
            return Filter(a, ScreenAngle(), Time.unscaledTime, out attitude);
        }

        float lastPoseTime;
        internal bool Filter(Quaternion a, float screenAngle, float now, out Quaternion attitude)
        {
            float n = a.x * a.x + a.y * a.y + a.z * a.z + a.w * a.w;
            if (!IsUsableAttitude(n)) { Stable = false; samples = 0; attitude = filtered; return false; }
            float inv = 1f / Mathf.Sqrt(n);
            var pose = Quaternion.Euler(90f, 0f, 0f) * new Quaternion(a.x * inv, a.y * inv, -a.z * inv, -a.w * inv) * Quaternion.Euler(0f, 0f, screenAngle);
            float change = samples == 0 ? 0 : Quaternion.Angle(previous, pose);
            previous = pose;
            if (!Stable && change > 5) samples = 0;
            if (samples++ < 3) { attitude = filtered; return false; }
            if (!Stable) filtered = pose;
            else
            {
                float error = Quaternion.Angle(filtered, pose);
                var speed = Mathf.Lerp(10, 64, Mathf.InverseLerp(.08f, 2.2f, error));
                if (error > .04f) filtered = Quaternion.Slerp(filtered, pose, 1 - Mathf.Exp(-speed * Mathf.Clamp(now - lastPoseTime, 0, .075f)));
            }
            lastPoseTime = now;
            Stable = true;
            attitude = filtered;
            return true;
        }

        void LateUpdate()
        {
#if UNITY_EDITOR
            if (Active && TestFeed)
            {
                Exposure.Tick(TestFeed);
                material.SetFloat("_Dim", Exposure.Dim);
                surface.localPosition = Vector3.forward * 700;
                surface.localScale = Vector3.one * 3200;
                return;
            }
#endif
            if (!Active || !feed || !surface) return;
            if (feed.didUpdateThisFrame) lastFrame = Time.unscaledTime;
            if (Time.unscaledTime - lastFrame > 6) { Fail(); return; }
            Exposure.Tick(feed);
            material.SetFloat("_Dim", Exposure.Dim);
            const float depth = 700f;
            float rotationAngle = feed.videoRotationAngle + ScreenAngle();
            bool sideways = Mathf.Abs(Mathf.DeltaAngle(0f, rotationAngle)) % 180f > 45f;
            float aspect = (float)feed.width / feed.height;
            float oriented = sideways ? 1f / aspect : aspect;
            float tangent = lensRatio / (sideways ? 1 : aspect) * Mathf.Min(1, oriented / view.aspect);
            view.fieldOfView = 2 * Mathf.Atan(tangent) * Mathf.Rad2Deg;
            float height = 2 * depth * tangent * Mathf.Max(1, view.aspect / oriented);
            float width = height * oriented;
            surface.localPosition = Vector3.forward * depth;
            surface.localRotation = Quaternion.Euler(0, 0, -rotationAngle);
            surface.localScale = new Vector3(sideways ? height : width, (sideways ? width : height) * (feed.videoVerticallyMirrored ? -1 : 1), 1);
        }

        void OnDestroy() { End(); if (material) Destroy(material); if (quadMesh) Destroy(quadMesh); if (surface) Destroy(surface.gameObject); }
    }
}

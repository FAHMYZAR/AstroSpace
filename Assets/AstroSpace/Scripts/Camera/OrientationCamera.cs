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

        public void Begin(Camera camera, Action<bool> callback)
        {
            End();
            view = camera;
            result = callback;
            wanted = true;
            waitingForPermission = false;
            request = StartCoroutine(StartFeed());
        }

        IEnumerator StartFeed()
        {
            yield return null;
#if UNITY_ANDROID && !UNITY_EDITOR
            yield return EnsureCameraPermission();
            if (!wanted || !Permission.HasUserAuthorizedPermission(Permission.Camera)) { Fail(); yield break; }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
                yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
            if (!wanted || !Application.HasUserAuthorization(UserAuthorization.WebCam)) { Fail(); yield break; }
#endif
            var devices = WebCamTexture.devices;
            if (devices.Length == 0) { Fail(); yield break; }
            var device = devices[0];
            foreach (var d in devices) if (!d.isFrontFacing) { device = d; break; }
            feed = new WebCamTexture(device.name, 1280, 720, 30);
            feed.Play();
            float deadline = Time.realtimeSinceStartup + 8f;
            while (feed.width <= 16 && Time.realtimeSinceStartup < deadline) yield return null;
            if (feed.width <= 16) { Fail(); yield break; }
            if (!surface)
            {
                var shader = Shader.Find("AstroSpace/CameraFeed");
                if (!shader) { Fail(); yield break; }
                var quad = new GameObject("Camera passthrough");
                quad.AddComponent<MeshFilter>().sharedMesh = MakeQuad();
                var renderer = quad.AddComponent<MeshRenderer>();
                material = new Material(shader);
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                surface = quad.transform;
                surface.SetParent(view.transform, false);
            }
            material.mainTexture = feed;
            surface.gameObject.SetActive(true);
            Active = true;
            if (Tracking) Input.gyro.enabled = true;
            request = null;
            result?.Invoke(true);
        }

        static Mesh MakeQuad()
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
            callbacks.PermissionDeniedAndDontAskAgain += _ => permissionDone = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            while (!permissionDone && wanted) yield return null;
            waitingForPermission = false;
#endif
            yield break;
        }

        void Fail() { request = null; End(); result?.Invoke(false); }

        public void End()
        {
            wanted = false;
            waitingForPermission = false;
            if (request != null) { StopCoroutine(request); request = null; }
            Release();
        }

        void Release()
        {
            if (Tracking) Input.gyro.enabled = false;
            Active = false;
            if (surface) surface.gameObject.SetActive(false);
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

        public Quaternion Attitude()
        {
            var a = Input.gyro.attitude;
            return Quaternion.Euler(90, 0, 0) * new Quaternion(a.x, a.y, -a.z, -a.w) * Quaternion.Euler(0, 0, ScreenAngle());
        }

        void LateUpdate()
        {
            if (!Active || !feed || !surface) return;
            const float depth = 700f;
            float half = depth * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f);
            float rotationAngle = feed.videoRotationAngle + ScreenAngle();
            bool sideways = Mathf.Abs(Mathf.DeltaAngle(0f, rotationAngle)) % 180f > 45f;
            float aspect = (float)feed.width / feed.height;
            float oriented = sideways ? 1f / aspect : aspect;
            float height = Mathf.Max(2 * half, 2 * half * view.aspect / oriented) * 1.02f;
            float width = height * oriented;
            surface.localPosition = Vector3.forward * depth;
            surface.localRotation = Quaternion.Euler(0, 0, -rotationAngle);
            surface.localScale = new Vector3(sideways ? height : width, (sideways ? width : height) * (feed.videoVerticallyMirrored ? -1 : 1), 1);
        }

        void OnDestroy() { End(); if (material) Destroy(material); }
    }
}

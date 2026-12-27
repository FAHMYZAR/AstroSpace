using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.XR.Management;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace AstroSpace
{
    internal sealed class SurfaceSession
    {
        readonly List<ARRaycastHit> hits = new();
        XRManagerSettings loader;
        GameObject session, rig;
        ARCameraManager cameraManager;
        ARPlaneManager planes;
        ARRaycastManager rays;
        ARAnchorManager anchors;
        ARAnchor anchor;
        ARPlane candidate;
        Material dim;
        Mesh quad;
        InputAction position, rotation;
        float lastFrame;
        bool paused, received, placed;
        public Camera Camera { get; private set; }
        public Pose Pose { get; private set; }
        public bool Tracking => !paused && received && ARSession.state == ARSessionState.SessionTracking;
        public bool Located => Tracking && anchor && anchor.trackingState == TrackingState.Tracking;
        public bool Placed => placed;
        public bool Denied { get; private set; }
        public bool Ready => Tracking && candidate && candidate.trackingState == TrackingState.Tracking;
        // One grace window covers startup, resume and a genuinely dead session: ARSession can
        // report Unsupported transiently while its subsystem restarts after being re-enabled.
        public bool Failed => !paused && Time.unscaledTime - lastFrame > 12;

        public IEnumerator Begin()
        {
            // Let the previous WebCamTexture release its native camera first.
            yield return null;
            if (Application.platform != RuntimePlatform.Android) yield break;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                bool complete = false;
                var callbacks = new PermissionCallbacks();
                callbacks.PermissionGranted += _ => complete = true;
                callbacks.PermissionDenied += _ => complete = true;
                Permission.RequestUserPermission(Permission.Camera, callbacks);
                while (!complete) yield return null;
                if (!Permission.HasUserAuthorizedPermission(Permission.Camera)) { Denied = true; yield break; }
            }
#endif
            loader = XRGeneralSettings.Instance ? XRGeneralSettings.Instance.Manager : null;
            if (!loader) yield break;
            loader.InitializeLoaderSync();
            if (!loader.activeLoader) yield break;
            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            if (ARSession.state != ARSessionState.Ready) yield break;

            session = new GameObject("AR Session", typeof(ARSession), typeof(ARInputManager));
            rig = new GameObject("XR Origin");
            rig.SetActive(false);
            var origin = rig.AddComponent<XROrigin>();
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(rig.transform, false);
            var go = new GameObject("AR Camera");
            go.transform.SetParent(offset.transform, false);
            Camera = go.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Color.black;
            Camera.nearClipPlane = .025f;
            Camera.farClipPlane = 30;
            origin.Camera = Camera;
            origin.CameraFloorOffsetObject = offset;
            origin.CameraYOffset = 0;
            cameraManager = go.AddComponent<ARCameraManager>();
            cameraManager.requestedBackgroundRenderingMode = CameraBackgroundRenderingMode.BeforeOpaques;
            cameraManager.frameReceived += Frame;
            go.AddComponent<ARCameraBackground>();
            var driver = go.AddComponent<TrackedPoseDriver>();
            position = new InputAction("Position", binding: "<HandheldARInputDevice>/devicePosition", expectedControlType: "Vector3");
            rotation = new InputAction("Rotation", binding: "<HandheldARInputDevice>/deviceRotation", expectedControlType: "Quaternion");
            position.AddBinding("<XRHMD>/centerEyePosition");
            rotation.AddBinding("<XRHMD>/centerEyeRotation");
            driver.positionInput = new InputActionProperty(position);
            driver.rotationInput = new InputActionProperty(rotation);
            planes = rig.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            rays = rig.AddComponent<ARRaycastManager>();
            anchors = rig.AddComponent<ARAnchorManager>();
            var overlay = new GameObject("Camera exposure");
            overlay.transform.SetParent(go.transform, false);
            overlay.transform.localPosition = Vector3.forward;
            overlay.AddComponent<MeshFilter>().sharedMesh = quad = OrientationCamera.MakeQuad();
            overlay.AddComponent<MeshRenderer>().sharedMaterial = dim = new Material(Shader.Find("AstroSpace/BackgroundDim"));
            lastFrame = Time.unscaledTime;
            rig.SetActive(true);
        }

        void Frame(ARCameraFrameEventArgs args)
        {
            received = true;
            lastFrame = Time.unscaledTime;
        }

        public void Tick(FeedExposure exposure)
        {
            candidate = null;
            if (paused) return;
            exposure.Tick(null, cameraManager);
            dim.SetFloat("_Dim", exposure.Dim);
            if (!Tracking) return;
            if (placed)
            {
                if (Located) Pose = new Pose(anchor.transform.position, anchor.transform.rotation);
                return;
            }
            if (!rays.Raycast(new Vector2(Screen.width, Screen.height) * .5f, hits, TrackableType.PlaneWithinPolygon)) return;
            foreach (var hit in hits)
            {
                var plane = planes.GetPlane(hit.trackableId);
                if (!plane || plane.alignment != PlaneAlignment.HorizontalUp || plane.trackingState != TrackingState.Tracking) continue;
                candidate = plane;
                Pose = hit.pose;
                break;
            }
        }

        public bool Confirm()
        {
            if (!Ready || placed) return false;
            anchor = anchors.AttachAnchor(candidate, Pose);
            if (!anchor) return false;
            placed = true;
            candidate = null;
            planes.requestedDetectionMode = PlaneDetectionMode.None;
            return true;
        }

        public void Reset()
        {
            if (anchor) anchors.TryRemoveAnchor(anchor);
            anchor = null;
            placed = false;
            candidate = null;
            if (planes) planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
        }

        public void Pause(bool value)
        {
            paused = value;
            received = false;
            lastFrame = Time.unscaledTime;
            if (!session) return;
            if (value) { rig.SetActive(false); session.SetActive(false); }
            else { session.SetActive(true); rig.SetActive(true); }
        }

        public void End()
        {
            if (cameraManager) cameraManager.frameReceived -= Frame;
            if (rig)
            {
                if (rig.activeSelf) Reset();
                rig.SetActive(false);
                Object.Destroy(rig);
            }
            if (session) { session.SetActive(false); Object.Destroy(session); }
            position?.Dispose();
            rotation?.Dispose();
            if (quad) Object.Destroy(quad);
            if (dim) Object.Destroy(dim);
            if (loader && loader.isInitializationComplete) loader.DeinitializeLoader();
        }
    }
}

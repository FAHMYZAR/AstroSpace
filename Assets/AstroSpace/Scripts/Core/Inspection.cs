using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace AstroSpace
{
    // The overlay owns its projection; even a before-render XR pose update cannot move it.
    internal sealed class Inspection
    {
        const int Layer = 30;
        const float Distance = 8;
        readonly Camera camera;
        readonly Transform pivot;
        readonly UniversalAdditionalCameraData stack;
        Quaternion initial;
        Vector2 velocity;
        float radius, elapsed, magnification;
        bool held, touched, moved;

        public Inspection(Camera view)
        {
            stack = view.GetUniversalAdditionalCameraData();
            view.cullingMask &= ~(1 << Layer);
            camera = new GameObject("Inspection Camera").AddComponent<Camera>();
            camera.enabled = false;
            camera.transform.position = Vector3.back * Distance;
            camera.cullingMask = 1 << Layer;
            camera.fieldOfView = 35;
            camera.farClipPlane = 24;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderType = CameraRenderType.Overlay;
            data.renderShadows = false;
            stack.cameraStack.Add(camera);
            pivot = new GameObject("Inspection").transform;
            pivot.gameObject.layer = Layer;
        }

        public void Show(CosmosWorld world, CelestialBody body)
        {
            var visual = world.CopyVisual(body, pivot, out radius);
            foreach (var t in visual.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            initial = Quaternion.Euler(body.Group == "galaxy" ? 72 : body.Id == "saturn" ? 24 : 12,
                body.Id == "uranus" ? 26 : 0, 0);
            Reset();
            elapsed = 0;
            magnification = 1;
            camera.enabled = true;
        }

        public void Reset()
        {
            pivot.rotation = initial;
            velocity = Vector2.zero;
            touched = held = moved = false;
        }

        public void Touch(bool down)
        {
            held = down;
            if (down) { touched = true; velocity = Vector2.zero; }
        }

        void Rotate(Vector2 degrees)
        {
            var axis = new Vector3(-degrees.y, -degrees.x, 0);
            pivot.rotation = Quaternion.AngleAxis(degrees.magnitude, axis) * pivot.rotation;
        }

        public void Drag(Vector2 delta)
        {
            touched = moved = true;
            var degrees = delta * .5f;
            Rotate(degrees);
            velocity = Vector2.ClampMagnitude(degrees / Mathf.Max(.008f, Time.unscaledDeltaTime), 260);
        }

        public void Frame(Rect area, float zoom, bool playing)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
            if (!held && !moved && velocity.sqrMagnitude > .1f) Rotate(velocity * dt);
            if (!moved) velocity *= Mathf.Exp(-7 * dt);
            if (!touched && playing) pivot.Rotate(Vector3.up, 4 * dt);
            moved = false;
            elapsed += dt;
            float ease = Mathf.SmoothStep(0, 1, elapsed / .28f);
            Vector2 center = Vector2.Lerp(new Vector2(Screen.width, Screen.height) * .5f, area.center, ease);
            var p = Matrix4x4.Perspective(camera.fieldOfView, (float)Screen.width / Screen.height, camera.nearClipPlane, camera.farClipPlane);
            p.m02 = 1 - 2 * center.x / Screen.width;
            p.m12 = 1 - 2 * center.y / Screen.height;
            camera.projectionMatrix = p;
            // Tangent cone to the rotation-invariant enclosing sphere, using both focal lengths.
            float focal = .5f * Mathf.Max(p.m00 * Screen.width, p.m11 * Screen.height);
            magnification = Mathf.Lerp(magnification, Mathf.Pow(2, (50 - zoom) / 32), 1 - Mathf.Exp(-16 * dt));
            float pixels = .34f * Mathf.Min(area.width, area.height) * magnification * Mathf.Lerp(.44f, 1, ease);
            pivot.localScale = Vector3.one * (Distance * Mathf.Sin(Mathf.Atan(pixels / focal)) / radius);
        }

        public void Hide()
        {
            camera.enabled = false;
            for (int i = pivot.childCount - 1; i >= 0; i--)
            {
                var child = pivot.GetChild(i);
                child.gameObject.SetActive(false);
                child.SetParent(null);
                Object.Destroy(child.gameObject);
            }
        }

        public void Dispose()
        {
            if (stack && camera) stack.cameraStack.Remove(camera);
            if (camera) Object.Destroy(camera.gameObject);
            if (pivot) Object.Destroy(pivot.gameObject);
        }
    }
}

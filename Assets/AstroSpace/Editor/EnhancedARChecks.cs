using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AstroSpace
{
    // Run in Play Mode. Camera and permission cases use Editor fixtures; no device is accessed.
    public static class EnhancedARChecks
    {
        const string Output = "Logs/EnhancedAR/";
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        static int failures;
        static EditorWindow game;
        static PropertyInfo size;
        static AstroController c;

        [MenuItem("Astro Space/Test Enhanced AR (Play Mode)")]
        public static void Run()
        {
            if (!Application.isPlaying) throw new System.InvalidOperationException("Masuk Play Mode terlebih dahulu.");
            Directory.CreateDirectory(Output);
            File.WriteAllText(Output + "results.txt", "Unity " + Application.unityVersion + " / Editor\n");
            failures = 0;
            c = Object.FindAnyObjectByType<AstroController>();
            game = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
            size = game.GetType().GetProperty("selectedSizeIndex", Flags);
            c.StartCoroutine(Check());
        }

        static void Expect(bool ok, string name)
        {
            if (!ok) failures++;
            File.AppendAllText(Output + "results.txt", (ok ? "PASS " : "FAIL ") + name + "\n");
        }

        static IEnumerator Resolution(int w, int h, float density)
        {
            c.UI.TestDensity = density;
            game.GetType().GetMethod("SetCustomResolution", Flags).Invoke(game,
                new object[] { new Vector2(w, h), "Astro QA " + w + "x" + h });
            yield return new WaitForSecondsRealtime(.65f);
            Expect(Screen.width == w && Screen.height == h, $"{w}x{h} / {density}");
        }

        static IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output + name + ".jpg", image.EncodeToJPG(90));
            Object.Destroy(image);
        }

        static void Pointer(VisualElement target, int finger, TouchPhase phase, float x)
        {
            var touch = new Touch { fingerId = finger, position = new Vector2(x, 250), phase = phase, tapCount = 1 };
            using EventBase evt = phase switch
            {
                TouchPhase.Began => PointerDownEvent.GetPooled(touch, EventModifiers.None),
                TouchPhase.Moved => PointerMoveEvent.GetPooled(touch, EventModifiers.None),
                _ => PointerUpEvent.GetPooled(touch, EventModifiers.None)
            };
            evt.target = target;
            target.SendEvent(evt);
        }

        static IEnumerator Check()
        {
            var original = size.GetValue(game);
            bool background = Application.runInBackground;
            bool auto = c.Exposure.Automatic;
            float manual = c.Exposure.Manual;
            var o = c.Orientation;
            var world = c.World;
            var viewport = c.UI.Document.rootVisualElement.Q("viewport");
            Application.runInBackground = true;
            try
            {
                c.GoHome();
                yield return Resolution(1080, 2412, 2.63f);
                yield return Shot("home");
                c.Enter3D();
                c.SetScale(0);
                yield return new WaitForSecondsRealtime(1);
                yield return Shot("overview");
                var orbit = world.Content.Find("Solar System/Orbit Guide");
                c.ToggleLabels();
                yield return null;
                Expect(!c.ShowsLabels && orbit.gameObject.activeInHierarchy, "labels off / orbits on");
                c.ToggleLabels();
                c.ToggleOrbits();
                yield return null;
                Expect(c.ShowsLabels && !orbit.gameObject.activeInHierarchy, "labels on / orbits off");
                c.ToggleOrbits();
                c.SetPitch(15);
                yield return new WaitForSecondsRealtime(.75f);
                Expect(!c.LookingAtPortal, "offscreen guide");
                c.PinPortal();
                yield return null;
                var preview = world.Portal.position;
                c.ConfirmPlacement();
                yield return null;
                Expect((world.Portal.position - preview).magnitude < .001f && c.LookingAtPortal &&
                    Vector3.Distance(preview, c.ViewCamera.transform.forward * 58) < .01f, "reticle / preview / confirmation");
                c.Zenith();
                c.SetScale(0);
                c.TogglePlaying();
                yield return new WaitForSecondsRealtime(.8f);
                Expect(world.Bodies.Count == 24, "catalog count");
                var filter = typeof(OrientationCamera).GetMethod("Filter", Flags);
                foreach (int degrees in new[] { 0, 90, -90 })
                {
                    object[] args = { default(Quaternion), (float)degrees, 0f, null };
                    bool valid = !(bool)filter.Invoke(o, args);
                    args[0] = Quaternion.identity;
                    for (int j = 1; j <= 4; j++)
                    {
                        args[2] = j / 60f;
                        valid &= (bool)filter.Invoke(o, args) == (j == 4);
                    }
                    var expected = Quaternion.Euler(90,0,0) * Quaternion.Euler(0,0,degrees);
                    Expect(valid && Quaternion.Angle(expected, (Quaternion)args[3]) < .1f, "synthetic gyro " + degrees);
                }
                o.End();
                foreach (var body in world.Bodies)
                {
                    var anchor = world.Portal.position;
                    var zoom = c.Zoom;
                    var scale = world.Content.localScale;
                    var view = c.ViewCamera.transform.rotation;
                    c.Select(body);
                    yield return new WaitForSecondsRealtime(.39f);
                    var root = GameObject.Find("Inspection").transform;
                    var cam = GameObject.Find("Inspection Camera").GetComponent<Camera>();
                    var area = c.InspectionArea;
                    Vector2 center = cam.WorldToScreenPoint(root.position);
                    bool valid = root.childCount == 1 && Vector2.Distance(center, area.center) < 2;
                    var renderers = root.GetComponentsInChildren<MeshRenderer>();
                    valid &= renderers.Length >= (body.Group != "solar" || body.Id is "earth" or "sun" or "saturn" or "uranus" ? 2 : 1);
                    foreach (var r in renderers)
                    {
                        valid &= r.sharedMaterial && r.sharedMaterial.shader.isSupported && r.isVisible;
                        if (r.name == "Corona") continue;
                        var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                        if (!mesh.isReadable) continue;
                        foreach (var v in mesh.vertices)
                        {
                            var p = cam.WorldToScreenPoint(r.transform.TransformPoint(v));
                            valid &= p.z > cam.nearClipPlane && area.Contains(p);
                        }
                    }
                    yield return Shot(body.Id);
                    float start = root.localScale.x;
                    var orientation = root.rotation;
                    c.Touch(true);
                    c.Drag(new Vector2(0, 300));
                    valid &= Quaternion.Angle(orientation, root.rotation) > 140;
                    c.Drag(new Vector2(290, 0));
                    c.Touch(false);
                    c.SetZoom(20);
                    yield return new WaitForSecondsRealtime(.15f);
                    valid &= root.localScale.x > start * 1.3f;
                    c.Fit();
                    valid &= Quaternion.Angle(orientation, root.rotation) < 1 && c.Zoom == 50;
                    c.ResetView();
                    yield return null;
                    valid &= c.Selected == null && !world.Playing && c.Zoom == zoom && world.Portal.position == anchor &&
                        Vector3.Distance(world.Content.localScale, scale) < .001f && Quaternion.Angle(view, c.ViewCamera.transform.rotation) < .1f;
                    Expect(valid, body.Id + " hierarchy / framing / rotation / zoom / fit / restore");
                }
                c.TogglePlaying();
                c.Select(world.Bodies[3]);
                yield return new WaitForSecondsRealtime(.5f);
                Pointer(viewport, 0, TouchPhase.Began, 100);
                Pointer(viewport, 1, TouchPhase.Began, 200);
                Pointer(viewport, 1, TouchPhase.Moved, 300);
                Pointer(viewport, 1, TouchPhase.Ended, 300);
                Pointer(viewport, 0, TouchPhase.Ended, 100);
                yield return null;
                Expect(c.Zoom < 30 && c.Selected == world.Bodies[3], "UI Toolkit two touches / pinch release");
                c.Fit();
                yield return Resolution(1080, 1920, 2.63f);
                yield return Shot("portrait");
                c.Select(world.Bodies[7]);
                yield return Resolution(2412, 1080, 2.63f);
                yield return Shot("landscape");
                c.Select(world.Bodies[16]);
                yield return Resolution(1600, 1200, 1.6f);
                yield return Shot("tablet");
                c.ResetView();
                yield return Resolution(1080, 1920, 2.63f);
                o.TestDenied = true;
                c.EnterAR();
                yield return new WaitForSecondsRealtime(.3f);
                Expect(!c.IsAR && !c.Home && c.LandingMessage != null, "simulated denial -> 3D");
                o.TestDenied = false;
                o.TestFeed = Texture2D.blackTexture;
                c.Exposure.Configure(true, .31f);
                c.EnterSurface();
                yield return new WaitForSecondsRealtime(2);
                Expect(!c.Surface && c.IsAR && c.Exposure.Dim < .12f, $"Editor unsupported -> sky, black {c.Exposure.Dim:F3}");
                yield return Shot("dark");
                o.SendMessage("OnApplicationPause", true);
                Expect(!o.Active, "pause releases feed");
                o.TestFeed = Texture2D.whiteTexture;
                o.SendMessage("OnApplicationPause", false);
                yield return new WaitForSecondsRealtime(2);
                Expect(c.IsAR && c.Exposure.Dim > .35f, $"resume white {c.Exposure.Dim:F3}");
                yield return Shot("bright");
                c.Exposure.Configure(false, .31f);
                yield return new WaitForSecondsRealtime(.5f);
                var stored = new FeedExposure();
                Expect(!stored.Automatic && Mathf.Abs(c.Exposure.Dim - .31f) < .01f && stored.Manual == .31f, "manual / prefs");
                for (int i = 0; i < 3; i++)
                {
                    c.Enter3D();
                    c.EnterAR();
                    yield return new WaitForSecondsRealtime(.18f);
                    Expect(c.IsAR, "repeat " + i);
                }
                o.TestDenied = true;
                o.SendMessage("OnApplicationPause", true);
                o.SendMessage("OnApplicationPause", false);
                yield return new WaitForSecondsRealtime(.2f);
                Expect(!c.IsAR && !c.Home, "failed restart -> 3D");
                var generated = new GameObject("Generated QA").AddComponent<CosmosWorld>();
                generated.Initialize();
                generated.SetView(26, null, true, false);
                Expect(generated.Bodies.Count == 24 && generated.Content.Find("Solar System/Orbit Guide").GetComponent<MeshFilter>().sharedMesh.GetTopology(0) == MeshTopology.Triangles &&
                    generated.Bodies[0].Target.GetComponent<MeshRenderer>().sharedMaterial.shader.name == "AstroSpace/Solar", "generated world");
                Object.Destroy(generated.gameObject);
                File.AppendAllText(Output + "results.txt", $"Finished: {failures} failed\n");
            }
            finally
            {
                c.Enter3D();
                o.TestDenied = false;
                o.TestFeed = null;
                c.Exposure.Configure(auto, manual);
                c.UI.TestDensity = 0;
                size.SetValue(game, original);
                Application.runInBackground = background;
            }
        }

        // Captures the documented UI states at phone size for README.md (Play Mode only).
        [MenuItem("Astro Space/Capture README UI (Play Mode)")]
        public static void CaptureReadme()
        {
            if (!Application.isPlaying) throw new System.InvalidOperationException("Masuk Play Mode terlebih dahulu.");
            c = Object.FindAnyObjectByType<AstroController>();
            game = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
            size = game.GetType().GetProperty("selectedSizeIndex", Flags);
            c.StartCoroutine(Capture());
        }

        static IEnumerator SetRes(int w, int h, float density)
        {
            c.UI.TestDensity = density;
            game.GetType().GetMethod("SetCustomResolution", Flags).Invoke(game,
                new object[] { new Vector2(w, h), "Astro README " + w + "x" + h });
            yield return new WaitForSecondsRealtime(.65f);
        }

        static IEnumerator ShotUI(string name)
        {
            yield return new WaitForEndOfFrame();
            var src = ScreenCapture.CaptureScreenshotAsTexture();
            var rt = RenderTexture.GetTemporary(810, 1440, 0);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var dst = new Texture2D(810, 1440, TextureFormat.RGB24, false);
            dst.ReadPixels(new Rect(0, 0, 810, 1440), 0, 0);
            dst.Apply();
            RenderTexture.active = prev;
            Directory.CreateDirectory("Docs/EnhancedAR/UI");
            File.WriteAllBytes("Docs/EnhancedAR/UI/" + name + ".jpg", dst.EncodeToJPG(88));
            Object.Destroy(src); Object.Destroy(dst);
            RenderTexture.ReleaseTemporary(rt);
        }

        static MethodInfo UI(string name) => typeof(AstroUI).GetMethod(name, Flags);
        static void CallUI(string name, params object[] args) => UI(name)?.Invoke(c.UI, args);
        static object FieldUI(string name) => typeof(AstroUI).GetField(name, Flags)?.GetValue(c.UI);
        static void SetFieldUI(string name, object value) => typeof(AstroUI).GetField(name, Flags)?.SetValue(c.UI, value);

        static IEnumerator Capture()
        {
            var original = size.GetValue(game);
            bool background = Application.runInBackground;
            bool auto = c.Exposure.Automatic;
            float manual = c.Exposure.Manual;
            bool wasDark = FieldUI("dark") is true;
            Application.runInBackground = true;
            var root = c.UI.Document.rootVisualElement;
            Texture2D feed = null;
            try
            {
                yield return SetRes(1080, 1920, 2.63f);
                c.GoHome();
                yield return new WaitForSecondsRealtime(.9f);
                yield return ShotUI("01-home");
                SetFieldUI("creditsOpen", true);
                var setHidden = typeof(AstroUI).GetMethod("SetHidden", BindingFlags.NonPublic | BindingFlags.Static);
                setHidden?.Invoke(null, new object[] { root.Q("creditsBody"), false });
                var homeScroll = root.Q<ScrollView>("home");
                if (homeScroll != null) homeScroll.scrollOffset = new Vector2(0, 850);
                yield return new WaitForSecondsRealtime(.4f);
                yield return ShotUI("02-home-kredit");
                if (homeScroll != null) homeScroll.scrollOffset = Vector2.zero;
                SetFieldUI("creditsOpen", false);
                setHidden?.Invoke(null, new object[] { root.Q("creditsBody"), true });

                c.Enter3D();
                c.SetScale(0);
                yield return new WaitForSecondsRealtime(1.1f);
                yield return ShotUI("03-overview-surya");
                CallUI("SetSheet", true);
                yield return new WaitForSecondsRealtime(.5f);
                yield return ShotUI("04-sheet-terbuka");
                CallUI("SetSheet", false);
                c.SetScale(1);
                yield return new WaitForSecondsRealtime(1f);
                yield return ShotUI("05-skala-bimasakti");
                c.SetScale(2);
                yield return new WaitForSecondsRealtime(1f);
                yield return ShotUI("06-skala-galaksi");
                c.SetScale(0);
                yield return new WaitForSecondsRealtime(.6f);

                CallUI("SetCatalog", true);
                CallUI("SetCatalogGroup", 0);
                yield return new WaitForSecondsRealtime(.5f);
                yield return ShotUI("07-katalog-surya");
                CallUI("SetCatalogGroup", 1);
                yield return new WaitForSecondsRealtime(.4f);
                yield return ShotUI("08-katalog-bintang");
                CallUI("SetCatalogGroup", 2);
                yield return new WaitForSecondsRealtime(.4f);
                yield return ShotUI("09-katalog-galaksi");
                CallUI("SetCatalog", false);

                c.Select(c.World.Bodies[3]); // Bumi
                yield return new WaitForSecondsRealtime(.7f);
                CallUI("SetInspectorCollapsed", false);
                yield return new WaitForSecondsRealtime(.4f);
                yield return ShotUI("10-info-bumi");
                CallUI("SetInspectorCollapsed", true);
                yield return new WaitForSecondsRealtime(.4f);
                yield return ShotUI("11-info-ciut");
                c.ResetView();
                c.Select(c.World.Bodies[7]); // Saturnus
                yield return new WaitForSecondsRealtime(.7f);
                yield return ShotUI("12-inspeksi-saturnus");
                c.ResetView();
                c.Select(c.World.Bodies[16]); // Bima Sakti
                yield return new WaitForSecondsRealtime(.7f);
                yield return ShotUI("13-inspeksi-bimasakti");
                c.ResetView();

                if (wasDark)
                {
                    CallUI("ToggleTheme");
                    yield return new WaitForSecondsRealtime(.6f);
                    yield return ShotUI("14-terang");
                    CallUI("ToggleTheme");
                    yield return new WaitForSecondsRealtime(.3f);
                }

                var feedPath = "Docs/Android/android-03-ar-passthrough.png";
                if (File.Exists(feedPath))
                {
                    feed = new Texture2D(2, 2);
                    feed.LoadImage(File.ReadAllBytes(feedPath));
                    c.Orientation.TestFeed = feed;
                }
                c.EnterAR();
                yield return new WaitForSecondsRealtime(1.2f);
                c.SetPitch(0f);
                yield return new WaitForSecondsRealtime(3.6f); // let the start toast expire so the guide is visible
                yield return ShotUI("15-ar-guide");
                CallUI("SetCatalog", false);
                setHidden?.Invoke(null, new object[] { root.Q("menu"), false });
                yield return new WaitForSecondsRealtime(.5f);
                yield return ShotUI("16-menu-ar");
                setHidden?.Invoke(null, new object[] { root.Q("menu"), true });
                c.PinPortal();
                yield return new WaitForSecondsRealtime(.6f);
                yield return ShotUI("17-penempatan");
                c.ConfirmPlacement();
                yield return new WaitForSecondsRealtime(.6f);
                yield return ShotUI("18-ar-terpasang");
            }
            finally
            {
                c.Enter3D();
                c.Orientation.TestFeed = null;
                if (feed) Object.Destroy(feed);
                c.Exposure.Configure(auto, manual);
                c.UI.TestDensity = 0;
                size.SetValue(game, original);
                Application.runInBackground = background;
            }
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace AstroSpace
{
    [DisallowMultipleComponent]
    public sealed class AstroUI : MonoBehaviour
    {
        public UIDocument Document;

        private static readonly string[] ScaleNames = { "Tata Surya", "Bima Sakti", "Alam semesta" };
        private static readonly string[] CatalogTabs = { "tabSolar", "tabStar", "tabGalaxy" };
        private readonly Dictionary<string, Button> projected = new Dictionary<string, Button>();
        private readonly Dictionary<string, VisualElement> icons = new Dictionary<string, VisualElement>();
        private readonly Dictionary<string, string> iconGlyphs = new Dictionary<string, string>();
        private readonly Dictionary<string, Label> buttonCopy = new Dictionary<string, Label>();
        private readonly List<Rect> placedLabels = new List<Rect>();
        private AstroController controller;
        private bool bindingsInstalled;
        private IVisualElementScheduledItem initializeRetry;
        private VisualElement root, home, viewport, labels, info, catalog, menu, guide, toast, preview, sheet;
        private ScrollView homeScroll, catalogList, inspector;
        private Slider zoomSlider, pitchSlider;
        private Texture shownPreview;
        private CelestialBody presented;
        private bool homeShown, homeArPending, dark, creditsOpen, soundEnabled, compact, layoutReady, expanded, catalogOpen;
        private int catalogGroup, pointer = -1, lastScale = -1, lastPitch = int.MinValue;
        private float uiScale = 1f, toastUntil, dragDistance;
        private Vector2 lastPointer;
        private int second = -1;
        private Vector2 other, lastTapPosition;
        private float pinchDistance, pinchZoom, lastTap = -1;
        private bool pinched;
        private readonly Dictionary<string, VisualElement> controls = new();
#if UNITY_EDITOR
        public float TestDensity { get; set; }
#endif
        private Rect lastSafeArea;
        private Vector2Int lastLayoutSize;
        private IVisualElementScheduledItem homeHide, catalogHide, infoHide;

        public void Initialize(AstroController value)
        {
            controller = value;
            if (!controller) return;
            if (!Document) Document = GetComponent<UIDocument>();
            if (!Document)
            {
                Debug.LogError("AstroUI memerlukan UIDocument dengan AstroPanel dan AstroUI.uxml.", this);
                return;
            }
            if (!Document.panelSettings || !Document.visualTreeAsset)
            {
                Debug.LogError("AstroUI memerlukan UIDocument dengan AstroPanel dan AstroUI.uxml.", this);
                return;
            }

            var documentRoot = Document.rootVisualElement;
            var visualTree = documentRoot?.Q("root");
            if (documentRoot != null && documentRoot.childCount == 0) visualTree = null;
            if (visualTree == null)
            {
                if (documentRoot != null && initializeRetry == null)
                    initializeRetry = documentRoot.schedule.Execute(() =>
                    {
                        initializeRetry = null;
                        if (Document.rootVisualElement?.Q("root") != null) Initialize(controller);
                        else Debug.LogError("AstroUI.uxml tidak menghasilkan hierarki UI. Periksa hasil impor aset.", this);
                    }).StartingIn(0);
                return;
            }
            if (bindingsInstalled && visualTree == root) return;
            initializeRetry?.Pause();
            initializeRetry = null;
            bindingsInstalled = false;
            root = visualTree;
            controls.Clear();
            icons.Clear(); iconGlyphs.Clear(); buttonCopy.Clear(); projected.Clear(); presented = null;
            home = Q("home"); viewport = Q("viewport"); labels = Q("labels"); info = Q("infoCard");
            catalog = Q("catalog"); menu = Q("menu"); guide = Q("guide"); toast = Q("toast"); preview = Q("preview");
            sheet = Q("bottomSheet"); homeScroll = root.Q<ScrollView>("home"); catalogList = root.Q<ScrollView>("catalogList"); inspector = root.Q<ScrollView>("inspectorBody");
            zoomSlider = root.Q<Slider>("zoomSlider"); pitchSlider = root.Q<Slider>("pitchSlider");
            if (home == null || viewport == null || labels == null || info == null || catalog == null || menu == null ||
                guide == null || toast == null || preview == null || sheet == null || homeScroll == null || catalogList == null || inspector == null ||
                zoomSlider == null || pitchSlider == null)
            {
                root = null;
                Debug.LogError("AstroUI.uxml tidak memuat semua panel dan kontrol yang diperlukan.", this);
                return;
            }
            dark = PlayerPrefs.GetInt("AstroSpace.DarkTheme", 0) != 0;
            soundEnabled = controller.SoundEnabled;
            shownPreview = null;
            layoutReady = false;
            expanded = false;
            homeArPending = false;

            Decorate("homeTheme", "moon"); Decorate("explorerTheme", "moon", "Ganti tema");
            Decorate("homeButton", "orbit", "Astro Space"); Decorate("arButton", "camera", "Kamera AR");
            Decorate("catalogButton", "compass", "Katalog"); Decorate("menuButton", "more-vertical");
            Decorate("zoomIn", "zoom-in"); Decorate("zoomOut", "zoom-out"); Decorate("fullscreen", "maximize"); Decorate("reset", "rotate-ccw");
            Decorate("collapseInfo", "chevron-down"); Decorate("closeInfo", "x"); Decorate("closeCatalog", "x"); Decorate("approach", "crosshair", "Lihat Utuh");
            Decorate("toggleOrbits", "orbit");
            Decorate("sky", "camera", "AR Langit");
            Decorate("surface", "pin", "AR Permukaan");
            Decorate("play", "pause"); Decorate("toggleLabels", "tag"); Decorate("expandSheet", "chevron-down");
            Decorate("sound", soundEnabled ? "volume-2" : "volume-x", "Suara"); Decorate("pin", "pin", "Tempel di sini"); Decorate("zenith", "arrow-up-to-line", "Atas 90°");
            Decorate("guideZenith", "arrow-up"); Decorate("guidePin", "pin");
            ApplyTheme();

            Bind("enter3d", () => controller.Enter3D());
            Bind("homeSurface", controller.EnterSurface);
            Bind("surface", () => { SetHidden(menu, true); controller.EnterSurface(); });
            Bind("sky", () => { SetHidden(menu, true); controller.EnterAR(); });
            Bind("confirm", controller.ConfirmPlacement);
            Bind("cancel", controller.CancelPlacement);
            Bind("toggleOrbits", controller.ToggleOrbits);
            var auto = root.Q<Toggle>("autoDim");
            var dim = root.Q<Slider>("dim");
            auto.SetValueWithoutNotify(controller.Exposure.Automatic);
            dim.SetValueWithoutNotify(controller.Exposure.Manual * 100);
            dim.SetEnabled(!auto.value);
            auto.RegisterValueChangedCallback(e =>
            {
                controller.Exposure.Configure(e.newValue, dim.value / 100);
                dim.SetEnabled(!e.newValue);
            });
            dim.RegisterValueChangedCallback(e => controller.Exposure.Configure(auto.value, e.newValue / 100));
            Bind("homeAr", () =>
            {
                if (homeArPending) return;
                homeArPending = true;
                SetText("homeStatus", "Meminta izin kamera…");
                SetHidden(Q("homeStatus"), false);
                controller.EnterAR();
            });
            Bind("homeButton", () => controller.GoHome());
            Bind("arButton", () =>
            {
                if (controller.Home)
                {
                    homeArPending = true;
                    SetText("homeStatus", "Meminta izin kamera…");
                    SetHidden(Q("homeStatus"), false);
                    controller.EnterAR();
                }
                else controller.ToggleAR();
            });
            Bind("homeTheme", ToggleTheme); Bind("explorerTheme", () => { ToggleTheme(); SetHidden(menu, true); });
            Bind("creditsToggle", () =>
            {
                creditsOpen = !creditsOpen;
                SetHidden(Q("creditsBody"), !creditsOpen);
                root.Q<Button>("creditsToggle").text = creditsOpen ? "▾ Kredit visual" : "▸ Kredit visual";
            });
            Bind("scopeLink", () => Application.OpenURL("https://www.solarsystemscope.com/textures/"));
            Bind("licenseLink", () => Application.OpenURL("https://creativecommons.org/licenses/by/4.0/"));
            Bind("catalogButton", () => SetCatalog(!catalogOpen)); Bind("closeCatalog", () => SetCatalog(false));
            Bind("menuButton", () => { bool open = menu.ClassListContains("hidden"); SetCatalog(false); SetHidden(menu, !open); });
            Bind("zoomIn", () => controller.SetZoom(controller.Zoom - 5f)); Bind("zoomOut", () => controller.SetZoom(controller.Zoom + 5f));
            Bind("fullscreen", () => Screen.fullScreen = !Screen.fullScreen);
            Bind("reset", () => controller.ResetView());
            Bind("play", () => controller.TogglePlaying());
            Bind("toggleLabels", () => controller.ToggleLabels());
            Bind("sound", () =>
            {
                controller.ToggleSound();
                ShowToast(controller.SoundEnabled ? "Audio aktif" : "Audio dimatikan");
                SetHidden(menu, true);
            });
            Bind("pin", () => { controller.PinPortal(); SetHidden(menu, true); });
            Bind("zenith", () => { controller.Zenith(); SetHidden(menu, true); });
            Bind("guidePin", () => controller.PinPortal()); Bind("guideZenith", () => controller.PointUp());
            Bind("expandSheet", () => SetSheet(!expanded));
            Bind("collapseInfo", () => SetInspectorCollapsed(!inspector.ClassListContains("hidden")));
            Bind("closeInfo", () => controller.ResetView()); Bind("return", () => controller.ResetView());
            Bind("approach", controller.Fit);
            Bind("scale0", () => controller.SetScale(0)); Bind("scale1", () => controller.SetScale(1)); Bind("scale2", () => controller.SetScale(2));
            Bind("tabSolar", () => SetCatalogGroup(0)); Bind("tabStar", () => SetCatalogGroup(1)); Bind("tabGalaxy", () => SetCatalogGroup(2));
            zoomSlider.RegisterValueChangedCallback(e => controller.SetZoom(e.newValue));
            pitchSlider.RegisterValueChangedCallback(e => controller.SetPitch(e.newValue));
            root.RegisterCallback<GeometryChangedEvent>(_ => Layout());
            preview.RegisterCallback<GeometryChangedEvent>(e => ResizePreview(e.newRect));
            viewport.RegisterCallback<PointerDownEvent>(OnPointerDown);
            viewport.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            viewport.RegisterCallback<PointerUpEvent>(OnPointerUp);
            viewport.RegisterCallback<WheelEvent>(e =>
            {
                if (e.target == viewport && !catalogOpen && menu.ClassListContains("hidden"))
                    controller.SetZoom(controller.Zoom + Mathf.Sign(e.delta.y) * 5);
            });
            viewport.RegisterCallback<PointerCaptureOutEvent>(e => { if (IsHeld(e.pointerId)) EndDrag(); });
            viewport.RegisterCallback<PointerCancelEvent>(e => { if (IsHeld(e.pointerId)) EndDrag(); });
            root.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Escape || homeShown) return;
                if (catalogOpen) SetCatalog(false);
                else if (!menu.ClassListContains("hidden")) SetHidden(menu, true);
                else if (controller.Selected != null) controller.ResetView();
            });
            bindingsInstalled = true;
            if (controller.Home) ShowHome(); else ShowExplorer();
        }

        private VisualElement Q(string name)
        {
            if (!controls.TryGetValue(name, out var element)) controls[name] = element = root.Q(name);
            return element;
        }
        private void Bind(string name, Action action)
        {
            var button = root.Q<Button>(name);
            if (button == null) return;
            button.clicked += action;
        }
        private static void SetHidden(VisualElement element, bool hidden) => element?.EnableInClassList("hidden", hidden);

        private void Decorate(string name, string glyph, string copy = null)
        {
            var button = root.Q<Button>(name);
            if (button == null) return;
            button.Clear();
            var icon = new VisualElement { pickingMode = PickingMode.Ignore };
            icon.AddToClassList("glyph");
            button.Add(icon); icons[name] = icon;
            SetIcon(name, glyph);
            if (copy == null) return;
            var label = new Label(copy) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("button-copy"); button.Add(label); buttonCopy[name] = label;
        }

        private void SetIcon(string name, string glyph)
        {
            if (!icons.TryGetValue(name, out var icon) || icon == null) return;
            if (iconGlyphs.TryGetValue(name, out var current))
            {
                if (current == glyph) return;
                icon.RemoveFromClassList(current);
            }
            iconGlyphs[name] = glyph;
            icon.AddToClassList(glyph);
        }

        private void ToggleTheme()
        {
            dark = !dark;
            PlayerPrefs.SetInt("AstroSpace.DarkTheme", dark ? 1 : 0);
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            if (root == null) return;
            root.EnableInClassList("dark", dark);
            if (icons.ContainsKey("homeTheme")) SetIcon("homeTheme", dark ? "sun" : "moon");
            if (icons.ContainsKey("explorerTheme")) SetIcon("explorerTheme", dark ? "sun" : "moon");
        }

        private void ShowHome()
        {
            homeShown = true;
            homeArPending = false;
            toast.AddToClassList("off");
            toastUntil = 0;
            homeHide?.Pause();
            UpdatePreview();
            lastSafeArea = Rect.zero;
            Layout();
            SetHidden(viewport, true); SetHidden(home, false);
            home.RemoveFromClassList("home-exit");
            home.SetEnabled(true);
            SetHidden(Q("homeStatus"), true);
            SetHidden(menu, true); SetCatalog(false);
            controller.World?.SetPreviewVisible(true);
            EndDrag();
        }

        private void ShowExplorer()
        {
            bool cameFromHome = homeShown;
            homeShown = false;
            homeArPending = false;
            SetHidden(viewport, false);
            SetCatalogGroup(0);
            home.SetEnabled(false);
            home.AddToClassList("home-exit");
            homeHide?.Pause();
            homeHide = root.schedule.Execute(() => { SetHidden(home, true); controller.World?.SetPreviewVisible(false); }).StartingIn(cameFromHome ? 450 : 0);
            if (controller.IsAR) SetText("modeStatus", controller.Status);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0) return;
            if (evt.target != viewport || catalogOpen || !menu.ClassListContains("hidden"))
            {
                if (pointer >= 0) pinched = true;
                if (!menu.ClassListContains("hidden") && evt.target is VisualElement target && !menu.Contains(target) && !Q("menuButton").Contains(target)) SetHidden(menu, true);
                return;
            }
            if (pointer >= 0)
            {
                if (second >= 0 || pointer == evt.pointerId) return;
                second = evt.pointerId;
                other = evt.position;
                pinchDistance = Mathf.Max(1, Vector2.Distance(lastPointer, other));
                pinchZoom = controller.Zoom;
                pinched = true;
                lastTap = -1;
                viewport.CapturePointer(second);
                controller.Touch(true);
                return;
            }
            if (!evt.isPrimary) return;
            pinched = false;
            controller.Touch(true);
            pointer = evt.pointerId; dragDistance = 0f; lastPointer = evt.position;
            viewport.CapturePointer(pointer);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (!IsHeld(evt.pointerId)) return;
            if (pinched)
            {
                if (evt.pointerId == pointer) lastPointer = evt.position;
                else other = evt.position;
                if (second >= 0)
                    controller.SetZoom(pinchZoom - 32 * Mathf.Log(Mathf.Max(1, Vector2.Distance(lastPointer, other)) / pinchDistance, 2));
                return;
            }
            Vector2 delta = (Vector2)evt.position - lastPointer;
            lastPointer = evt.position;
            dragDistance += delta.magnitude;
            if (dragDistance >= 5f) controller.Drag(delta);
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (!IsHeld(evt.pointerId)) return;
            EndDrag();
            if (!pinched && dragDistance < 5f && viewport.layout.width > 0 && viewport.layout.height > 0)
            {
                Vector2 position = viewport.WorldToLocal((Vector2)evt.position);
                if (controller.Selected == null)
                    controller.Pick(new Vector2(position.x / viewport.layout.width * Screen.width, position.y / viewport.layout.height * Screen.height));
                else if (Time.unscaledTime - lastTap < .32f && Vector2.Distance(lastTapPosition, position) < 32)
                {
                    controller.Fit();
                    lastTap = -1;
                    return;
                }
                lastTapPosition = position;
                lastTap = Time.unscaledTime;
            }
        }

        bool IsHeld(int id) => id >= 0 && (id == pointer || id == second);

        private void EndDrag()
        {
            int captured = pointer, extra = second;
            pointer = second = -1;
            controller.Touch(false);
            if (captured >= 0 && viewport.HasPointerCapture(captured)) viewport.ReleasePointer(captured);
            if (extra >= 0 && viewport.HasPointerCapture(extra)) viewport.ReleasePointer(extra);
        }

        private void LateUpdate()
        {
            if (!controller) return;
            ApplyPanelScale();
            if (!Document || !bindingsInstalled || root == null || root.parent != Document.rootVisualElement)
            {
                Initialize(controller);
                if (root == null || !bindingsInstalled) return;
            }
            if (!layoutReady || Screen.safeArea != lastSafeArea || LayoutSize() != lastLayoutSize) Layout();
            if (controller.Home != homeShown)
            {
                if (controller.Home) ShowHome(); else ShowExplorer();
            }
            if (homeShown)
            {
                UpdatePreview();
                return;
            }
            UpdateHud();
            UpdateSelection();
            if (presented != null) UpdateFraming();
            UpdateProjectedLabels();
            if (toastUntil > 0 && Time.unscaledTime >= toastUntil) { toast.AddToClassList("off"); toastUntil = 0; }
        }

        // The panel works in logical (dp-like) pixels; compute the density once per frame
        // so phones render CSS-sized UI instead of raw 1080px desktop-scale pixels.
        private void ApplyPanelScale()
        {
            var panel = Document ? Document.panelSettings : null;
            if (!panel) return;
            if (panel.scaleMode != PanelScaleMode.ConstantPixelSize) panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            float dpi = Screen.dpi;
            float next = 1f;
#if UNITY_EDITOR
            if (TestDensity > 0) next = TestDensity;
#endif
            if (Application.isMobilePlatform)
            {
                next = dpi > 1f ? dpi / 160f : Mathf.Min(Screen.width, Screen.height) / 420f;
                next = Mathf.Clamp(next, 1f, 4f);
            }
            if (Mathf.Abs(panel.scale - next) > .001f)
            {
                panel.scale = next;
                if (Application.isMobilePlatform)
                    Debug.Log($"AstroUI density scale {next:0.##} (screen {Screen.width}x{Screen.height}, dpi {dpi:0}, logical {Screen.width / next:0}x{Screen.height / next:0})");
            }
            uiScale = next;
        }

        private void ResizePreview(Rect rect)
        {
            if ((int)rect.width > 0 && (int)rect.height > 0)
            {
                float width = Mathf.Min(rect.width * uiScale, 1280f);
                controller.World?.ResizePreview(Mathf.RoundToInt(width), Mathf.Max(1, Mathf.RoundToInt(width * rect.height / rect.width)));
            }
            if (controller.Preview != shownPreview) UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (controller.Preview != shownPreview)
            {
                shownPreview = controller.Preview;
                if (shownPreview is RenderTexture renderTexture) preview.style.backgroundImage = Background.FromRenderTexture(renderTexture);
                else if (shownPreview is Texture2D texture) preview.style.backgroundImage = new StyleBackground(texture);
                else preview.style.backgroundImage = StyleKeyword.None;
            }
        }

        private void UpdateHud()
        {
            bool ar = controller.IsAR;
            soundEnabled = controller.SoundEnabled;
            SetIcon("sound", soundEnabled ? "volume-2" : "volume-x");
            Q("sound").EnableInClassList("is-on", soundEnabled);
            SetText("modeStatus", controller.Status);
            SetHidden(Q("statusDetail"), controller.Selected != null || ar);
            Q("arButton").EnableInClassList("is-on", ar);
            buttonCopy["arButton"].text = ar ? "Mode Simulasi" : "Kamera AR";
            SetHidden(Q("pitchRow"), controller.GyroActive || controller.Surface);
            bool placing = controller.Placing, inspecting = controller.Selected != null;
            SetHidden(sheet, inspecting || placing);
            SetHidden(Q("placement"), !placing);
            SetHidden(Q("reticle"), !placing);
            SetHidden(Q("zoomControls"), placing);
            SetHidden(Q("fullscreen"), inspecting);
            SetHidden(Q("reset"), inspecting);
            SetHidden(Q("autoDim"), !ar);
            SetHidden(Q("dim"), !ar);
            Q("catalogButton").SetEnabled(!placing);
            buttonCopy["pin"].text = controller.Surface ? "Pindah posisi" : "Tempel di sini";
            buttonCopy["zenith"].text = controller.Surface ? "Reset permukaan" : "Atas 90°";
            if (placing)
            {
                bool ready = controller.CanPlace;
                Q("confirm").SetEnabled(ready);
                Q("reticle").EnableInClassList("ready", ready);
                SetText("placementHint", controller.Surface ?
                    (ready ? "Permukaan terdeteksi · Konfirmasi posisi" : "Gerakkan HP perlahan ke arah meja atau lantai") :
                    (ready ? "Arahkan portal, lalu konfirmasi" : "Tahan HP hingga orientasi stabil"));
            }
            Q("play").EnableInClassList("is-on", controller.Playing);
            Q("toggleLabels").EnableInClassList("is-on", controller.ShowsLabels);
            Q("toggleOrbits").EnableInClassList("is-on", controller.ShowsOrbits);
            SetIcon("play", controller.Playing ? "pause" : "play");
            SetIcon("fullscreen", Screen.fullScreen ? "minimize" : "maximize");
            SetHidden(guide, controller.LookingAtPortal);
            if (!controller.LookingAtPortal)
            {
                SetHidden(Q("guideZenith"), controller.GyroActive || controller.Surface);
                Q("direction").style.rotate = new Rotate(new Angle(controller.Direction));
            }
            if (!Mathf.Approximately(zoomSlider.value, controller.Zoom)) zoomSlider.SetValueWithoutNotify(controller.Zoom);
            int pitch = Mathf.RoundToInt(controller.Pitch);
            if (!pitchSlider.HasPointerCapture(PointerId.mousePointerId) && Mathf.Abs(pitchSlider.value - pitch) > .5f && !pitchSlider.Contains(root.focusController?.focusedElement as VisualElement))
                pitchSlider.SetValueWithoutNotify(pitch);
            int scale = controller.Zoom > 68 ? 2 : controller.Zoom > 38 ? 1 : 0;
            if (lastScale != scale)
            {
                for (int i = 0; i < 3; i++) Q("scale" + i).EnableInClassList("active", scale == i);
                SetText("zoomReadout", scale == 2 ? "Antar Galaksi" : ScaleNames[scale]);
            }
            if (lastPitch != pitch || lastScale != scale)
            {
                string angle = (pitch >= 0 ? "+" : "") + pitch + "°";
                SetText("pitchReadout", angle);
                SetText("statusDetail", "· " + ScaleNames[scale] + (ar ? "" : " · " + angle));
            }
            lastScale = scale; lastPitch = pitch;
        }

        private void UpdateSelection()
        {
            var body = controller.Selected;
            if (presented == body) return;
            presented = body;
            if (body == null) { Animate(info, false, ref infoHide); return; }
            SetText("selectedName", body.Name); SetText("selectedCategory", body.Category); SetText("description", body.Description);
            Q("selectedDot").style.backgroundColor = body.Color;
            var grid = Q("metrics"); grid.Clear();
            int i = 0;
            foreach (string metric in body.Metrics ?? Array.Empty<string>())
            {
                var parts = metric.Split(new[] { ':', '=' }, 2);
                var slot = new VisualElement(); slot.AddToClassList("metric-slot");
                slot.EnableInClassList("second", i++ % 2 == 1);
                var box = new VisualElement(); box.AddToClassList("metric");
                box.Add(Text(parts.Length > 1 ? parts[0].Trim() : "Detail", "metric-label"));
                box.Add(Text(parts.Length > 1 ? parts[1].Trim() : metric, "metric-value"));
                slot.Add(box); grid.Add(slot);
            }
            inspector.scrollOffset = Vector2.zero;
            SetInspectorCollapsed(compact);
            Animate(info, true, ref infoHide);
        }

        private static Label Text(string text, string className)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            return label;
        }

        private static VisualElement Dot(Color color)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("label-dot"); dot.style.backgroundColor = color;
            return dot;
        }

        private void UpdateProjectedLabels()
        {
            bool hidden = presented != null || controller.Placing || !controller.ShowsLabels || catalogOpen;
            SetHidden(labels, hidden);
            if (hidden) return;
            var camera = controller.ViewCamera;
            var bodies = controller.World?.Bodies;
            if (!camera || bodies == null || labels.layout.width <= 0 || labels.layout.height <= 0) return;
            placedLabels.Clear();
            for (int i = 0; i < bodies.Count; i++)
            {
                var body = bodies[i];
                if (!body.Target.gameObject.activeInHierarchy) continue;
                var p = camera.WorldToViewportPoint(body.Target.position);
                if (p.z < camera.nearClipPlane) continue;
                var center = new Vector2(p.x * labels.layout.width, (1 - p.y) * labels.layout.height);
                placedLabels.Add(new Rect(center - Vector2.one * 6, Vector2.one * 12));
            }
            for (int i = 0; i < bodies.Count; i++) PlaceLabel(bodies[i], camera);
        }

        private void PlaceLabel(CelestialBody body, Camera camera)
        {
            if (!projected.TryGetValue(body.Id, out var button))
            {
                button = new Button(() => controller.Select(body)) { name = "label_" + body.Id, tooltip = body.Name };
                button.AddToClassList("projected-label");
                button.Add(Dot(body.Color)); button.Add(Text(body.Name, "label-name"));
                projected.Add(body.Id, button); labels.Add(button);
            }
            bool visible = body.Target && body.Target.gameObject.activeInHierarchy;
            if (visible)
            {
                var point = camera.WorldToViewportPoint(body.Target.position);
                float x = point.x * labels.layout.width, y = (1 - point.y) * labels.layout.height;
                float radius = body.Radius * controller.World.Content.lossyScale.x;
                float offset = Mathf.Abs(camera.projectionMatrix.m11) * labels.layout.height * .5f * radius / Mathf.Max(.01f, point.z);
                float shift = 21 + Mathf.Min(offset, body.Group == "galaxy" ? 45 : 90);
                float w = float.IsNaN(button.resolvedStyle.width) || button.resolvedStyle.width < 1 ? body.Name.Length * 7 + 24 : button.resolvedStyle.width;
                visible = false;
                for (int side = -1; side <= 1 && !visible; side += 2)
                {
                    var box = new Rect(x - w * .5f - 3, y + side * shift - 14, w + 6, 28);
                    if (point.z <= camera.nearClipPlane || box.xMin < 4 || box.xMax > labels.layout.width - 4 ||
                        box.yMin < Q("topbar").worldBound.yMax || box.yMax > sheet.layout.y || box.Overlaps(Q("zoomControls").worldBound)) continue;
                    visible = true;
                    foreach (var occupied in placedLabels) if (occupied.Overlaps(box)) { visible = false; break; }
                    if (!visible) continue;
                    button.style.left = x; button.style.top = box.center.y;
                    placedLabels.Add(box);
                }
            }
            SetHidden(button, !visible);
        }

        private void SetCatalogGroup(int group)
        {
            catalogGroup = group;
            for (int i = 0; i < CatalogTabs.Length; i++) Q(CatalogTabs[i]).EnableInClassList("active", i == group);
            catalogList.Clear();
            if (controller.World?.Bodies == null) return;
            string expected = catalogGroup == 0 ? "solar" : catalogGroup == 1 ? "star" : "galaxy";
            foreach (var body in controller.World.Bodies)
            {
                if (body == null || body.Group != expected) continue;
                var row = new Button(() => { controller.Select(body); SetCatalog(false); }); row.AddToClassList("catalog-row");
                var copy = new VisualElement { pickingMode = PickingMode.Ignore }; copy.AddToClassList("catalog-copy");
                copy.Add(Text(body.Name, "catalog-name")); copy.Add(Text(body.Category, "catalog-category"));
                row.Add(Dot(body.Color)); row.Add(copy); row.Add(Text("Dekati", "catalog-approach"));
                catalogList.Add(row);
            }
            catalogList.scrollOffset = Vector2.zero;
        }

        private void SetCatalog(bool open)
        {
            if (catalogOpen == open) return;
            catalogOpen = open;
            SetHidden(menu, true);
            Q("catalogButton").EnableInClassList("is-on", open);
            Animate(catalog, open, ref catalogHide);
        }

        private static void Animate(VisualElement element, bool show, ref IVisualElementScheduledItem pending)
        {
            pending?.Pause();
            element.SetEnabled(show);
            if (show)
            {
                bool wasHidden = element.ClassListContains("hidden");
                SetHidden(element, false);
                if (wasHidden) pending = element.schedule.Execute(() => element.RemoveFromClassList("off")).StartingIn(20);
                else element.RemoveFromClassList("off");
            }
            else
            {
                element.AddToClassList("off");
                pending = element.schedule.Execute(() => SetHidden(element, true)).StartingIn(200);
            }
        }

        private void SetInspectorCollapsed(bool collapsed)
        {
            SetHidden(inspector, collapsed);
            SetIcon("collapseInfo", collapsed ? "chevron-up" : "chevron-down");
            Q("collapseInfo").tooltip = collapsed ? "Bentangkan info" : "Ciutkan info";
        }

        private void SetSheet(bool open)
        {
            expanded = open;
            SetHidden(Q("advanced"), !expanded);
            SetIcon("expandSheet", expanded ? "chevron-down" : "chevron-up");
            LayoutPanels(root.layout.width, root.layout.height);
        }

        private Vector2Int LayoutSize() => new Vector2Int(Mathf.RoundToInt(root?.layout.width ?? 0), Mathf.RoundToInt(root?.layout.height ?? 0));

        private void Layout()
        {
            float width = root.layout.width, height = root.layout.height;
            if (!(width > 0 && height > 0)) return;
            lastLayoutSize = LayoutSize();
            bool nextCompact = width < 640;
            bool breakpointChanged = !layoutReady || nextCompact != compact;
            layoutReady = true; compact = nextCompact;
            root.EnableInClassList("compact-ui", compact);
            root.EnableInClassList("narrow-ui", width <= 480);
            var scroller = compact ? ScrollerVisibility.Hidden : ScrollerVisibility.Auto;
            homeScroll.verticalScrollerVisibility = scroller;
            catalogList.verticalScrollerVisibility = scroller;
            inspector.verticalScrollerVisibility = scroller;
            float titleSize = Mathf.Clamp(width * .07f, 26f, 32f);
            var title = home.Q(className: "home-title");
            title.style.fontSize = titleSize;
            title.style.minHeight = titleSize * 1.2f;
            var safe = lastSafeArea = Screen.safeArea;
            float sx = width / Mathf.Max(1, Screen.width), sy = height / Mathf.Max(1, Screen.height);
            float top = (Screen.height - safe.yMax) * sy, bottom = safe.yMin * sy;
            var topbar = Q("topbar"); topbar.style.paddingTop = 10 + top;
            var inner = home.Q(className: "home-inner");
            inner.style.paddingTop = 16 + top;
            inner.style.paddingLeft = 16 + safe.xMin * sx;
            inner.style.paddingRight = 16 + (Screen.width - safe.xMax) * sx;
            inner.style.paddingBottom = 24 + bottom;
            inner.style.minHeight = height;
            float previewHeight = width >= 1024 ? Mathf.Clamp(height * .52f, 320, 560) : Mathf.Clamp(height * .42f, 280, 420);
            if (compact) previewHeight = Mathf.Min(previewHeight, Mathf.Max(200f, (width - 32f - safe.xMin * sx - (Screen.width - safe.xMax) * sx) * .62f));
            preview.style.height = previewHeight;
            if (breakpointChanged) SetSheet(!compact && height >= 470);
            else LayoutPanels(width, height);

        }

        private void LayoutPanels(float width, float height)
        {
            if (!(width > 0 && height > 0)) return;
            float sy = height / Mathf.Max(1, Screen.height), sx = width / Mathf.Max(1, Screen.width);
            float top = (Screen.height - lastSafeArea.yMax) * sy, bottom = lastSafeArea.yMin * sy;
            float left = 12 + lastSafeArea.xMin * sx, right = 12 + (Screen.width - lastSafeArea.xMax) * sx;
            sheet.style.bottom = bottom + 12;
            sheet.style.width = Mathf.Min(640, Mathf.Max(200, width - left - right));
            Q("topbar").style.paddingLeft = left; Q("topbar").style.paddingRight = right;
            Q("zoomControls").style.right = right;
            info.style.left = left;
            info.style.width = compact ? width - left - right : Mathf.Min(340, width * .38f);
            info.style.bottom = bottom + 12;
            inspector.style.maxHeight = Mathf.Max(56, compact ? height * .31f : height - bottom - top - 238);
            Q("placement").style.bottom = bottom + 12;
            catalog.style.width = Mathf.Min(320, Mathf.Max(200, width - left - right));
            catalog.style.right = right; catalog.style.top = top + 64;
            catalog.style.bottom = bottom + (compact ? 148 : 96);
            menu.style.top = top + 73; menu.style.right = right;
            menu.style.maxHeight = height - top - bottom - 85;
            guide.style.top = top + 68; toast.style.top = top + 72;
        }

        private void UpdateFraming()
        {
            var safe = Screen.safeArea;
            var card = info.worldBound;
            float left = safe.xMin, bottom = safe.yMin;
            if (card.width > 0 && card.height > 0)
            {
                if (compact) bottom = Mathf.Max(bottom, Screen.height - card.yMin * uiScale);
                else left = Mathf.Max(left, card.xMax * uiScale);
            }
            float right = Mathf.Min(safe.xMax, Q("zoomControls").worldBound.xMin * uiScale);
            float top = Mathf.Min(safe.yMax, Screen.height - Q("topbar").worldBound.yMax * uiScale);
            if (right > left && top > bottom) controller.InspectionArea = Rect.MinMaxRect(left, bottom, right, top);
        }

        private void SetText(string name, string text)
        {
            var label = Q(name) as Label;
            if (label != null && label.text != text) label.text = text;
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            if (root == null) return;
            if (controller.Home)
            {
                SetText("homeStatus", !string.IsNullOrEmpty(controller.LandingMessage) ? controller.LandingMessage : message);
                SetHidden(Q("homeStatus"), false);
                homeArPending = false;
                return;
            }
            SetText("toastText", message);
            toast.RemoveFromClassList("off");
            toastUntil = Time.unscaledTime + duration;
        }
    }
}

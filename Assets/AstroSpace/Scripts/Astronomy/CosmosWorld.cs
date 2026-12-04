using System.Collections.Generic;
using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld : MonoBehaviour
    {
        private readonly List<CelestialBody> bodyList = new List<CelestialBody>(24);
        private readonly Dictionary<string, CelestialBody> bodiesById = new Dictionary<string, CelestialBody>();
        private readonly Dictionary<string, Record> recordMap = new Dictionary<string, Record>();
        private readonly List<Transform> movingBodies = new List<Transform>();
        private readonly List<Transform> orbitalHolders = new List<Transform>();
        private readonly List<Transform> spinningGlobes = new List<Transform>();
        private readonly List<float> orbitRates = new List<float>();
        private readonly List<float> spinRates = new List<float>();
        private readonly List<GameObject> orbits = new List<GameObject>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private MaterialPropertyBlock propertyBlock;
        private Transform solarGroup, milkyWayGroup, starGroup, galaxyGroup, asteroidBelt, skyDome, roomGroup, portalRing;
        private Transform sunTransform, moonPivot, milkyDisk, previewEarth, previewMoon;
        private const float PreviewDistance = 3.72f, PreviewFov = 37f;
        private Camera previewCamera;
        private RenderTexture previewTexture;
        private GameObject previewAnchor;
        private Transform previewRoot;
        private Mesh lowResolutionSphere, highResolutionSphere;
        private CelestialBody activeSelection;
        private bool initialized;
        private float cloudOffset, moonAngle = 1.9f;
        [SerializeField, HideInInspector] private SceneObjects sceneObjects;
        [System.Serializable] private sealed class SceneObjects
        {
            public Transform portal, content, solar, milkyWay, stars, galaxies, belt, sky, room, portalRing;
            public Mesh lowSphere, highSphere;
            public Transform sun, moon, disk;
            public Transform[] moving, holders, spinning;
            public float[] orbitSpeeds, spinSpeeds;
            public GameObject[] guides;
            public BodySceneReference[] bodies;
        }
        [System.Serializable] private struct BodySceneReference
        {
            public string id;
            public Transform target;
        }
        private const string ResourceRoot = "AstroSpace/";
        private static readonly float[] ZoomStops = {0,26,54,84,100};
        private static readonly float[] SpanStops = {0,49,108,198,275};
        public IReadOnlyList<CelestialBody> Bodies => bodyList;
        public Transform Portal { get; private set; }
        public Transform Content { get; private set; }
        public bool Playing { get; set; } = true;

        public void Initialize()
        {
            if (sceneObjects != null && sceneObjects.portal && sceneObjects.content)
            {
                RestoreSceneObjects();
                return;
            }
            if (initialized) return;
            var text = Resources.Load<TextAsset>(ResourceRoot + "Catalog");
            var data = text != null ? JsonUtility.FromJson<Catalog>(text.text) : null;
            if (data?.records == null || data.records.Length != 24)
            { Debug.LogError("CosmosWorld needs the original 24-record catalog. Run Tools/import_source.py.", this); return; }
            initialized = true;
            propertyBlock = new MaterialPropertyBlock();
            lowResolutionSphere = BuildSphere(32, 20); highResolutionSphere = BuildSphere(64, 40);
            foreach (var r in data.records) if (r.group == "solar" && r.id != "sun" && r.id != "moon") LoadMap(r.id + "_small");
            Portal = MakeChild(transform, "Portal"); Content = MakeChild(Portal, "Cosmos Content");
            solarGroup = MakeChild(Content, "Solar System"); milkyWayGroup = MakeChild(Content, "Milky Way");
            starGroup = MakeChild(Content, "Nearby Stars"); galaxyGroup = MakeChild(Content, "Other Galaxies");
            foreach (var r in data.records)
            {
                if (!ColorUtility.TryParseHtmlString(r.color, out var color)) color = Color.white;
                var body = new CelestialBody { Id = r.id, Name = r.name, Category = r.category, Description = r.desc, Group = r.group, Color = color,
                    Metrics = r.metrics ?? System.Array.Empty<string>(), Radius = r.group == "star" ? r.size * .55f : r.group == "galaxy" ? (r.id == "milkyway" ? 112 : 40 * r.scale) : r.radius, ApproachDistance = r.approachDist };
                bodyList.Add(body); bodiesById.Add(r.id, body); recordMap.Add(r.id, r);
            }
            BuildSolar(data.records); BuildDeepSky(data.records); BuildSky(); BuildRoom(); SetView(26, null, true, false);
        }

        public void SetView(float zoom, CelestialBody selected, bool guides, bool ar)
        {
            if (!initialized) Initialize();
            if (Content == null) return;
            var next = selected?.Group == "solar" ? selected : null;
            if (activeSelection != next) { SetDetail(activeSelection, false); SetDetail(next, true); activeSelection = next; }
            float z = Mathf.Clamp(zoom, 0, 100); bool overview = selected == null;
            Content.localScale = Vector3.one * (overview ? OverviewScale(z) : 1.45f * Mathf.Pow(.22f / 1.45f, z / 100f));
            Toggle(solarGroup, selected?.Group == "solar" || overview && z < 40); Toggle(asteroidBelt, overview && z < 40);
            Toggle(milkyWayGroup, selected?.Id == "milkyway" || overview && z > 38); Toggle(starGroup, selected?.Group == "star" || overview && z >= 39 && z < 69);
            Toggle(galaxyGroup, selected?.Group == "galaxy" && selected.Id != "milkyway" || overview && z > 66); Toggle(skyDome, !ar);
            Toggle(roomGroup, !ar && overview); Toggle(portalRing, overview && (!ar || z < 40));
            foreach (var line in orbits) Toggle(line.transform, guides && overview);
            var skyStars = transform.Find("Distant Sky Stars");
            if (skyStars) skyStars.gameObject.SetActive((!ar && overview && z < 69) || selected?.Group == "star");
            UpdateLighting();
        }

        public CelestialBody Pick(Ray ray)
        {
            if (Content == null) return null;
            Vector3 direction = ray.direction.normalized; float nearest = float.PositiveInfinity; CelestialBody picked = null;
            foreach (var body in bodyList)
            {
                if (!body.Target || !body.Target.gameObject.activeInHierarchy) continue;
                float radius = body.Radius * Content.lossyScale.x * (body.Group == "galaxy" ? .3f : 1f);
                Vector3 offset = body.Target.position - ray.origin; float along = Vector3.Dot(offset, direction);
                float disc = radius * radius - (offset.sqrMagnitude - along * along); if (disc < 0) continue;
                float hit = along - Mathf.Sqrt(disc); if (hit < 0) hit = along + Mathf.Sqrt(disc);
                if (hit >= 0 && hit < nearest) { nearest = hit; picked = body; }
            }
            return picked;
        }

        public Transform CreatePreview(Transform anchor)
        {
            Initialize(); if (anchor == null || !initialized) return null; if (previewRoot) return previewRoot;
            previewRoot = MakeChild(anchor, "Earth and Moon Preview"); previewEarth = CreateGlobe(previewRoot, "earth", 1, Color.white, true);
            // Reflect the Three.js Z axis and account for the sphere's UV origin.
            previewEarth.localRotation = Quaternion.AngleAxis(-.17f * Mathf.Rad2Deg, Vector3.forward)
                * Quaternion.AngleAxis(-.12f * Mathf.Rad2Deg, Vector3.right)
                * Quaternion.AngleAxis((Mathf.PI - 3f) * Mathf.Rad2Deg, Vector3.up);
            previewMoon = CreateGlobe(previewRoot, "moon", .125f, Color.white, true);
            previewMoon.localRotation = Quaternion.Euler(0, (Mathf.PI - 1.65f) * Mathf.Rad2Deg, 0);
            FramePreview(1);
            Vector3 light = anchor.TransformPoint(new Vector3(-7, 5, -6));
            AddAtmosphere(previewEarth, light, true);
            ApplyLight(previewEarth, light);
            ApplyLight(previewMoon, light);
            return previewRoot;
        }


        private void CreatePreviewSky()
        {
            var dome = MakeChild(previewAnchor.transform, "Landing Sky Dome");
            dome.localScale = Vector3.one * 800;
            dome.localRotation = Quaternion.Euler(.41f * Mathf.Rad2Deg, .7f * Mathf.Rad2Deg, -.77f * Mathf.Rad2Deg);
            var mesh = BuildSphere(32, 20);
            var material = MaterialFor("SkyboxPanorama");
            material.mainTexture = LoadMap("sky");
            material.SetColor("_Tint", new Color32(148, 156, 171, 255));
            AddMesh(dome, mesh, material, false);
            dome.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            BuildSkyStars(previewAnchor.transform);
        }

        public void FramePreview(float aspect)
        {
            if (!previewRoot || previewRoot != previewEarth?.parent || previewMoon == null) return;
            float halfWidth = aspect * PreviewDistance * Mathf.Tan(PreviewFov * .5f * Mathf.Deg2Rad);
            float heroScale = Mathf.Min(1, halfWidth * .79f);
            previewEarth.localScale = Vector3.one * heroScale;
            previewEarth.localPosition = new Vector3(-.16f * halfWidth, -.005f, 0);
            previewMoon.localPosition = new Vector3(halfWidth * .65f, .48f * heroScale, .6f);
        }

        public Texture GetPreviewTexture()
        {
            if (previewTexture) return previewTexture; if (!Application.isPlaying) return null; Initialize(); if (!initialized) return null;
            previewAnchor = new GameObject("Landing Preview Stage"); previewAnchor.transform.SetParent(transform, false); previewAnchor.transform.localPosition = Vector3.right * 6000;
            var root = CreatePreview(previewAnchor.transform); if (!root) return null;
            CreatePreviewSky();
            var cameraObject = MakeChild(previewAnchor.transform, "Landing Preview Camera");
            cameraObject.localPosition = Vector3.back * PreviewDistance;
            cameraObject.localRotation = Quaternion.identity;
            previewCamera = cameraObject.gameObject.AddComponent<Camera>(); previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(.014f, .021f, .037f, 1); previewCamera.fieldOfView = PreviewFov;
            previewCamera.nearClipPlane = .05f; previewCamera.farClipPlane = 2000; previewCamera.allowHDR = false;
            previewTexture = new RenderTexture(768, 432, 16, RenderTextureFormat.ARGB32) { name = "Astro Space Landing Preview", hideFlags = HideFlags.DontSave };
            previewCamera.targetTexture = previewTexture; FramePreview(768f / 432f); return previewTexture;
        }

        public void ResizePreview(int width, int height)
        {
            if (!previewTexture || !previewCamera || width <= 0 || height <= 0 ||
                (previewTexture.width == width && previewTexture.height == height)) return;
            previewCamera.targetTexture = null;
            previewTexture.Release();
            previewTexture.width = width;
            previewTexture.height = height;
            previewCamera.targetTexture = previewTexture;
            previewCamera.aspect = (float)width / height;
            FramePreview(previewCamera.aspect);
        }

        public void SetPreviewVisible(bool visible)
        {
            if (previewCamera) previewCamera.enabled = visible;
            if (previewAnchor && previewAnchor.activeSelf != visible) previewAnchor.SetActive(visible);
        }

        private void Update()
        {
            if (!initialized || !Playing || !Application.isPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, .075f); cloudOffset = Mathf.Repeat(cloudOffset + dt * .00075f, 1);
            for (int i = 0; i < movingBodies.Count; i++) { movingBodies[i].Rotate(Vector3.up, orbitRates[i] * dt * Mathf.Rad2Deg); orbitalHolders[i].localRotation = Quaternion.Euler(0, -movingBodies[i].localEulerAngles.y, 0); spinningGlobes[i].Rotate(Vector3.up, spinRates[i] * dt * Mathf.Rad2Deg); }
            if (sunTransform) sunTransform.Rotate(Vector3.up, .045f * dt * Mathf.Rad2Deg);
            moonAngle += .39f * dt; if (moonPivot) moonPivot.localRotation = Quaternion.Euler(0, moonAngle * Mathf.Rad2Deg, 5.16f);
            if (asteroidBelt) asteroidBelt.Rotate(Vector3.up, .017f * dt * Mathf.Rad2Deg);
            if (milkyDisk) milkyDisk.Rotate(Vector3.up, .011f * dt * Mathf.Rad2Deg);
            if (previewEarth) previewEarth.Rotate(Vector3.up, .024f * dt * Mathf.Rad2Deg);
        }

        private void SetDetail(CelestialBody body, bool high)
        {
            if (body == null || body.Id == "sun" || body.Id == "moon" || !body.Target) return;
            var filter = body.Target.GetComponent<MeshFilter>(); if (filter) filter.sharedMesh = high ? highResolutionSphere : lowResolutionSphere;
            var renderer = body.Target.GetComponent<MeshRenderer>();
            var texture = LoadMap(high || body.Id == "earth" ? body.Id : body.Id + "_small");
            if (renderer && texture)
            {
                var material = renderer.sharedMaterial;
                if (material && !ownedMaterials.Contains(material))
                {
                    var instance = new Material(material) { name = material.name + " Runtime" };
                    renderer.sharedMaterial = instance;
                    ownedMaterials.Add(instance);
                    material = instance;
                }
                if (material) material.mainTexture = texture;
            }
        }
        private void LateUpdate() { if (initialized) UpdateLighting(); }
        private void UpdateLighting() { foreach (var b in bodyList) if (b.Group == "solar" && b.Target && b.Target.gameObject.activeInHierarchy) ApplyLight(b.Target, Portal.position); }
        private void ApplyLight(Transform target, Vector3 position) { var renderer = target.GetComponent<MeshRenderer>(); if (!renderer) return; propertyBlock.Clear(); propertyBlock.SetVector("_Sun", new Vector4(position.x, position.y, position.z, 1)); propertyBlock.SetFloat("_CloudShift", cloudOffset); renderer.SetPropertyBlock(propertyBlock); }
        private float OverviewScale(float z) { var camera = Camera.main; float fov = camera ? camera.fieldOfView : 62, aspect = camera ? camera.aspect : (float)Screen.width / Mathf.Max(1, Screen.height); float half = 58 * Mathf.Tan(fov * Mathf.Deg2Rad * .5f) * Mathf.Min(1, aspect) * .94f; for (int i = 1; i < ZoomStops.Length; i++) if (z <= ZoomStops[i]) { float a = i == 1 ? 1.45f : half / SpanStops[i - 1], b = half / SpanStops[i]; return a * Mathf.Pow(b / a, Mathf.InverseLerp(ZoomStops[i - 1], ZoomStops[i], z)); } return half / 275; }
        private static Transform MakeChild(Transform parent, string name) { var child = new GameObject(name); child.hideFlags = parent.gameObject.hideFlags & HideFlags.DontSave; child.transform.SetParent(parent, false); child.layer = parent.gameObject.layer; return child.transform; }
        private static void Toggle(Transform t, bool state) { if (t && t.gameObject.activeSelf != state) t.gameObject.SetActive(state); }
        private static float Next(System.Random r) => (float)r.NextDouble();
        private static int Hash(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h; } }
        private Texture2D LoadMap(string key) => Resources.Load<Texture2D>(ResourceRoot + "Maps/" + key);
        private void Bind(string id, Transform t) { if (bodiesById.TryGetValue(id, out var b)) b.Target = t; }

#if UNITY_EDITOR
        public bool HasBakedScene => sceneObjects != null && sceneObjects.portal && sceneObjects.content;
        public int PersistGeneratedRoomAssets(System.Action<Object> persist)
        {
            int saved = 0;
            foreach (var mesh in ownedMeshes) { persist(mesh); saved++; }
            foreach (var material in ownedMaterials) { persist(material); saved++; }
            return saved;
        }

        public void BuildEditorScene(System.Action persistAssets)
        {
            if (Application.isPlaying || HasBakedScene) return;
            Initialize();
            if (!Content) throw new System.InvalidOperationException("Katalog Astro Space tidak dapat dimuat.");
            Portal.localPosition = Vector3.up * 58f;
            Toggle(skyDome, false);
            Toggle(portalRing, true);
            var skyStars = transform.Find("Distant Sky Stars");
            if (skyStars) Toggle(skyStars, false);
            if (roomGroup) Toggle(roomGroup, true);
            persistAssets();
            sceneObjects = new SceneObjects
            {
                portal = Portal, content = Content, solar = solarGroup, milkyWay = milkyWayGroup, stars = starGroup,
                galaxies = galaxyGroup, belt = asteroidBelt, sky = skyDome, room = roomGroup, portalRing = portalRing,
                lowSphere = lowResolutionSphere, highSphere = highResolutionSphere,
                sun = sunTransform, moon = moonPivot, disk = milkyDisk,
                moving = movingBodies.ToArray(), holders = orbitalHolders.ToArray(), spinning = spinningGlobes.ToArray(),
                orbitSpeeds = orbitRates.ToArray(), spinSpeeds = spinRates.ToArray(), guides = orbits.ToArray(),
                bodies = bodyList.ConvertAll(body => new BodySceneReference { id = body.Id, target = body.Target }).ToArray()
            };
            ownedMeshes.Clear();
            ownedMaterials.Clear();
        }

        public bool UpgradeEditorRoom(System.Action<Object> persist)
        {
            if (Application.isPlaying || !HasBakedScene || !sceneObjects.room || sceneObjects.room.Find("Cube Interior")) return false;
            BuildRoomInterior(sceneObjects.room);
            PersistGeneratedRoomAssets(persist);
            ownedMeshes.Clear();
            ownedMaterials.Clear();
            Toggle(sceneObjects.room.Find("Room Wireframe"), false);
            Toggle(sceneObjects.room, true);
            Toggle(sceneObjects.portalRing, true);
            sceneObjects.portal.localPosition = sceneObjects.portalRing.localPosition;
            return true;
        }

        public Transform FrameTarget => HasBakedScene ? sceneObjects.content : null;
#endif

        private void RestoreSceneObjects()
        {
            if (initialized && bodyList.Count > 0) return;
            var saved = sceneObjects;
            propertyBlock = new MaterialPropertyBlock();
            Portal = saved.portal; Content = saved.content; solarGroup = saved.solar; milkyWayGroup = saved.milkyWay;
            starGroup = saved.stars; galaxyGroup = saved.galaxies; asteroidBelt = saved.belt; skyDome = saved.sky;
            roomGroup = saved.room; portalRing = saved.portalRing; initialized = true;
            lowResolutionSphere = saved.lowSphere; highResolutionSphere = saved.highSphere;
            sunTransform = saved.sun; moonPivot = saved.moon; milkyDisk = saved.disk;
            movingBodies.Clear(); if (saved.moving != null) movingBodies.AddRange(saved.moving);
            orbitalHolders.Clear(); if (saved.holders != null) orbitalHolders.AddRange(saved.holders);
            spinningGlobes.Clear(); if (saved.spinning != null) spinningGlobes.AddRange(saved.spinning);
            orbitRates.Clear(); if (saved.orbitSpeeds != null) orbitRates.AddRange(saved.orbitSpeeds);
            spinRates.Clear(); if (saved.spinSpeeds != null) spinRates.AddRange(saved.spinSpeeds);
            orbits.Clear(); if (saved.guides != null) orbits.AddRange(saved.guides);
            ownedMeshes.Clear(); ownedMaterials.Clear();
            RebuildCatalogBindings();
        }

        private void RebuildCatalogBindings()
        {
            bodyList.Clear(); bodiesById.Clear(); recordMap.Clear();
            var text = Resources.Load<TextAsset>(ResourceRoot + "Catalog");
            var data = text != null ? JsonUtility.FromJson<Catalog>(text.text) : null;
            if (data?.records == null) return;
            foreach (var r in data.records)
            {
                if (!ColorUtility.TryParseHtmlString(r.color, out var color)) color = Color.white;
                var body = new CelestialBody { Id = r.id, Name = r.name, Category = r.category, Description = r.desc,
                    Group = r.group, Color = color, Metrics = r.metrics ?? System.Array.Empty<string>(),
                    Radius = r.group == "star" ? r.size * .55f : r.group == "galaxy" ? (r.id == "milkyway" ? 112 : 40 * r.scale) : r.radius,
                    ApproachDistance = r.approachDist };
                var bodyReference = sceneObjects.bodies == null ? default : System.Array.Find(sceneObjects.bodies, item => item.id == r.id);
                body.Target = bodyReference.target;
                bodyList.Add(body); bodiesById[r.id] = body; recordMap[r.id] = r;
            }
        }

#if UNITY_EDITOR
        public void RollbackEditorBake()
        {
            if (Application.isPlaying) return;
            foreach (var root in new[] { Portal, skyDome, roomGroup, portalRing, transform.Find("Distant Sky Stars") })
                if (root) DestroyImmediate(root.gameObject);
            foreach (var mesh in ownedMeshes)
                if (mesh && !UnityEditor.EditorUtility.IsPersistent(mesh)) DestroyImmediate(mesh);
            foreach (var material in ownedMaterials)
                if (material && !UnityEditor.EditorUtility.IsPersistent(material)) DestroyImmediate(material);
            ownedMeshes.Clear(); ownedMaterials.Clear();
            sceneObjects = null;
            bodyList.Clear(); bodiesById.Clear(); recordMap.Clear(); movingBodies.Clear(); orbitalHolders.Clear();
            spinningGlobes.Clear(); orbitRates.Clear(); spinRates.Clear(); orbits.Clear();
            Portal = Content = solarGroup = milkyWayGroup = starGroup = galaxyGroup = asteroidBelt = skyDome = roomGroup = portalRing = null;
            sunTransform = moonPivot = milkyDisk = previewEarth = null; propertyBlock = null; initialized = false;
        }
#endif
        private void OnDestroy()
        {
            if (previewCamera) previewCamera.targetTexture = null;
            if (previewTexture) { previewTexture.Release(); if (Application.isPlaying) Destroy(previewTexture); else DestroyImmediate(previewTexture); }
            if (previewRoot && !previewAnchor) { if (Application.isPlaying) Destroy(previewRoot.gameObject); else DestroyImmediate(previewRoot.gameObject); }
            ReleaseGeneratedAssets();
        }

        private void ReleaseGeneratedAssets()
        {
            foreach (var m in ownedMaterials) if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            foreach (var m in ownedMeshes) if (m) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            ownedMaterials.Clear();
            ownedMeshes.Clear();
        }
    }
}

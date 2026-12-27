using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld
    {
        Mesh detailSphere;
        readonly System.Collections.Generic.Dictionary<Mesh, float> fieldRadii = new();

        void ConfigureSun()
        {
            var sun = MaterialFor("Solar");
            sun.mainTexture = LoadMap("sun_small");
            sunTransform.GetComponent<MeshRenderer>().sharedMaterial = sun;
            var corona = sunTransform.Find("Corona");
            corona.localScale = Vector3.one * 2.84f;
            corona.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor("Corona");
        }

        // Use the same runtime geometry for serialized LineStrips and freshly generated guides.
        void ConfigureOrbits()
        {
            var regular = MaterialFor("Orbit");
            var earth = MaterialFor("Orbit");
            earth.SetFloat("_Earth", 1);
            foreach (var line in orbits)
            {
                var filter = line.GetComponent<MeshFilter>();
                float radius = filter.sharedMesh.bounds.extents.x;
                const int count = 192;
                var points = new Vector3[count * 2];
                var uv = new Vector2[points.Length];
                var indices = new int[count * 6];
                for (int i = 0; i < count; i++)
                {
                    float angle = i * (2 * Mathf.PI / count);
                    int j = 2 * i, k = 6 * i, next = (j + 2) % points.Length;
                    points[j] = points[j+1] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                    uv[j] = Vector2.left; uv[j+1] = Vector2.right;
                    indices[k] = j; indices[k+1] = j+1; indices[k+2] = next;
                    indices[k+3] = next; indices[k+4] = j+1; indices[k+5] = next+1;
                }
                var ribbon = new Mesh { name = "Orbit ribbon", vertices = points, uv = uv, triangles = indices };
                ownedMeshes.Add(ribbon);
                filter.sharedMesh = ribbon;
                line.GetComponent<MeshRenderer>().sharedMaterial =
                    Mathf.Abs(radius - recordMap["earth"].orbitRadius) < .01f ? earth : regular;
            }
        }

        internal Transform CopyVisual(CelestialBody body, Transform parent, out float radius)
        {
            bool galaxy = body.Group == "galaxy";
            bool axis = body.Group == "solar" && body.Id != "sun" && body.Id != "moon";
            var source = axis || galaxy ? body.Target.parent : body.Target;
            var copy = Instantiate(source, parent, false);
            copy.localPosition = Vector3.zero;
            copy.gameObject.SetActive(true);
            if (galaxy) copy.localRotation = Quaternion.identity;
            foreach (var collider in copy.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
            var guide = copy.Find("Galactic Orbit Guide");
            if (guide) guide.gameObject.SetActive(false);
            radius = body.Radius;
            if (galaxy)
            {
                var field = copy.Find("Star Field").GetComponent<MeshFilter>().sharedMesh;
                // Include the sparse outer stars, even for the irregular LMC.
                if (fieldRadii.TryGetValue(field, out var cached)) radius = cached;
                else if (field.isReadable)
                {
                    var vertices = field.vertices;
                    for (int i = 0; i < vertices.Length; i += 4)
                        radius = Mathf.Max(radius, vertices[i].magnitude);
                    fieldRadii.Add(field, radius);
                }
                return copy;
            }
            var globe = axis ? copy.Find(body.Target.name) : copy;
            if (!detailSphere) detailSphere = BuildSphere(128, 80);
            globe.GetComponent<MeshFilter>().sharedMesh = detailSphere;
            var rings = copy.Find("Rings");
            if (rings) radius = rings.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x;
            var glow = globe.Find("Corona");
            if (glow)
            {
                if (body.Group == "star") glow.localScale = Vector3.one * 2.8f;
                radius *= glow.localScale.x * .5f;
                propertyBlock.Clear();
                propertyBlock.SetFloat("_Detail", 1);
                glow.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            }
            var atmosphere = globe.Find("Atmosphere");
            Vector3 light = new Vector3(-6, 4, -7);
            if (atmosphere)
            {
                radius *= 1.024f;
                atmosphere.localScale = Vector3.one * 1.024f;
                atmosphere.GetComponent<MeshFilter>().sharedMesh = detailSphere;
                propertyBlock.Clear();
                propertyBlock.SetVector("_AtmosphereLight", light);
                propertyBlock.SetColor("_Color", new Color(.24f,.6f,.95f,1));
                atmosphere.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            }
            propertyBlock.Clear();
            propertyBlock.SetTexture("_MainTex", LoadMap(body.Group == "star" ? "sun" : body.Id));
            propertyBlock.SetFloat("_Detail", 1);
            propertyBlock.SetFloat("_Lunar", body.Id == "moon" ? 1 : 0);
            propertyBlock.SetVector("_Sun", light);
            propertyBlock.SetFloat("_CloudShift", cloudOffset);
            globe.GetComponent<MeshRenderer>().SetPropertyBlock(propertyBlock);
            return copy;
        }
    }
}

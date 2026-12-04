using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld
    {
        [System.Serializable] private sealed class Catalog { public Record[] records; }
        [System.Serializable] private sealed class Record
        {
            public string id, name, category, desc, group, color;
            public string[] metrics;
            public float radius, orbitRadius, orbitSpeed, approachDist, size, scale, spin, hex, axialTilt, flattening;
            public float[] pos, tilt, profile;
            public bool hasMoon, hasRings, hasThinRing;
        }


        private void BuildSolar(Record[] records)
        {
            int index = 0;
            foreach (var r in records)
            {
                if (r.group != "solar" || r.id == "moon") continue;
                float phase = index++ * 1.15f;
                if (r.id == "sun")
                {
                    sunTransform = CreateGlobe(solarGroup, r.id, r.radius, new Color(1f,.74f,.4f));
                    Bind(r.id, sunTransform);
                    AddGlow(sunTransform, new Color(1f,.51f,.14f,.34f), 2.5f);
                    continue;
                }
                var pivot = MakeChild(solarGroup, r.id + " Orbit");
                var holder = MakeChild(pivot, r.id + " Holder");
                var axis = MakeChild(holder, r.id + " Axis");
                pivot.localRotation = Quaternion.Euler(0f, phase * Mathf.Rad2Deg, 0f);
                holder.localRotation = Quaternion.Inverse(pivot.localRotation);
                holder.localPosition = Vector3.right * r.orbitRadius;
                axis.localRotation = Quaternion.Euler(0f, 0f, r.axialTilt);
                var globe = CreateGlobe(axis, r.id, r.radius, Color.white);
                var scale = globe.localScale;
                scale.y *= r.flattening > 0 ? r.flattening : 1f;
                globe.localScale = scale;
                Bind(r.id, globe);
                movingBodies.Add(pivot); orbitRates.Add(r.orbitSpeed * .14f); spinRates.Add(r.spin);
                orbitalHolders.Add(holder); spinningGlobes.Add(globe);
                DrawOrbit(solarGroup, r.orbitRadius, r.id == "earth" ? new Color(.56f,.68f,.72f,.4f) : new Color(.61f,.65f,.67f,.25f));
                if (r.hasRings || r.hasThinRing) MakeRing(axis,r.radius,r.hasRings);
                if (!r.hasMoon) continue;
                globe.localRotation = Quaternion.Euler(0f, 161.56f, 0f);
                AddAtmosphere(globe);
                var moonTilt = MakeChild(holder, "Moon Tilt");
                moonTilt.localRotation = Quaternion.Euler(0,0,5.16f);
                moonPivot = MakeChild(moonTilt, "Moon Orbit");
                moonPivot.localRotation = Quaternion.Euler(0,moonAngle*Mathf.Rad2Deg,0);
                var moon = recordMap["moon"];
                var moonTransform = CreateGlobe(moonPivot, moon.id, moon.radius, Color.white);
                moonTransform.localPosition = Vector3.right * moon.orbitRadius;
                Bind(moon.id, moonTransform);
            }
            BuildBelt();
        }

        private Transform CreateGlobe(Transform parent, string id, float radius, Color tint, bool detail = false)
        {
            var target = MakeChild(parent, id);
            target.localScale = Vector3.one * radius;
            var mat = MaterialFor("CosmosSurface");
            string key = recordMap[id].group == "star" ? "sun_small" : (detail || id == "earth" ? id : id + "_small");
            mat.mainTexture = LoadMap(key);
            mat.color = tint;
            mat.SetFloat("_Style", id == "earth" ? 1f : id == "sun" ? 2f : recordMap[id].group == "star" ? 3f : 0f);
            if (id == "earth") mat.SetTexture("_Layers", LoadMap("earth_layers"));
            AddMesh(target, detail ? highResolutionSphere : lowResolutionSphere, mat);
            return target;
        }

        private void AddAtmosphere(Transform earth, bool detail = false)
        {
            AddAtmosphere(earth, Vector3.zero, detail);
        }

        private void AddAtmosphere(Transform earth, Vector3 lightPosition, bool detail = false)
        {
            var shell = MakeChild(earth, "Atmosphere");
            shell.localScale = Vector3.one * (detail ? 1.023f : 1.045f);
            var mat = MaterialFor("CosmosEffects");
            mat.SetFloat("_Mode", 4f);
            mat.SetVector("_AtmosphereLight", lightPosition);
            mat.color = new Color(.24f,.60f,.95f,detail ? 1f : .42f);
            AddMesh(shell, detail ? highResolutionSphere : lowResolutionSphere, mat, false);
            shell.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void MakeRing(Transform parent, float radius, bool broad)
        {
            const int segments = 128;
            float inner = radius * (broad ? 1.13f : 1.53f), outer = radius * (broad ? 2.3f : 2.04f);
            var vertices = new Vector3[(segments + 1) * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[segments * 6];
            for (int i=0; i<=segments; i++)
            {
                float a = i * Mathf.PI * 2 / segments;
                Vector3 direction = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                int j = i * 2;
                vertices[j] = direction * inner; vertices[j+1] = direction * outer;
                uv[j] = new Vector2(0,.5f); uv[j+1] = new Vector2(1,.5f);
                if (i == segments) break;
                int k = i*6;
                triangles[k] = j; triangles[k+1] = j+1; triangles[k+2] = j+2;
                triangles[k+3] = j+1; triangles[k+4] = j+3; triangles[k+5] = j+2;
            }
            var mesh = new Mesh { name = "Radial Ring", vertices = vertices, uv = uv, triangles = triangles };
            var mat = MaterialFor("CosmosEffects");
            mat.SetFloat("_Mode", broad ? 1f : 2f);
            mat.color = broad ? new Color(1,1,1,.93f) : new Color(.56f,.72f,.78f,.36f);
            if (broad) mat.mainTexture = LoadMap("ring");
            AddMesh(MakeChild(parent,"Rings"),mesh,mat);
        }

        private void DrawOrbit(Transform parent, float radius, Color tint)
        {
            const int count = 144;
            var positions = new Vector3[count + 1];
            for (int i=0;i<=count;i++)
            {
                float a = i * Mathf.PI * 2 / count;
                positions[i] = new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);
            }
            var guide = DrawLines(parent, "Orbit Guide", positions, tint, MeshTopology.LineStrip);
            orbits.Add(guide.gameObject);
        }

        private void BuildBelt()
        {
            asteroidBelt = MakeChild(solarGroup,"Asteroid Belt");
            var random = new System.Random(53);
            const int count = 360;
            var verts = new Vector3[count * 6];
            var indices = new int[count * 24];
            Vector3[] shape = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            int[] faces = { 2,4,0, 2,1,4, 2,5,1, 2,0,5, 3,0,4, 3,4,1, 3,1,5, 3,5,0 };
            for (int i=0;i<count;i++)
            {
                float a = Next(random)*Mathf.PI*2, r=21.2f+(Next(random)+Next(random))*1.8f;
                Vector3 center = new Vector3(Mathf.Cos(a)*r,(Next(random)-.5f)*.92f,Mathf.Sin(a)*r);
                float size=.04f+.14f*Mathf.Pow(Next(random),3.2f);
                Quaternion rotation=Quaternion.Euler(Next(random)*360,Next(random)*360,Next(random)*360);
                for(int j=0;j<6;j++) verts[i*6+j]=center+rotation*shape[j]*size*(.65f+Next(random)*.65f);
                for(int j=0;j<24;j++) indices[i*24+j]=i*6+faces[j];
            }
            var mesh = new Mesh { name="Batched Asteroids", vertices=verts, triangles=indices };
            mesh.RecalculateNormals();
            var material = MaterialFor("CosmosEffects"); material.color = new Color(.46f,.43f,.4f,.85f);
            material.SetFloat("_Mode", 5f);
            AddMesh(asteroidBelt,mesh,material);
        }
    }
}

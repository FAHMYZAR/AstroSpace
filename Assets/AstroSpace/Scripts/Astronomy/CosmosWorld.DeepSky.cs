using System.Collections.Generic;
using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld
    {
        private void BuildDeepSky(Record[] records)
        {
            Color[] starColors={new Color(1,.55f,.58f),new Color(.72f,.88f,1),new Color(.85f,.94f,1),new Color(1,.93f,.57f),new Color(1,.37f,.2f),new Color(.38f,.65f,1)};
            int starIndex=0;
            foreach(var r in records)
            {
                if(r.group=="star")
                {
                    var star=CreateGlobe(starGroup,r.id,r.size*.55f,starColors[starIndex],true);starIndex++;
                    star.localPosition=new Vector3(r.pos[0],r.pos[1],r.pos[2]);Bind(r.id,star);AddGlow(star,starColors[starIndex-1],3.8f);
                }
                else if(r.group=="galaxy")BuildGalaxy(r);
            }
        }
        private void BuildGalaxy(Record r)
        {
            var parent=r.id=="milkyway"?milkyWayGroup:galaxyGroup;var root=MakeChild(parent,r.id);
            if(r.pos?.Length>=3)root.localPosition=new Vector3(r.pos[0],r.pos[1],r.pos[2]);
            if(r.id=="milkyway")root.localPosition+=Vector3.up*10f;
            if(r.tilt?.Length>=3)root.localRotation=Quaternion.Euler(r.tilt[0]*Mathf.Rad2Deg,r.tilt[1]*Mathf.Rad2Deg,r.tilt[2]*Mathf.Rad2Deg);
            float radius=r.id=="milkyway"?112:40*r.scale;
            var disk=MakeChild(root,"Galaxy Texture");disk.localRotation=Quaternion.Euler(-90,0,0);disk.localScale=Vector3.one*radius*2;
            var diskMat=MaterialFor("CosmosEffects");diskMat.mainTexture=LoadMap("gal_"+r.id);diskMat.SetFloat("_Mode",3);AddMesh(disk,Quad(),diskMat,false);
            if(r.id=="milkyway")milkyDisk=disk;
            BuildParticles(root,r,radius);
            var hit=MakeChild(root,"Hit Target");hit.localScale=Vector3.one*radius*.6f;hit.gameObject.AddComponent<SphereCollider>();Bind(r.id,hit);
            if(r.id=="milkyway")AddOrbit(root,59,new Color(.52f,.62f,.7f,.25f));
        }
        private void BuildParticles(Transform parent,Record r,float radius)
        {
            int count=r.id=="milkyway"?5600:1050;var random=new GalaxyRandom(r.id=="milkyway"?645:876+System.Array.IndexOf(new[]{"andromeda","triangulum","pinwheel","whirlpool","sombrero","m87","lmc"},r.id));var positions=new Vector3[count];var colors=new Color[count];float[] profile=r.profile;
            int arms=profile!=null&&profile.Length>0?Mathf.RoundToInt(profile[0]):2;float spin=profile!=null&&profile.Length>1?profile[1]:2.7f;float bulge=profile!=null&&profile.Length>2?profile[2]:.16f;
            for(int i=0;i<count;i++)
            {
                float radial=Mathf.Pow(Next(random),.83f),a=Next(random)*Mathf.PI*2,x,z,y;bool core=Next(random)<.2f||r.id=="m87";
                if(core){float h=Mathf.Pow(Next(random),1.8f)*(r.id=="m87"?1:bulge),cy=2*Next(random)-1,side=Mathf.Sqrt(1-cy*cy);x=h*side*Mathf.Cos(a);z=h*side*Mathf.Sin(a);y=h*cy*(r.id=="m87"?.78f:.49f);}
                else if(r.id=="lmc"){x=Bell(random)*.61f;z=Bell(random)*.29f+x*.17f;y=Bell(random)*.1f;}
                else {float phase=a;if(arms>0&&Next(random)<.78f)phase=2*Mathf.PI*(i%arms)/arms+spin*Mathf.Log(1+3.2f*radial)+Bell(random)*.32f;if(r.id=="sombrero"&&Next(random)<.45f)radial=.62f+Bell(random)*.11f;x=radial*Mathf.Cos(phase);z=radial*Mathf.Sin(phase);y=Bell(random)*(.019f+.064f*(1-radial));}
                positions[i]=new Vector3(radius*x,radius*y,radius*z);Color tint=core?new Color(1,.86f,.69f):Next(random)<.59f?new Color(.67f,.79f,1):new Color(.93f,.94f,1);float brightness=.45f+.55f*Next(random);colors[i]=tint*brightness;
            }
            var field=MakeChild(parent,"Star Field");var mat=MaterialFor("CosmosEffects");mat.SetFloat("_Mode",7);mat.SetFloat("_PointSize",1.75f);AddMesh(field,ParticleMesh(r.id+" stars", positions, colors),mat,false);
        }
        private void BuildSky()
        {
            skyDome=MakeChild(transform,"Equirectangular Sky");skyDome.localScale=Vector3.one*1600;var mat=MaterialFor("SkyboxPanorama");mat.mainTexture=LoadMap("sky");AddMesh(skyDome,BuildSphere(32,20),mat,false);skyDome.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;BuildSkyStars();
        }
        private void CreateRoomSurface(Transform parent,string name,Vector3 position,Vector3 scale,Color color)
        {
            var surface=MakeChild(parent,name);
            surface.localPosition=position;
            surface.localScale=scale;
            var material=MaterialFor("CosmosEffects");
            material.SetFloat("_Mode",0f);
            material.color=color;
            AddMesh(surface,BuildCube(name),material,false);
        }

        private void CreateRoomBeacon(Transform parent,string name,Vector3 position,Color color)
        {
            var beacon=MakeChild(parent,name);
            beacon.localPosition=position;
            beacon.localScale=Vector3.one*1.1f;
            var material=MaterialFor("CosmosEffects");
            material.SetFloat("_Mode",8f);
            material.color=color;
            AddMesh(beacon,Quad(),material,false);
        }

        private static Mesh BuildCube(string name)
        {
            var vertices=new Vector3[24];
            var normals=new Vector3[24];
            var uv=new Vector2[24];
            var triangles=new int[36];
            var faceNormals=new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down};
            var faceUps=new[]{Vector3.up,Vector3.up,Vector3.up,Vector3.up,Vector3.forward,Vector3.back};
            int index=0;
            for(int face=0;face<6;face++)
            {
                var normal=faceNormals[face];
                var up=faceUps[face];
                var right=Vector3.Cross(up,normal).normalized;
                var center=normal*.5f;
                var offset=face*4;
                vertices[offset]=center-right*.5f-up*.5f;
                vertices[offset+1]=center+right*.5f-up*.5f;
                vertices[offset+2]=center-right*.5f+up*.5f;
                vertices[offset+3]=center+right*.5f+up*.5f;
                for(int i=0;i<4;i++) normals[offset+i]=normal;
                uv[offset]=new Vector2(0,0);uv[offset+1]=new Vector2(1,0);
                uv[offset+2]=new Vector2(0,1);uv[offset+3]=new Vector2(1,1);
                triangles[index++]=offset;triangles[index++]=offset+2;triangles[index++]=offset+1;
                triangles[index++]=offset+1;triangles[index++]=offset+2;triangles[index++]=offset+3;
            }
            var mesh=new Mesh{name=name};
            mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;
            return mesh;
        }

        private void BuildRoom()
        {
            roomGroup=MakeChild(transform,"Simulation Room");
            BuildRoomInterior(roomGroup);
            portalRing=MakeChild(transform,"Ceiling Portal Guide");portalRing.localPosition=Vector3.up*58;var circle=new Vector3[97];for(int i=0;i<circle.Length;i++){float a=i*Mathf.PI*2/96;circle[i]=new Vector3(Mathf.Cos(a)*54,0,Mathf.Sin(a)*54);}DrawLines(portalRing,"Portal Boundary",circle,new Color(.16f,.58f,.78f,.3f),MeshTopology.LineStrip);
        }

        private void BuildRoomInterior(Transform parent)
        {
            var room = MakeChild(parent, "Cube Interior");
            const float halfWidth=70f, floor=-82f, ceiling=58f;
            Vector3[] corners={
                new Vector3(-halfWidth,floor,-halfWidth),new Vector3(halfWidth,floor,-halfWidth),
                new Vector3(halfWidth,floor,halfWidth),new Vector3(-halfWidth,floor,halfWidth),
                new Vector3(-halfWidth,ceiling,-halfWidth),new Vector3(halfWidth,ceiling,-halfWidth),
                new Vector3(halfWidth,ceiling,halfWidth),new Vector3(-halfWidth,ceiling,halfWidth)};
            int[,] edges={{0,1},{1,2},{2,3},{3,0},{4,5},{5,6},{6,7},{7,4},{0,4},{1,5},{2,6},{3,7}};
            var lines=new List<Vector3>();
            for(int i=0;i<12;i++){lines.Add(corners[edges[i,0]]);lines.Add(corners[edges[i,1]]);}
            DrawLines(room,"Room Cube Frame",lines.ToArray(),new Color(.22f,.53f,.65f,.55f),MeshTopology.Lines);
            CreateRoomSurface(room,"Room Floor",new Vector3(0,floor,0),new Vector3(140,.12f,140),new Color(.035f,.075f,.12f,.85f));
            var wallTint = new Color(.05f,.13f,.22f,.27f);
            var ceilingTint = new Color(.09f,.21f,.34f,.58f);
            const float wallCenter = (floor+ceiling)*.5f;
            foreach (int side in new[]{-1,1})
            {
                string suffix = side < 0 ? " -" : " +";
                CreateRoomSurface(room,"Wall Z"+suffix,new Vector3(0,wallCenter,side*halfWidth),new Vector3(140,140,.08f),wallTint);
                CreateRoomSurface(room,"Wall X"+suffix,new Vector3(side*halfWidth,wallCenter,0),new Vector3(.08f,140,140),wallTint);
                // Four ceiling panels leave a clear 108 × 108 opening for the circular portal.
                CreateRoomSurface(room,"Ceiling Z"+suffix,new Vector3(0,ceiling,side*62),new Vector3(140,.08f,16),ceilingTint);
                CreateRoomSurface(room,"Ceiling X"+suffix,new Vector3(side*62,ceiling,0),new Vector3(16,.08f,108),ceilingTint);
            }
            for (int i=0;i<4;i++)
                CreateRoomBeacon(room,"Floor Corner "+(i+1),corners[i],new Color(.42f,.87f,1f,.95f));
        }
        private void AddGlow(Transform parent,Color color,float size){var glow=MakeChild(parent,"Corona");glow.localScale=Vector3.one*size;var mat=MaterialFor("CosmosEffects");mat.SetFloat("_Mode",8);mat.color=color;glow.gameObject.AddComponent<MeshFilter>().sharedMesh=Quad();glow.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;}
        private void AddOrbit(Transform parent,float radius,Color color){var points=new Vector3[145];for(int i=0;i<points.Length;i++){float a=i*Mathf.PI*2/144;points[i]=new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius);}orbits.Add(DrawLines(parent,"Galactic Orbit Guide",points,color,MeshTopology.LineStrip).gameObject);}
        private sealed class GalaxyRandom{private uint state;public GalaxyRandom(int seed)=>state=(uint)seed;public float Next(){unchecked{state=state*1664525u+1013904223u;}return state/4294967296f;}}
        private static float Next(GalaxyRandom r)=>r.Next();
        private static float Bell(GalaxyRandom r)=>Next(r)+Next(r)+Next(r)-1.5f;
        private static Mesh Quad(){var m=new Mesh{name="Cosmos Quad",vertices=new[]{new Vector3(-.5f,-.5f,0),new Vector3(.5f,-.5f,0),new Vector3(-.5f,.5f,0),new Vector3(.5f,.5f,0)},uv=new[]{new Vector2(0,0),new Vector2(1,0),new Vector2(0,1),new Vector2(1,1)},triangles=new[]{0,2,1,2,3,1}};m.RecalculateNormals();return m;}
    }
}

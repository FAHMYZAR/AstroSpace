using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld
    {
        private Mesh BuildSphere(int lon,int lat)
        {
            int cols=lon+1;var vertices=new Vector3[(lat+1)*cols];var uv=new Vector2[vertices.Length];var triangles=new int[lat*lon*6];
            for(int y=0;y<=lat;y++)for(int x=0;x<=lon;x++){float u=(float)x/lon,v=(float)y/lat,p=v*Mathf.PI,a=u*Mathf.PI*2;int i=y*cols+x;vertices[i]=new Vector3(Mathf.Sin(p)*Mathf.Cos(a),Mathf.Cos(p),Mathf.Sin(p)*Mathf.Sin(a));uv[i]=new Vector2(u,1-v);}
            int k=0;for(int y=0;y<lat;y++)for(int x=0;x<lon;x++){int a=y*cols+x,b=a+cols;triangles[k++]=a;triangles[k++]=a+1;triangles[k++]=b;triangles[k++]=a+1;triangles[k++]=b+1;triangles[k++]=b;}
            var mesh=new Mesh{name="Cosmos Sphere"};mesh.vertices=vertices;mesh.uv=uv;mesh.normals=vertices;mesh.triangles=triangles;ownedMeshes.Add(mesh);return mesh;
        }
        private Mesh ParticleMesh(string name,Vector3[] positions,Color[] colors)
        {
            int count=positions.Length;var vertices=new Vector3[count*4];var uv=new Vector2[count*4];var color=new Color[count*4];var indices=new int[count*6];
            for(int i=0;i<count;i++){int v=i*4,k=i*6;vertices[v]=positions[i];vertices[v+1]=positions[i];vertices[v+2]=positions[i];vertices[v+3]=positions[i];uv[v]=new Vector2(0,0);uv[v+1]=new Vector2(1,0);uv[v+2]=new Vector2(0,1);uv[v+3]=new Vector2(1,1);for(int j=0;j<4;j++)color[v+j]=colors[i];indices[k]=v;indices[k+1]=v+2;indices[k+2]=v+1;indices[k+3]=v+1;indices[k+4]=v+2;indices[k+5]=v+3;}
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=vertices,uv=uv,colors=color,triangles=indices};ownedMeshes.Add(mesh);return mesh;
        }
        private Material MaterialFor(string shaderName)
        {var shader=Shader.Find("AstroSpace/"+shaderName)??Shader.Find("Unlit/Texture");var material=new Material(shader);ownedMaterials.Add(material);return material;}
        private void AddMesh(Transform target,Mesh mesh,Material material,bool collider=true)
        {
            if (mesh && mesh != lowResolutionSphere && mesh != highResolutionSphere && !ownedMeshes.Contains(mesh)) ownedMeshes.Add(mesh);
            target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;target.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(collider)target.gameObject.AddComponent<SphereCollider>();
        }
        private Transform DrawLines(Transform parent,string name,Vector3[] points,Color tint,MeshTopology topology)
        {
            var target=MakeChild(parent,name);var mesh=new Mesh{name=name,vertices=points};int[] indices=new int[points.Length];for(int i=0;i<indices.Length;i++)indices[i]=i;mesh.SetIndices(indices,topology,0);ownedMeshes.Add(mesh);
            var material=MaterialFor("CosmosEffects");material.SetFloat("_Mode",6);material.color=tint;AddMesh(target,mesh,material,false);return target;
        }
    }
}

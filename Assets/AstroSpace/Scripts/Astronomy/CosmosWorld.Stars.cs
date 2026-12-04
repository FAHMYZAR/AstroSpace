using UnityEngine;

namespace AstroSpace
{
    public sealed partial class CosmosWorld
    {
        private void BuildSkyStars(Transform parent = null)
        {
            const int count=1700;
            var positions=new Vector3[count];var colors=new Color[count];
            var random=new GalaxyRandom(88241);
            for(int i=0;i<count;i++)
            {
                float cy=2*Next(random)-1,angle=2*Mathf.PI*Next(random),side=Mathf.Sqrt(1-cy*cy);
                positions[i]=new Vector3(740*side*Mathf.Cos(angle),740*cy,740*side*Mathf.Sin(angle));
                float t=Next(random),v=.52f+Next(random)*.42f;
                colors[i]=new Color(v*(t>.8f?.88f:1f),v*(t<.15f?.85f:.94f),v*(t<.15f?.7f:1f),.92f);
            }
            var field=MakeChild(parent ? parent : transform,"Distant Sky Stars");
            var mat=MaterialFor("CosmosEffects");mat.SetFloat("_Mode",7);mat.SetFloat("_PointSize",6);AddMesh(field,ParticleMesh("Distant Sky Star Field", positions, colors),mat,false);
        }
    }
}

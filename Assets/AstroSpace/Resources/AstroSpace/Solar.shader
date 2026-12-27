Shader "AstroSpace/Solar"
{
 Properties { _MainTex("Photosphere",2D)="white"{} _Detail("Close up",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
  Pass
  {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float _Detail;
   CBUFFER_END
   struct V {float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 eye:TEXCOORD2;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
   {
    V o; o.pos=TransformObjectToHClip(p); o.uv=uv;
    o.n=TransformObjectToWorldNormal(n); o.eye=GetWorldSpaceViewDir(TransformObjectToWorld(p)); return o;
   }
   half sampleSurface(float2 uv) {return SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv).r;}
   half4 frag(V i):SV_Target
   {
    half mu=saturate(dot(normalize(i.n),normalize(i.eye)));
    half tex=sampleSurface(i.uv);
    half flux=tex;
    if(_Detail>.5)
    {
     float2 drift=float2(_Time.y*.0011,_Time.y*.0004);
     half cells=sampleSurface(i.uv*float2(4,4)+drift);
     half plasma=sampleSurface(i.uv*2-drift+cells*.004);
     flux+=.55*(cells-.82)+.38*(plasma-.82);
    }
    half spots=smoothstep(.39,.68,tex);
    half3 heat=lerp(half3(.83,.30,.045),half3(1,.91,.55),smoothstep(.47,1.07,flux));
    return half4(heat*(.60+.40*sqrt(mu))*(.38+.62*spots),1);
   }
   ENDHLSL
  }
 }
}

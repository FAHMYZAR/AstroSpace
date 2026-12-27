Shader "AstroSpace/Corona"
{
 Properties { _Detail("Close up",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
  Pass
  {
   Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Detail;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float2 xy:TEXCOORD0; };
   V vert(float3 p:POSITION)
   {
    V o;
    float3 c=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));
    float size=length(TransformObjectToWorldDir(float3(1,0,0),false));
    float radius=size/2.84;
    float perspective=rsqrt(max(.2,1-radius*radius/max(.000001,c.z*c.z)));
    o.pos=mul(UNITY_MATRIX_P,float4(c+float3(p.xy*size*perspective,0),1));
    o.xy=p.xy*2.84; return o;
   }
   half4 frag(V i):SV_Target
   {
    float d=max(0,length(i.xy)-1);
    clip(.42-d);
    half glow=.59*exp(-d*24)+.23*exp(-d*7);
    if(_Detail>.5)
    {
     float a=atan2(i.xy.y,i.xy.x);
     float streamer=sin(19*a+sin(42*a+_Time.y*.23)+_Time.y*.17);
     float arc=sin(11*a+sin(5*a)+_Time.y*.11);
     glow*=.91+.14*streamer+.06*sin(93*a);
     glow+=.42*smoothstep(.85,.99,arc)*exp(-abs(d-.09*(1-streamer*.5))*75);
    }
    return half4(1,.51,.12,glow*(1-smoothstep(.23,.42,d)));
   }
   ENDHLSL
  }
 }
}

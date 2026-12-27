Shader "AstroSpace/Orbit"
{
 Properties { _Earth("Earth emphasis",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
  Pass
  {
   Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Earth;
   CBUFFER_END
   struct V { float4 pos:SV_POSITION; float2 edge:TEXCOORD0; };
   V vert(float3 vertex:POSITION, float2 uv:TEXCOORD0)
   {
    V o;
    float4 p = TransformObjectToHClip(vertex);
    float4 t = mul(UNITY_MATRIX_MVP,float4(-vertex.z,0,vertex.x,0));
    float2 tangent = (t.xy*p.w - p.xy*t.w)*_ScaledScreenParams.xy;
    float2 normal = float2(-tangent.y,tangent.x)*rsqrt(max(dot(tangent,tangent),1e-12));
    float width = (.85+.14*_Earth)*clamp(min(_ScreenParams.x,_ScreenParams.y)/1080,.85,1.6);
    float offset = uv.x*(width+1.65);
    p.xy += normal*offset*2*p.w/_ScaledScreenParams.xy;
    o.pos = p; o.edge = float2(offset,width); return o;
   }
   half4 frag(V i):SV_Target
   {
    float d=abs(i.edge.x)-i.edge.y;
    float aa=clamp(fwidth(i.edge.x)*.53,.48,1);
    float core=1-smoothstep(-aa,aa,d);
    return half4(lerp(half3(.02,.055,.11),half3(.82,.92,1),core),
                 lerp(.41,.71+.08*_Earth,core)*(1-smoothstep(.9-aa,.9+aa,d)));
   }
   ENDHLSL
  }
 }
}

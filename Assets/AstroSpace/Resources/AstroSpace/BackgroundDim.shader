Shader "AstroSpace/BackgroundDim"
{
 Properties { _Dim("Dim",Float)=0 }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-499" }
  Pass
  {
   // After AR background + opaque bodies, before the other transparent effects.
   Cull Off ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Dim;
   CBUFFER_END
   float4 vert(float3 pos:POSITION):SV_POSITION {return float4(pos.xy*2,UNITY_RAW_FAR_CLIP_VALUE,1);}
   half4 frag():SV_Target {return half4(0,0,0,_Dim);}
   ENDHLSL
  }
 }
}

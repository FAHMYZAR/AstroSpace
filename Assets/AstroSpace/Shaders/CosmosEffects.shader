Shader "AstroSpace/CosmosEffects"
{
 Properties { _MainTex("Texture",2D)="white"{} _Color("Tint",Color)=(1,1,1,1) _Mode("Effect",Float)=0 _Radius("Galaxy threshold",Range(0,1))=.004 _PointSize("Particle size",Float)=2 _AtmosphereLight("Atmosphere light position",Vector)=(0,0,0,1) }
 SubShader
 {
  Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
  Cull Off ZWrite Off
  Pass
  {
   Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
   CBUFFER_START(UnityPerMaterial)
   float4 _MainTex_ST; float4 _Color; float _Mode; float _Radius; float _PointSize; float4 _AtmosphereLight;
   CBUFFER_END
   struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; float4 color:COLOR; };
   struct V { float4 positionHCS:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float fog:TEXCOORD1; float3 viewWS:TEXCOORD2; float3 normalWS:TEXCOORD3; };
   V vert(A i)
   {
    V o; VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);
    if(_Mode>6.5&&_Mode<7.5) p.positionCS.xy+=(i.uv*2-1)*(2*_PointSize*i.color.a)/_ScreenParams.xy*p.positionCS.w;
    if(_Mode>7.5&&_Mode<8.5){float3 center=TransformWorldToView(TransformObjectToWorld(float3(0,0,0)));float size=length(TransformObjectToWorldDir(float3(1,0,0),false));p.positionCS=mul(UNITY_MATRIX_P,float4(center+float3(i.positionOS.xy*size,0),1));}
    o.positionHCS=p.positionCS;o.uv=TRANSFORM_TEX(i.uv,_MainTex);o.color=i.color;o.fog=ComputeFogFactor(p.positionCS.z);o.viewWS=GetWorldSpaceViewDir(p.positionWS);o.normalWS=TransformObjectToWorldNormal(i.normalOS);return o;
   }
   half4 frag(V i):SV_Target
   {
    half4 tex=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);half4 c=tex*_Color*i.color;
    if(_Mode>.5&&_Mode<1.5){float d=abs(i.uv.x*2-1);c.rgb=tex.rgb;c.a*=smoothstep(.02,.18,d)*(1-smoothstep(.72,1,d));}
    else if(_Mode>1.5&&_Mode<2.5){float d=abs(i.uv.x*2-1);c.rgb=_Color.rgb;c.a*=smoothstep(.25,.55,d)*(1-smoothstep(.72,1,d));}
    else if(_Mode>2.5&&_Mode<3.5){float peak=max(tex.r,max(tex.g,tex.b));float coverage=peak*(1-smoothstep(.90,1,length(i.uv*2-1)));clip(coverage-.0039);c.rgb=tex.rgb/max(peak,.001);c.a=coverage*_Color.a;}
    else if(_Mode>3.5&&_Mode<4.5){float ndl=abs(dot(normalize(i.normalWS),normalize(i.viewWS)));c.rgb=_Color.rgb;c.a=_Color.a*pow(saturate(1-ndl),10);if(_Color.a>0.9)c.a*=.54*smoothstep(-.20,.58,dot(normalize(i.normalWS),normalize(_AtmosphereLight.xyz-GetCameraPositionWS()+i.viewWS)));}
    else if(_Mode>4.5&&_Mode<5.5){c.rgb=_Color.rgb*i.color.rgb;c.a=_Color.a*i.color.a;}
    else if(_Mode>5.5&&_Mode<6.5){c.rgb=_Color.rgb*i.color.rgb;c.a=min(_Color.a*i.color.a,.18);}
    else if(_Mode>6.5&&_Mode<7.5){float d=dot(i.uv*2-1,i.uv*2-1);if(d>1)discard;c.rgb=_Color.rgb*i.color.rgb;c.a=_Color.a*i.color.a*(exp(-d*3.5)-.027);}
    else if(_Mode>7.5&&_Mode<8.5){float d=dot(i.uv*2-1,i.uv*2-1);c.rgb=_Color.rgb*i.color.rgb;c.a=_Color.a*i.color.a*exp(-d*3.5)*saturate(1-d);}
    c.rgb=MixFog(c.rgb,i.fog);return c;
   }
   ENDHLSL
  }
 }
}

// Simple textured sky dome (original sky.webp, equirect) for Built-in + URP.
Shader "AstroSpace/SkyboxPanorama"
{
    Properties { _MainTex("Sky", 2D) = "black" {} _Tint("Tint", Color) = (0.58,0.61,0.67,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Front ZWrite Off Fog { Mode Off }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _Tint;
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct V { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; };
            V vert(A i) { V o; o.clip=UnityObjectToClipPos(i.vertex); o.uv=i.uv; return o; }
            fixed4 frag(V i):SV_Target { return fixed4(tex2D(_MainTex,i.uv).rgb*_Tint.rgb,1); }
            ENDCG
        }
    }
}

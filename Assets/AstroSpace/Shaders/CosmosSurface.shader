Shader "AstroSpace/CosmosSurface"
{
    Properties
    {
        _MainTex("Surface", 2D) = "white" {}
        _Layers("Clouds / cities / water", 2D) = "black" {}
        _Color("Photosphere tint", Color) = (1,1,1,1)
        _Style("Surface style", Float) = 0
        _Sun("Light position", Vector) = (0,0,0,1)
        _CloudShift("Cloud drift", Float) = 0
        _Lunar("Crater relief", Float) = 0
    }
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
            TEXTURE2D(_Layers); SAMPLER(sampler_Layers);
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Sun;
            float _Style, _CloudShift, _Lunar;
            CBUFFER_END
            struct A { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 normal:TEXCOORD1; float3 world:TEXCOORD2; };
            V vert(A i)
            {
                V o;
                o.world=TransformObjectToWorld(i.vertex.xyz);
                o.clip=TransformWorldToHClip(o.world);
                o.uv=i.uv;
                o.normal=TransformObjectToWorldNormal(i.normal);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float3 n=normalize(i.normal), eye=normalize(GetWorldSpaceViewDir(i.world));
                float mu=saturate(dot(n,eye));
                float3 base=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;
                if (_Style>1.5)
                {
                    float f=base.r;
                    float limb=.60+.40*pow(mu,.58);
                    float3 photosphere=lerp(_Color.rgb*.43,lerp(_Color.rgb,1.,.32),smoothstep(.26,.92,f));
                    return half4(photosphere*limb*(.78+.28*f),1);
                }
                float3 lightDir=normalize(_Sun.xyz-i.world);
                float daylight=dot(n,lightDir);
                if (_Lunar>.5)
                {
                    float offset=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(.001,.001)).r;
                    daylight+=clamp((base.r-offset)*.68,-.14,.14);
                }
                float diffuse=pow(max(0.,daylight),.62)*smoothstep(-.05,.1,daylight);
                float3 rgb=base*(.10+.94*diffuse);
                if (_Style>.5)
                {
                    float3 features=SAMPLE_TEXTURE2D(_Layers,sampler_Layers,i.uv).rgb;
                    float2 cuv=i.uv+float2(_CloudShift,0);
                    float clouds=smoothstep(.055,.89,SAMPLE_TEXTURE2D(_Layers,sampler_Layers,cuv).r)*.87;
                    float shadow=SAMPLE_TEXTURE2D(_Layers,sampler_Layers,cuv+float2(.0018,-.001)).r;
                    rgb*=1.-shadow*.23;
                    rgb+=float3(1.,.75,.44)*pow(features.g,1.07)*(1.-smoothstep(-.16,.14,daylight));
                    float glint=pow(max(dot(reflect(-lightDir,n),eye),0.),30.);
                    rgb+=float3(.17,.20,.22)*glint*features.b*smoothstep(0.,.23,daylight);
                    rgb=lerp(rgb,float3(.93,.955,.99)*(.055+.95*diffuse),clouds);
                    rgb+=float3(.14,.36,.62)*pow(1.-mu,3.3)*smoothstep(-.25,.65,daylight);
                }
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}

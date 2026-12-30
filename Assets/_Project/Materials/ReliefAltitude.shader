Shader "Expedition/ReliefAltitude"
{
    Properties
    {
        _BaseMap("Roche et neige", 2D) = "white" {}
        _Roche("Roche nue", 2D) = "gray" {}
        _Altitude("Altitude de l'origine", Float) = 5566
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Couleur
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Roche); SAMPLER(sampler_Roche);
            CBUFFER_START(UnityPerMaterial)
                float _Altitude;
            CBUFFER_END
            struct Entree
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 lumiere : TEXCOORD1;
                float2 altitudeBrume : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Sortie Sommet(Entree v)
            {
                Sortie o = (Sortie)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                // Le relief GMRT grandit autour du site. L'altitude géologique suit la même échelle.
                float facteur = GetObjectToWorldMatrix()._m11;
                o.altitudeBrume = float2((v.positionOS.y + _Altitude) * facteur, ComputeFogFactor(o.positionCS.z));
                half3 n = TransformObjectToWorldNormal(v.normalOS);
                Light soleil = GetMainLight();
                half incidence = saturate(dot(n, soleil.direction));
                o.lumiere = half3(0.26h,0.31h,0.40h) + incidence * soleil.color * 0.59h;
                return o;
            }
            half4 Couleur(Sortie i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 roche = SAMPLE_TEXTURE2D(_Roche, sampler_Roche, i.uv).rgb;
                half3 hiver = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                // Le masque de pente et les irrégularités locales sont précalculés dans la carte enneigée.
                half neige = smoothstep(5450.0, 6130.0, i.altitudeBrume.x);
                half3 c = lerp(roche, hiver, neige) * i.lumiere;
                return half4(MixFog(c, i.altitudeBrume.y), 1);
            }
            ENDHLSL
        }
    }
}

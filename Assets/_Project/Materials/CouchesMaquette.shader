Shader "Expedition/CouchesMaquette"
{
    Properties { _BaseColor("Couleur de la couche", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Couleur
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END
            struct Entree
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                half3 couleur : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Sortie Sommet(Entree v)
            {
                Sortie o = (Sortie)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                // Éclairage pédagogique dans le repère de la plaque. La face garde son contraste
                // quelle que soit l'orientation du belvédère, les pentes du relief restent visibles.
                half3 n = normalize(v.normalOS);
                half pente = saturate(dot(n,half3(-0.38h,0.92h,0.0h)));
                half intensite = 0.60h + 0.24h * abs(n.z) + 0.71h * pente;
                o.couleur = _BaseColor.rgb * intensite;
                return o;
            }
            half4 Couleur(Sortie i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return half4(i.couleur,1);
            }
            ENDHLSL
        }
    }
}

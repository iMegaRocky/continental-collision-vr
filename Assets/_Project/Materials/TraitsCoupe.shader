Shader "Expedition/TraitsCoupe"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Teinte
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Entree {
                float4 positionOS : POSITION;
                half4 couleur : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Sortie {
                float4 positionCS : SV_POSITION;
                half4 couleur : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Sortie Sommet(Entree v)
            {
                Sortie o = (Sortie)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.couleur = v.couleur;
                return o;
            }
            half4 Teinte(Sortie i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return i.couleur;
            }
            ENDHLSL
        }
    }
}

Shader "Module3/Visor"
{
    Properties {
        [PerRendererData] _MainTex ("Image", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _TextureSampleAdd ("Text", Vector) = (0,0,0,0)
    }
    SubShader {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Input {
                float4 pos:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Output {
                float4 pos:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            sampler2D _MainTex;
            fixed4 _TextureSampleAdd, _Color;
            Output vert(Input i) {
                Output o;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(i.pos);
                o.color = i.color * _Color;
                o.uv = i.uv;
                return o;
            }
            fixed4 frag(Output i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                return (tex2D(_MainTex,i.uv)+_TextureSampleAdd)*i.color;
            }
            ENDCG
        }
    }
}

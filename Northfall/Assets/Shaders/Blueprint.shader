Shader "Northfall/Blueprint"
{
    Properties { _Tint("Color", Color)=(.25,1,.65,.53) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            float4 vert(float4 p:POSITION):SV_POSITION{return TransformObjectToHClip(p.xyz);}
            half4 frag():SV_Target{return _Tint;}
            ENDHLSL
        }
    }
}

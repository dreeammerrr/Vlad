Shader "Northfall/Tide"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;};
            V vert(float4 p:POSITION)
            {
                V o;o.world=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(i.pos);
                float behind=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);
                float depth=max(0,(behind+TransformWorldToView(i.world).z)*max(.08,view.y));
                float t=_Time.y;
                float2 p=i.world.xz;
                float2 wave=sin(p*float2(1.7,1.3)+t*1.65)+.39*sin(p.yx*6.37-t*3.1)
                           +.31*sin((p.xy+p.yx*.37)*14.3+t*4);
                half3 n=normalize(half3(wave.x*.096,1,wave.y*.079));
                Light light=GetMainLight();
                half spec=pow(saturate(dot(reflect(-view,n),light.direction)),162);
                half fresnel=.073+.86*pow(saturate(1-dot(view,n)),4);
                half3 water=lerp(half3(.046,.415,.356),half3(.007,.077,.113),saturate(depth*.32));
                water=water*(.14+.68*light.color);
                water=lerp(water,unity_FogColor.rgb,fresnel)+light.color*spec;
                half foam=1-smoothstep(.03,.31,depth+.092*sin(t*2.7+wave.y)+.07*wave.x);
                water+=foam*.55*light.color;
                return half4(MixFog(water,i.fog),saturate(.38+depth*.21+fresnel+foam*.7));
            }
            ENDHLSL
        }
    }
}

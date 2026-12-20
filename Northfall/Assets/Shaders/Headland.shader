Shader "Northfall/Headland"
{
    Properties
    {
        _Field("Grass",2D)="white"{}
        _Cliff("Stone",2D)="white"{}
        _Beach("Sand",2D)="white"{}
        [Normal] _FieldNormal("Grass relief",2D)="bump"{}
        [Normal] _CliffNormal("Stone relief",2D)="bump"{}
        [Normal] _BeachNormal("Sand relief",2D)="bump"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Field); SAMPLER(sampler_Field);
            TEXTURE2D(_Beach); SAMPLER(sampler_Beach);
            TEXTURE2D(_Cliff); SAMPLER(sampler_Cliff);
            TEXTURE2D(_FieldNormal); SAMPLER(sampler_FieldNormal);
            TEXTURE2D(_BeachNormal); SAMPLER(sampler_BeachNormal);
            TEXTURE2D(_CliffNormal); SAMPLER(sampler_CliffNormal);
            struct A { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half fog:TEXCOORD2; };
            V vert(A v)
            {
                V o;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.n=TransformObjectToWorldNormal(v.normal);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float2 uv=i.world.xz;
                float2 rockUV=uv*.117+i.world.y*.064;
                half macro=SAMPLE_TEXTURE2D(_Field,sampler_Field,uv*.017).g;
                half sand=1-smoothstep(2.5,5.25,i.world.y+macro*3);
                half rock=saturate(smoothstep(.044,.27,1-i.n.y)+smoothstep(66,98,i.world.y));
                half3 w=half3((1-sand)*(1-rock),sand,(1-sand)*rock);
                half3 color=SAMPLE_TEXTURE2D(_Field,sampler_Field,uv*.23).rgb*w.x
                    + SAMPLE_TEXTURE2D(_Beach,sampler_Beach,uv*.199).rgb*w.y
                    + SAMPLE_TEXTURE2D(_Cliff,sampler_Cliff,rockUV).rgb*w.z;
                half3 bump=UnpackNormal(SAMPLE_TEXTURE2D(_FieldNormal,sampler_FieldNormal,uv*.23))*w.x
                    + UnpackNormal(SAMPLE_TEXTURE2D(_BeachNormal,sampler_BeachNormal,uv*.199))*w.y
                    + UnpackNormal(SAMPLE_TEXTURE2D(_CliffNormal,sampler_CliffNormal,rockUV))*w.z;
                half3 normal=normalize(i.n+half3(bump.x,0,bump.y)*.65);
                Light light=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 radiance=SampleSH(normal)+light.color*light.shadowAttenuation*saturate(dot(normal,light.direction));
                color*=radiance*(.8+macro*1.35)*lerp(.57,1.0,smoothstep(.26,1.42,i.world.y));
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}

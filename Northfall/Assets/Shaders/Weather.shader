Shader "Northfall/Weather"
{
    Properties { _SunDir("Sun",Vector)=(0,1,0,0) _Horizon("Horizon", Color)=(.6,.7,.8,1) _Day("Day", Float)=1 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _SunDir;
            half4 _Horizon;
            half _Day;
            CBUFFER_END
            struct V {float4 p:SV_POSITION;float3 d:TEXCOORD0;};
            V vert(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
            float hash21(float2 p)
            {
                float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);
            }
            float noise2d(float2 p)
            {
                float2 a=floor(p),u=frac(p);u=u*u*(3-2*u);
                return lerp(lerp(hash21(a),hash21(a+float2(1,0)),u.x),lerp(hash21(a+float2(0,1)),hash21(a+1),u.x),u.y);
            }
            half4 frag(V i):SV_Target
            {
                float3 d=normalize(i.d);
                half h=saturate(d.y);
                half3 blue=lerp(half3(.003,.008,.031),half3(.032,.198,.419),_Day);
                half3 col=lerp(_Horizon.rgb,blue,smoothstep(0,.82,pow(h,.64)));
                float facing=dot(d,normalize(_SunDir.xyz));
                col+=half3(1,.75,.47)*(pow(saturate(facing),36)*.37+smoothstep(.99945,.99986,facing)*1.8);
                col+=half3(.7,.82,.98)*smoothstep(.9996,.99981,-facing)*(1-_Day);
                float2 uv=d.xz/(h+.19)*2.1+_Time.y*float2(.008,.003);
                float cloud=noise2d(uv)*.56+noise2d(uv*2.07)*.24+noise2d(uv*4.31)*.133+noise2d(uv*9.1)*.067;
                float mask=smoothstep(.49,.69,cloud)*smoothstep(0,.16,h);
                half3 vapor=lerp(_Horizon.rgb*.72,half3(1,.989,.96),_Day*saturate((cloud-.43)*3.1));
                col=lerp(col,vapor,mask*.9);
                col+=step(.998,hash21(floor(d.xz/(h+.2)*510)))*(1-_Day)*(1-mask)*h*.72;
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}

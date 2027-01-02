// Water that is thrown up and falls: white streaks that run along the jet. Its picture place is (around, along), one more around for what falls.
Shader "Hidden/VectorLab/Fountain"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
    Varyings Vert(Attributes i){Varyings o;o.world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normal);o.uv=i.uv;return o;}
    float Hash(float2 p){p=frac(p*float2(123.34,456.21));p+=dot(p,p+45.32);return frac(p.x*p.y);}
    float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);}
    float4 Frag(Varyings i):SV_Target0
    {
        bool falls=i.uv.x>=2;float around=falls?i.uv.x-3:i.uv.x,along=i.uv.y,t=_TimeParameters.x;float3 at=GetAbsolutePositionWS(i.world);float own=floor(at.x*.7)+floor(at.z*.7)*7;
        float2 p=falls?float2(around*26+own,at.y*2.2+t*4.5):float2(around*14+own,at.y*1.6-t*6);float n=Noise(p)*.6+Noise(p*2.3+7)*.4;
        float thin=falls?smoothstep(.42,.78,n)*(.35+.65*along):smoothstep(.18,.62,n+.25*(1-along));
        float edge=saturate(abs(dot(SafeNormalize(i.normal),SafeNormalize(-i.world)))*1.8);float a=saturate(thin*edge)*(falls?.55:.85)*smoothstep(0,.04,along);
        float3 light=SampleSkyTexture(float3(0,1,0),0,0).rgb*max(0,GetCurrentExposureMultiplier());
        light=any(!isfinite(light))?0:clamp(light,0,65000);
        return float4(light*float3(1.10,1.12,1.14)*a,a);
    }
    ENDHLSL
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "ForwardOnly"
            Tags{"LightMode"="ForwardOnly"}
            Blend 0 One OneMinusSrcAlpha,One OneMinusSrcAlpha
            ColorMask RGBA 0
            ColorMask 0 1
            ColorMask 0 2
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

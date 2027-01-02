// The light of street lamps too far away for a lamp of their own: a pool on the road,
// all of them in one mesh. As with the marks on the ground, one is white on the screen.
Shader "Hidden/VectorLab/FarLamps"
{
    Properties
    {
        _Colour("Colour",Vector)=(1,1,1,1)
        _Near("Near",Float)=100
    }
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "ForwardOnly"
            Tags{"LightMode"="ForwardOnly"}
            Blend 0 One One,Zero One
            ColorMask RGBA 0
            ColorMask 0 1
            ColorMask 0 2
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 vulkan
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Colour;float _Near;
            CBUFFER_END
            // The corner of the pool, and in it the way from its middle.
            struct Attributes{float3 position:POSITION;float2 way:TEXCOORD0;};
            struct Varyings{float4 position:SV_POSITION;float3 data:TEXCOORD0;};
            static const float Wide=15;
            Varyings Vert(Attributes i)
            {
                Varyings o;float3 p=TransformObjectToWorld(i.position),middle=p-float3(i.way.x,0,i.way.y)*Wide;
                // Takes over where the lamps with a light of their own end, and dies away cleanly before terrain precision drops.
                float away=length(middle.xz);
                o.data=float3(i.way,saturate((away-_Near+12)/24)*exp(-away/650)*saturate((1400-away)/400));
                o.position=TransformWorldToHClip(p);
                // Drawn as if nearer, so sloped outer roads and bridges never z-fight with the pool.
                float4 closer=TransformWorldToHClip(p*(1-min(.025,1.4/max(1,length(p)))));o.position.z=closer.z/closer.w*o.position.w;
                if(o.data.z<=0)o.position=float4(2,2,2,1);
                return o;
            }
            float4 Frag(Varyings i):SV_Target0
            {
                float r=saturate(1-dot(i.data.xy,i.data.xy));
                return float4(_Colour.rgb*(r*r*i.data.z),0);
            }
            ENDHLSL
        }
    }
}

// Shop windows: clear in front, a mirror of the street and the sky from the side.
Shader "Hidden/VectorLab/ShopGlass"
{
    Properties{_Tint("How dark the pane is",Range(0,1))=0}
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Tint;
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;};
    struct Varyings{float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
    Varyings Vert(Attributes i){Varyings o;o.world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normal);return o;}
    float4 Frag(Varyings i):SV_Target0
    {
        float3 view=normalize(-i.world),normal=normalize(i.normal);float fresnel=.06+.94*pow(1-saturate(dot(normal,view)),5);
        float3 way=reflect(-view,normal);float exposure=GetCurrentExposureMultiplier();
        // Houses across the street hide the sky low down.
        float3 sky=SampleSkyTexture(float3(way.x,max(way.y,.05),way.z),0,0).rgb,street=SampleSkyTexture(float3(0,1,0),0,0).rgb*float3(.32,.30,.28);
        float3 seen=lerp(street,sky,smoothstep(.18,.42,way.y+.03*sin(way.x*23)+.02*sin(way.z*41)))*exposure;
        return float4(seen*fresnel,saturate(.05+_Tint+fresnel*.95));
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
            ZWrite Off ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

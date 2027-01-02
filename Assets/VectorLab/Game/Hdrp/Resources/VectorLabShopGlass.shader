// Shop windows: clear in front, a mirror of the street and the sky from the side.
Shader "Hidden/VectorLab/ShopGlass"
{
    Properties{_Tint("How dark the pane is",Range(0,1))=0 [HideInInspector] _InvPrimScale("Fade",Vector)=(1,1,0,0)}
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float _Tint;
    float4 _InvPrimScale;
    CBUFFER_END
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;};
    struct Varyings{float4 position:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
    Varyings Vert(Attributes i){Varyings o;o.world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.normal);return o;}
    // What stands around the car: see HdrpSurroundings. It was seen from one place, so the ray is met with a ball around that.
    // Two pictures fade into each other, so that nothing jumps when a new one is ready.
    TEXTURECUBE(_VectorAround);TEXTURECUBE(_VectorAroundB);float4 _VectorAroundAt,_VectorAroundBAt,_VectorAroundNew,_VectorAroundBNew;float _VectorAroundShare;
    // A picture is renewed side by side; the first ones, as many as fresh.w, were already seen from a new place.
    int Side(float3 d){float3 a=abs(d);return a.x>=a.y&&a.x>=a.z?(d.x<0?1:0):a.y>=a.z?(d.y<0?3:2):(d.z<0?5:4);}
    float3 Meet(float3 off,float3 way,float size){float b=dot(off,way);return off+way*(-b+sqrt(max(0,b*b-dot(off,off)+size*size)));}
    float3 Around(TEXTURECUBE_PARAM(picture,smp),float4 at,float4 fresh,float3 world,float3 way,float3 sky)
    {
        if(at.w<=0)return sky;
        float3 off=GetAbsolutePositionWS(world)-at.xyz;float far=length(off),share=1-smoothstep(.5,1,far/at.w);if(share<=0)return sky;
        float size=max(16,far*1.6);float3 to=Meet(off,way,size);
        if(Side(to)<(int)fresh.w)to=Meet(GetAbsolutePositionWS(world)-fresh.xyz,way,size);
        return lerp(sky,SAMPLE_TEXTURECUBE_LOD(picture,smp,to,0).rgb*GetCurrentExposureMultiplier(),share);
    }
    float3 Surrounding(float3 world,float3 way,float3 sky)
    {
        float3 first=0,second=0;
        if(_VectorAroundShare<1)first=Around(TEXTURECUBE_ARGS(_VectorAround,s_trilinear_clamp_sampler),_VectorAroundAt,_VectorAroundNew,world,way,sky);
        if(_VectorAroundShare>0)second=Around(TEXTURECUBE_ARGS(_VectorAroundB,s_trilinear_clamp_sampler),_VectorAroundBAt,_VectorAroundBNew,world,way,sky);
        return lerp(first,second,_VectorAroundShare);
    }
    float4 Frag(Varyings i):SV_Target0
    {
        float3 view=normalize(-i.world),normal=normalize(i.normal);float fresnel=.06+.94*pow(1-saturate(dot(normal,view)),5);
        float3 way=reflect(-view,normal);float exposure=GetCurrentExposureMultiplier();
        // Houses across the street hide the sky low down.
        float3 sky=SampleSkyTexture(float3(way.x,max(way.y,.05),way.z),0,0).rgb,street=SampleSkyTexture(float3(0,1,0),0,0).rgb*float3(.32,.30,.28);
        float3 seen=lerp(street,sky,smoothstep(.18,.42,way.y+.03*sin(way.x*23)+.02*sin(way.z*41)))*exposure;
        seen=Surrounding(i.world,way,seen);
        float fade=saturate(_InvPrimScale.x);
        return float4(seen*fresnel*fade,saturate(.05+_Tint+fresnel*.95)*fade);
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

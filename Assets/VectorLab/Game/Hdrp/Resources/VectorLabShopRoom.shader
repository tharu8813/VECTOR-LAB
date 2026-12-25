// The inside of a shop. The light of its lamps was worked out with the shape and comes with the picture
// coordinates; the street adds nothing to it.
Shader "Hidden/VectorLab/ShopRoom"
{
    Properties
    {
        _MainTex("Picture",2D)="white"{}
        _Glow("Glow",Float)=.4
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/NormalBuffer.hlsl"
    TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
    float _Glow;
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;float3 mark:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float3 mark:TEXCOORD0;float3 normal:TEXCOORD1;};
    Varyings Vert(Attributes i){Varyings o;o.position=TransformWorldToHClip(TransformObjectToWorld(i.position));o.mark=i.mark;o.normal=TransformObjectToWorldNormal(i.normal);return o;}
    float4 Picture(Varyings i){float4 c=SAMPLE_TEXTURE2D_BIAS(_MainTex,sampler_MainTex,i.mark.xy,-.4);clip(c.a-.45);return c;}
    void Depth(Varyings i,out float4 buffer:SV_Target0)
    {Picture(i);NormalData d;ZERO_INITIALIZE(NormalData,d);d.normalWS=normalize(i.normal);d.perceptualRoughness=.8;EncodeIntoNormalBuffer(d,buffer);}
    float4 Frag(Varyings i):SV_Target0
    {
        // The same as in the pictures of these rooms: tools/ShopRooms.
        float3 c=Picture(i).rgb*i.mark.z*.8;return float4(c/(1+c*.12)*_Glow,1);
    }
    ENDHLSL
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Pass
        {
            Name "DepthForwardOnly"
            Tags{"LightMode"="DepthForwardOnly"}
            ZWrite On ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            ENDHLSL
        }
        Pass
        {
            Name "ForwardOnly"
            Tags{"LightMode"="ForwardOnly"}
            ColorMask RGBA 0
            ColorMask 0 1
            ColorMask 0 2
            ZWrite On ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

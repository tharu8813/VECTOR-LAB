// A face that shows a picture made by another camera or by the instruments:
// mirrors and the screens of the dashboard.
Shader "Hidden/VectorLab/Screen"
{
    Properties
    {
        _MainTex("Picture",2D)="black"{}
        _Shine("Shine",Float)=1
        _Flip("Flip",Float)=0
        _Lines("Lines",Float)=0
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial)
    float _Shine,_Flip,_Lines;
    CBUFFER_END
    struct Attributes{float3 position:POSITION;float2 mark:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float2 mark:TEXCOORD0;};
    Varyings Vert(Attributes i){Varyings o;o.position=TransformWorldToHClip(TransformObjectToWorld(i.position));o.mark=i.mark;return o;}
    float4 Frag(Varyings i):SV_Target0
    {
        float2 at=i.mark;if(_Flip>.5)at.x=1-at.x;
        float3 color=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,at).rgb*_Shine;
        if(_Lines>.5)
        {
            // Width of the car on the road behind it: near red, then yellow and green.
            float y=i.mark.y,halfWide=lerp(.40,.13,saturate(y/.62)),off=abs(abs(i.mark.x-.5)-halfWide),wide=fwidth(i.mark.x)*1.2+.004;
            float3 hue=y<.2?float3(1,.12,.08):y<.4?float3(1,.75,.1):float3(.2,.9,.3);
            float rung=max(max(step(abs(y-.2),.007),step(abs(y-.4),.006)),step(abs(y-.6),.005))*step(off,.05)*step(abs(i.mark.x-.5),halfWide);
            color=lerp(color,hue,.85*max(smoothstep(wide,wide*.5,off)*step(y,.605)*step(.05,y),rung));
        }
        return float4(color,1);
    }
    ENDHLSL
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "ForwardOnly"
            Tags{"LightMode"="ForwardOnly"}
            Blend 0 One Zero,Zero One
            ColorMask RGBA 0
            ColorMask 0 1
            ColorMask 0 2
            ZWrite Off ZTest LEqual Cull Off Offset -1,-1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}

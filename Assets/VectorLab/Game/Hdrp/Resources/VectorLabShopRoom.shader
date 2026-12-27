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
    // People whose shadow falls into the room: their feet and how far they sit, and the way they look.
    float _VectorShades;float4 _VectorShadeAt[10],_VectorShadeWay[10];
    // What a ball takes away of the light that comes from all over the ceiling.
    float Hides(float3 p,float3 n,float3 c,float r){float3 d=c-p;float q=max(dot(d,d),r*r);return saturate(dot(n,d)/sqrt(q)*.8+.2)*r*r/q;}
    float Shadow(float3 p,float3 n)
    {
        float light=1;int count=(int)_VectorShades;
        for(int i=0;i<count;i++)
        {
            float3 feet=_VectorShadeAt[i].xyz,back=_VectorShadeWay[i].xyz*(-.42*_VectorShadeAt[i].w);float seat=_VectorShadeAt[i].w;float3 away=p-feet;away.y-=.9;if(dot(away,away)>5.5)continue;
            float dark=Hides(p,n,feet+float3(0,.10,0),.17)*.8+Hides(p,n,feet+float3(0,.48,0),.17)+Hides(p,n,feet+back+float3(0,lerp(.92,.60,seat),0),.21)+Hides(p,n,feet+back+float3(0,lerp(1.30,.98,seat),0),.23)+Hides(p,n,feet+back+float3(0,lerp(1.62,1.30,seat),0),.13);
            light*=1-min(.72,dark*.95);
        }
        return light;
    }
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;float3 mark:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float3 mark:TEXCOORD0;float3 normal:TEXCOORD1;float3 place:TEXCOORD2;};
    Varyings Vert(Attributes i){Varyings o;float3 w=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(w);o.place=GetAbsolutePositionWS(w);o.mark=i.mark;o.normal=TransformObjectToWorldNormal(i.normal);return o;}
    float4 Picture(Varyings i){float4 c=SAMPLE_TEXTURE2D_BIAS(_MainTex,sampler_MainTex,i.mark.xy,-.4);clip(c.a-.45);return c;}
    void Depth(Varyings i,out float4 buffer:SV_Target0)
    {Picture(i);NormalData d;ZERO_INITIALIZE(NormalData,d);d.normalWS=normalize(i.normal);d.perceptualRoughness=.8;EncodeIntoNormalBuffer(d,buffer);}
    float4 Frag(Varyings i):SV_Target0
    {
        // The same as in the pictures of these rooms: tools/ShopRooms.
        float3 c=Picture(i).rgb*i.mark.z*.8;
        // What shines by itself takes no shadow.
        if(_VectorShades>.5&&i.mark.z<1.35)c*=Shadow(i.place,normalize(i.normal));
        return float4(c/(1+c*.12)*_Glow,1);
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

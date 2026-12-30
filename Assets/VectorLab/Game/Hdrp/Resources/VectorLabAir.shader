// What lies between the eye and the city, and what the film makes of it.
// Air: distance takes the red of things last and their blue first, and gives back the light of the sky,
// so far hills stand in blue layers behind each other; at night the lamps of the city glow in it.
// Film: a little more contrast between neighbouring places, and a warm rim round what glares.
Shader "Hidden/VectorLab/Air"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #pragma vertex Vert
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"
    // Clear air per metre and colour; dust per metre in w.
    float4 _AirClear;
    // Tint of the light it gives back; w its strength.
    float4 _AirLight;
    // Glow of the city in candela per square metre; w how high it reaches into the sky.
    float4 _AirCity;
    // Height in metres over which the dust thins out, and where the first haze begins.
    float4 _AirShape;
    // Contrast of neighbours, warm rim, from which brightness on, and most change.
    float4 _Film;
    // The camera's own depth: the one all shaders share may by now belong to a small picture for reflections.
    TEXTURE2D_X(_AirDepth);
    // Guard against NaN/Inf/negative HDR values that would otherwise poison Bloom/TAA/DLSS and flash the screen black.
    float3 CleanColor(float3 c){return any(!isfinite(c))?0:clamp(c,0,65000);}
    void Air(Varyings i,out float4 light,out float4 through)
    {
        float depth=LOAD_TEXTURE2D_X(_AirDepth,i.positionCS.xy).x;
        PositionInputs at=GetPositionInput(i.positionCS.xy,_ScreenSize.zw,depth,UNITY_MATRIX_I_VP,UNITY_MATRIX_V);
        if(any(!isfinite(at.positionWS))){light=0;through=1;return;}
        float3 way=-GetWorldSpaceNormalizeViewDir(at.positionWS);float exposure=max(0,GetCurrentExposureMultiplier());
        if(any(!isfinite(way))||!isfinite(exposure)){light=0;through=1;return;}
        // The city shines from below into the haze over it.
        float3 city=CleanColor(_AirCity.rgb*exposure);
        if(depth==UNITY_RAW_FAR_CLIP_VALUE)
        {
            float up=max(0,way.y);light=float4(CleanColor(city*(.75*exp(-up*_AirCity.w)+.25*exp(-up*_AirCity.w*.3))),0);through=1;return;
        }
        float far=clamp(length(at.positionWS)-_AirShape.y,0,20000);
        // Mean thickness of the dust along the way from the eye to there.
        float dustH=max(_AirShape.x,1e-3);
        float eye=clamp(_WorldSpaceCameraPos.y,0,20000),rise=clamp(way.y*far/dustH,-40,40);
        float dust=exp(-eye/dustH)*(abs(rise)<1e-3?1:clamp((1-exp(-rise))/rise,0,4));
        float3 thick=max(0,_AirClear.rgb+_AirClear.w*dust),t=saturate(exp(-thick*far));
        // Sky just over the horizon that way, blurred so that no single cloud is seen in it.
        float3 low=normalize(float3(way.x,max(way.y,0)+.10,way.z)),sky=CleanColor(SampleSkyTexture(low,4,0).rgb*exposure);
        light=float4(CleanColor((sky*_AirLight.rgb*_AirLight.w+city)*(1-t)),0);through=float4(t,1);
    }
    ENDHLSL
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline"}
        ZWrite Off ZTest Always Cull Off
        // First what the air takes, then what it gives back.
        Pass
        {
            Name "Taken"
            Blend DstColor Zero,Zero One
            HLSLPROGRAM
            #pragma fragment Frag
            float4 Frag(Varyings i):SV_Target0{float4 light,through;Air(i,light,through);return through;}
            ENDHLSL
        }
        Pass
        {
            Name "Given"
            Blend One One,Zero One
            HLSLPROGRAM
            #pragma fragment Frag
            float4 Frag(Varyings i):SV_Target0{float4 light,through;Air(i,light,through);return light;}
            ENDHLSL
        }
        Pass
        {
            Name "Film"
            Blend One SrcAlpha,Zero One
            HLSLPROGRAM
            #pragma fragment Frag
            float3 Wide(float2 uv,float level,float reach)
            {
                float2 s=_ScreenSize.zw*reach;
                return .28*CleanColor(CustomPassSampleCameraColor(uv,level))+.18*(CleanColor(CustomPassSampleCameraColor(uv+s*float2(1,.4),level))+CleanColor(CustomPassSampleCameraColor(uv+s*float2(-.4,1),level))
                    +CleanColor(CustomPassSampleCameraColor(uv+s*float2(-1,-.4),level))+CleanColor(CustomPassSampleCameraColor(uv+s*float2(.4,-1),level)));
            }
            float4 Frag(Varyings i):SV_Target0
            {
                float2 uv=i.positionCS.xy*_ScreenSize.zw;float size=_ScreenSize.y/1080;
                float here=max(0,Luminance(CleanColor(CustomPassSampleCameraColor(uv,0))));
                float3 near=CleanColor(Wide(uv,3,8*size)),around=CleanColor(Wide(uv,5,32*size));
                float aroundLum=max(0,Luminance(around));
                // In stops: neither the dark nor the bright side of an edge runs away.
                float apart=log2((here+.004)/(aroundLum+.004));
                float more=exp2(clamp(apart*_Film.x/(1+.35*abs(apart)),-_Film.w,_Film.w));
                if(!isfinite(more))more=1;
                // Light that went through the film and came back from behind it: red goes furthest.
                float3 glare=max(0,near-_Film.z)/(1+max(0,near)),wide=max(0,around-_Film.z)/(1+max(0,around));
                float3 rim=CleanColor((glare*float3(.55,.20,.06)+wide*float3(.75,.24,.09))*_Film.y);
                return float4(rim,more);
            }
            ENDHLSL
        }
    }
}

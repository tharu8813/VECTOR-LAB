// Windows and lamp covers of a car: dark glass with the sky in it, cracks that
// run out from where it was struck, and the pieces left in a broken frame.
// Texture coordinates: metres along and up the pane, distance from its edge,
// pane number (8 for a lamp cover).
Shader "Hidden/VectorLab/CarGlass"
{
    Properties
    {
        _Light("Light",Float)=1
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Light;
    float4 _Panes[8];
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;float4 data:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;float3 data:TEXCOORD0;nointerpolation float pane:TEXCOORD3;};
    Varyings Vert(Attributes i)
    {
        Varyings o;o.world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(o.world);
        o.normal=TransformObjectToWorldNormal(i.normal);o.data=i.data.xyz;o.pane=i.data.w;return o;
    }
    float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
    // A line thinner than a pixel gets fainter, not wider.
    float Line(float off,float thick,float wide){return saturate((thick+wide*.5-off)/wide)*pow(min(1,2*thick/wide),.65);}
    // White of the cracks at a place on the pane.
    float Cracks(float2 p,float seed)
    {
        float r=length(p),turn=atan2(p.y,p.x)/6.2831853+.5,white=0,wide=max(length(ddx(p))+length(ddy(p)),1e-5)*.7;
        const float rays=17;
        float at=turn*rays,sector=floor(at);
        [unroll]for(int k=0;k<2;k++)
        {
            float ray=sector+k,name=fmod(ray,rays);
            float place=ray+.7*(Hash(float2(name,seed))-.5);
            float off=abs(at-place+.06*sin(r*31+name*5))*6.2831853/rays*r;
            float reach=.25+1.3*Hash(float2(name,seed+3));
            white=max(white,Line(off,.0011*(1-.5*saturate(r/reach)),wide)*step(r,reach));
        }
        float bend=r*(1+.10*(Hash(float2(fmod(sector,rays),seed+7))-.5)+.02*abs(frac(at)-.5));
        [unroll]for(int n=0;n<6;n++)
        {
            float ring=.05*(n+1)*(1+.5*n);
            if(Hash(float2(fmod(sector,rays),seed+11+n))<.25+.1*n)continue;
            white=max(white,.8*Line(abs(bend-ring),.0007,wide));
        }
        return max(white,.75*smoothstep(.045,.01,r));
    }
    // Distance to the border between splinters, and a number for the nearest one.
    float2 Splinter(float2 p)
    {
        float2 cell=floor(p);float first=9,second=9,name=0;
        [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)
        {
            float2 c=cell+float2(x,y);float d=length(c+float2(Hash(c),Hash(c+37))-p);
            if(d<first){second=first;first=d;name=Hash(c+71);}else second=min(second,d);
        }
        return float2(second-first,name);
    }
    float4 Frag(Varyings i):SV_Target0
    {
        float3 view=normalize(-i.world),normal=normalize(i.normal);normal*=dot(normal,view)<0?-1:1;
        float facing=saturate(dot(normal,view)),fresnel=.045+.955*pow(1-facing,5);
        float3 way=reflect(-view,normal);
        // Below the horizon stands the ground, darker than the sky.
        float3 sky=SampleSkyTexture(float3(way.x,max(way.y,.02),way.z),0,0).rgb*GetCurrentExposureMultiplier()*lerp(.35,1,saturate(way.y*4+.5));
        float tint=.50,white=0;
        int pane=(int)(i.pane+.5);
        if(pane>=8)tint=.10;
        else
        {
            float4 state=_Panes[pane];
            if(state.x>.5)
            {
                white=Cracks(i.data.xy-state.yz,pane);
                if(state.x>1.5)
                {
                    float2 s=Splinter(i.data.xy*(state.w>.5?24:38));
                    float deep=(state.w>.5?.15:.05)*s.y*s.y+.004;
                    clip(deep-i.data.z);
                    white=max(white*.5,.5*smoothstep(.10,.02,s.x));
                }
            }
        }
        float3 color=float3(.010,.013,.015)*_Light*tint+sky*fresnel;float alpha=saturate(tint+fresnel*(1-tint));
        color=lerp(color,float3(.62,.70,.72)*_Light,white*.8);alpha=lerp(alpha,.92,white);
        return float4(color,alpha);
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

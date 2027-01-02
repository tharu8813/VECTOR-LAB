// Marks on the ground, particles and broken windows. Colours are screen
// brightness: one is white at the exposure of the time of day, so the light
// comes in as one colour instead of from the light list.
Shader "Hidden/VectorLab/DrivingEffects"
{
    Properties
    {
        _Mode("Mode",Float)=0
        _Light("Light",Color)=(1,1,1,1)
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Mode,_Now,_Count;
    float4 _Light;
    float4 _Corners[32];
    float4 _RainBox,_RainOffset,_RainStreak;
    float _RainNear;
    // Roofs: the middle and half the width, along the width and half the depth; below zero they are round.
    float4 _RainRoof[8],_RainRoofWay[8];
    float _RainRoofs;
    bool UnderRoof(float3 at)
    {
        for(int k=0;k<(int)_RainRoofs;k++)
        {
            float3 d=at-_RainRoof[k].xyz;float2 a=_RainRoofWay[k].xy;float wide=_RainRoof[k].w,deep=_RainRoofWay[k].w;if(d.y>0)continue;
            if(deep<0?dot(d.xz,d.xz)<wide*wide:abs(dot(d.xz,a))<wide&&abs(d.z*a.x-d.x*a.y)<deep)return true;
        }
        return false;
    }
    struct Attributes{float3 position:POSITION;float3 extra:NORMAL;float4 color:COLOR;float4 data:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float4 color:COLOR;float4 data:TEXCOORD0;float3 world:TEXCOORD1;};
    // Same terms as SkidMarks.Fade.
    float MarkFade(float number,float born)
    {
        float newer=_Count-number;newer+=newer<0?1048576:0;
        return saturate((2048-newer)/256)*saturate((90-(_Now-born))/20);
    }
    Varyings Vert(Attributes i)
    {
        Varyings o;o.color=i.color;o.data=i.data;o.world=i.position;
        // Relative to the camera, which sits at zero here.
        float3 p=TransformObjectToWorld(i.position);
        if(_Mode>3.5)
        {
            // A ring that opens on the ground.
            p.xz+=i.data.xy*i.data.z;o.position=TransformWorldToHClip(p);o.color.a*=saturate((24-length(p))/8);
        }
        else if(_Mode>2.5)
        {
            // The box wraps around the camera, so drops leaving on one side come in on the other.
            float3 q=(frac(i.position+_RainOffset.xyz)-.5)*_RainBox.xyz;float away=length(q);
            float3 way=_RainStreak.xyz,side=SafeNormalize(cross(way,q+float3(1e-4,0,0)));
            float thin=.0011,wide=max(thin,away*.0007);
            o.color.a*=.62*saturate((away-max(.7,_RainNear))*(_RainNear>1?4:.8))*saturate((_RainBox.x*.5-away)*.4)*lerp(1,thin/wide,.55);
            bool dry=UnderRoof(GetAbsolutePositionWS(q));
            q+=side*i.data.x*wide+way*(i.data.y*.5);o.position=TransformWorldToHClip(q);if(dry)o.position=float4(2,2,2,1);
        }
        else if(_Mode<.5)
        {
            o.position=TransformWorldToHClip(p);
            // Draw as if a few centimetres nearer, so the coarse ground mesh does not hide it.
            float away=max(length(p),.3);
            float4 closer=TransformWorldToHClip(p*(1-min(.5,(i.extra.z+away*.002)/away)));
            o.position.z=closer.z/closer.w*o.position.w;
            o.color.a*=i.data.z*MarkFade(i.extra.x,i.extra.y)*saturate((260-away)/80);
        }
        else if(_Mode<1.5)
        {
            float3 right=UNITY_MATRIX_V[0].xyz,up=UNITY_MATRIX_V[1].xyz;
            float2 corner=i.data.xy;float size=i.data.z,turn=i.data.w;
            if(turn>-1.5&&turn<-.5)
            {
                // A spark is a streak along its way, at least a pixel wide.
                float3 way=i.extra,side=SafeNormalize(cross(way+float3(0,1e-4,0),p));
                size=max(size,length(p)*.0011);
                p+=side*corner.x*size+way*(corner.y*.5)+SafeNormalize(way+float3(0,1e-4,0))*corner.y*size;
            }
            else
            {
                // Flames stand upright and are taller than wide.
                if(turn>=100){turn=0;corner*=float2(.72,1.45);}
                float s,c;sincos(turn,s,c);float2 q=float2(corner.x*c-corner.y*s,corner.x*s+corner.y*c);
                // Crumbs flash as they tumble.
                // A leaf turns its narrow side now and then, and keeps its colour.
                if(turn<-15){q.x*=.62;q.y*=.18+.82*abs(cos(turn*1.31));}
                else if(turn<-1.5){q.y*=.35+.65*abs(cos(turn*1.7));o.color.rgb*=.55+1.6*pow(abs(sin(turn*1.3)),6);}
                p+=(right*q.x+up*q.y)*size;
            }
            o.position=TransformWorldToHClip(p);
        }
        else
        {
            int at=(int)(i.extra.x+.5)*4;
            float4 a=_Corners[at];
            if(a.w==0){o.position=float4(2,2,2,1);return o;}
            float3 b=_Corners[at+1].xyz,c=_Corners[at+2].xyz,d=_Corners[at+3].xyz;
            float3 along=SafeNormalize(b-a.xyz+c-d+1e-5),across=SafeNormalize(d-a.xyz+c-b+1e-5);
            float3 m=lerp(lerp(a.xyz,b,i.data.x),lerp(d,c,i.data.x),i.data.y)+along*i.data.z+across*i.data.w;
            m+=SafeNormalize(cross(along,across))*a.w*i.extra.y;
            o.position=TransformWorldToHClip(TransformObjectToWorld(m));
        }
        return o;
    }
    float Noise(float2 p)
    {
        float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
        float4 h=frac(sin(float4(dot(i,float2(127.1,311.7)),dot(i+float2(1,0),float2(127.1,311.7)),dot(i+float2(0,1),float2(127.1,311.7)),dot(i+1,float2(127.1,311.7))))*43758.5453);
        return lerp(lerp(h.x,h.y,f.x),lerp(h.z,h.w,f.x),f.y);
    }
    float4 Frag(Varyings i):SV_Target0
    {
        float4 color=i.color;
        if(_Mode>3.5)
        {
            float r=length(i.data.xy);
            color.a*=smoothstep(1,.86,r)*lerp(1,smoothstep(.45,.85,r),saturate(i.data.w*4));color.rgb*=_Light.rgb;
        }
        else if(_Mode>2.5){color.a*=smoothstep(1,.1,abs(i.data.x))*smoothstep(1,.5,abs(i.data.y));color.rgb*=_Light.rgb;}
        else if(_Mode<.5)
        {
            // Two darker shoulders and a tread that does not print everywhere.
            float across=abs(i.data.x);
            color.a*=smoothstep(1,.8,across)*lerp(.72,1,smoothstep(.25,.7,across));
            color.a*=.72+.28*Noise(float2(i.data.x*5,i.data.y*3));
            color.rgb*=_Light.rgb;
        }
        else if(_Mode<1.5)
        {
            float turn=i.data.w;
            if(turn>=100)
            {
                // Tongues that lick upwards: wide at the foot, torn at the tip; bright without any lamp.
                float2 q=i.data.xy;float high=q.y*.5+.5,seed=turn-100;
                float lick=Noise(float2(q.x*2.2+seed*5,high*2.6-seed*3.1))*.62+Noise(float2(q.x*5.5-seed*3,high*5.5-seed*6.3))*.38;
                q.x+=(lick-.5)*1.1*high;
                float shape=1-abs(q.x)/max(.06,(1-high)*.85+.06),foot=smoothstep(0,.22,high);
                float heat=saturate(shape*1.25)*foot*saturate((1-high)*2.2+lick-.35);
                color.a*=smoothstep(.12,.7,heat);color.rgb*=.35+1.25*heat;
                float behind=LinearEyeDepth(LoadCameraDepth(i.position.xy),_ZBufferParams);
                color.a*=saturate((behind-i.position.w)*6)*saturate((i.position.w-.35)*1.5);
            }
            else if(turn>=0)
            {
                float r=length(i.data.xy);
                float cloud=Noise(i.data.xy*2.1+turn*3)*.65+Noise(i.data.xy*4.7+turn*7)*.35;
                color.a*=smoothstep(1,.15,r+(cloud-.5)*.55);
                // Fade where it meets the ground or the car.
                float behind=LinearEyeDepth(LoadCameraDepth(i.position.xy),_ZBufferParams);
                color.a*=saturate((behind-i.position.w)*3.5)*saturate((i.position.w-.35)*1.5);
                color.rgb*=_Light.rgb*(.8+.35*cloud);
            }
            else if(turn>-1.5)color.a*=smoothstep(1,.2,abs(i.data.x))*smoothstep(1,.7,abs(i.data.y));
            else
            {
                // Splinters, not squares.
                if(turn<-15){clip(1-i.data.y*i.data.y-abs(i.data.x)*(1.05+.25*i.data.y));color.rgb*=abs(i.data.x)<.07?1.35:.9+.2*frac(i.data.y*4+abs(i.data.x)*3);}
                else clip(1-i.data.y-abs(i.data.x+.5*sin(turn*5))*1.6);
                color.rgb*=_Light.rgb;
            }
        }
        else color.rgb*=_Light.rgb;
        return float4(color.rgb,saturate(color.a));
    }
    ENDHLSL
    SubShader
    {
        Tags{"RenderPipeline"="HDRenderPipeline" "RenderType"="Transparent" "Queue"="Transparent"}
        Pass
        {
            Name "ForwardOnly"
            Tags{"LightMode"="ForwardOnly"}
            Blend 0 SrcAlpha OneMinusSrcAlpha,One OneMinusSrcAlpha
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

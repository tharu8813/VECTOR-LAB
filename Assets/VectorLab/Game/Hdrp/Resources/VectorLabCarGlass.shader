// Windows and lamp covers of a car: dark glass with the sky in it, cracks that
// run out from where it was struck, and the pieces left in a broken frame.
// Texture coordinates: metres along and up the pane, distance from its edge,
// pane number (8 for a lamp cover). In rain, drops that show the scene upside
// down, wiped away in the fans of the wipers. On the inside the mist of CabinAir:
// it blurs and whitens the view, and clears where the defroster blows.
Shader "Hidden/VectorLab/CarGlass"
{
    Properties
    {
        _Light("Light",Float)=1
        _Inside("Inside",Float)=0
        _Water("Water",Float)=0
        _Falling("Falling",Float)=0
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    float _Light,_Inside,_Water,_Falling;int _VectorGlassReflectionSteps;
    // Mist on the windscreen in 12 by 6 fields from its lower edge, and on every window; the heated window and how warm it is.
    float _MistFront[72],_MistPane[8];float4 _MistAt;
    // Towards the sun, and how strong it is behind the glass.
    float4 _Glare;
    float4 _Wipe[2],_WipeAt;
    float _WipeFan[48];
    // The larger drops, and for every cell of the windows those that touch it: see GlassDrops.
    struct Drop{float2 at;float r,seed;float2 run;float way,next;};
    struct Cell{uint range;float swept;};
    StructuredBuffer<Drop> _Drops;StructuredBuffer<Cell> _Cells;StructuredBuffer<int> _Touching;
    float4 _DropPanes[8];float _DropRows[8];float _Blown,_Left;
    float4 _Panes[8];
    struct Attributes{float3 position:POSITION;float3 normal:NORMAL;float4 data:TEXCOORD0;};
    struct Varyings{float4 position:SV_POSITION;float3 world:TEXCOORD1;float3 normal:TEXCOORD2;float3 data:TEXCOORD0;nointerpolation float pane:TEXCOORD3;};
    Varyings Vert(Attributes i)
    {
        Varyings o;o.world=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(o.world);
        o.normal=TransformObjectToWorldNormal(i.normal);o.data=i.data.xyz;o.pane=i.data.w;return o;
    }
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
    // Water left at a place on the windscreen: xy on the pane.
    float Water(float2 p,int pane)
    {
        float wet=_Water;
        if(pane!=(int)_WipeAt.x||_WipeAt.y<=0)return wet;
        [unroll]for(int w=0;w<2;w++)
        {
            float2 d=float2(_Wipe[w].x-p.x,p.y-_Wipe[w].y);float r=length(d),s=(atan2(d.y,d.x)-_Wipe[w].w)/_WipeAt.y;
            float inside=smoothstep(_WipeAt.z*_Wipe[w].z-.003,_WipeAt.z*_Wipe[w].z+.003,r)*smoothstep(_Wipe[w].z+.002,_Wipe[w].z-.002,r)*step(0,s)*step(s,1);
            float at=saturate(s)*47;int a=(int)at;float left=lerp(_WipeFan[a],_WipeFan[min(47,a+1)],frac(at));
            wet=min(wet,lerp(wet,left,inside));
        }
        return wet;
    }
    // Slope of the drop at p and how much of the pixel it covers; seen from far
    // away, only their mean cover is left.
    float3 Drops(float2 p,float size,float wet,float seed,float wide)
    {
        float2 q=p/size,cell=floor(q);float far=saturate(wide/size*1.6-.35);float3 found=0;
        [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++)
        {
            float2 c=cell+float2(x,y);float name=Hash(c+seed),grown=saturate((wet*1.25-name)*3);
            if(grown<=0)continue;
            float r=(.16+.30*Hash(c+seed+19))*sqrt(grown);float2 d=q-c-.5-.7*(float2(Hash(c+seed+5),Hash(c+seed+11))-.5);
            d.y*=.86;d.x*=1+.35*(Hash(c+seed+31)-.5);
            float h=length(d)/max(r,1e-5);if(h<1&&h*r<1){float cover=smoothstep(1,.86,h);if(cover>found.z)found=float3(d/max(r,1e-5),cover);}
        }
        return float3(found.xy*(1-far),lerp(found.z,wet*.18,far));
    }
    // The larger drop at p, as above; w is how clean one of them has swept the glass.
    float4 Large(float2 p,int pane,float wide,float2 dx,float2 dy)
    {
        // Drops stand up from the glass: seen at a flat angle they are not as flat as marks on it.
        float lx=length(dx),ly=length(dy),thin=min(lx,ly)/max(max(lx,ly),1e-7),tall=max(pane==(int)_WipeAt.x?.44:.84,thin/(thin+.35*(1-thin)));float2 far=ly>lx?dy/max(ly,1e-7):dx/max(lx,1e-7);
        const float side=.015;float4 at=_DropPanes[pane];int columns=(int)at.z,rows=(int)_DropRows[pane],first=(int)at.w;
        float2 q=(p-at.xy)/side,s=q-.5,part=frac(s);int2 most=int2(columns,rows)-1,a=clamp((int2)floor(s),0,most),b=clamp((int2)floor(s)+1,0,most),c=clamp((int2)floor(q),0,most);
        float swept=lerp(lerp(_Cells[first+a.y*columns+a.x].swept,_Cells[first+a.y*columns+b.x].swept,part.x),lerp(_Cells[first+b.y*columns+a.x].swept,_Cells[first+b.y*columns+b.x].swept,part.x),part.y);
        if(wide>.006)return float4(0,0,0,swept);
        uint range=_Cells[first+c.y*columns+c.x].range,from=range>>8,n=min(range&255,20u);float3 found=0;
        [loop]for(uint k=0;k<n;k++)
        {
            Drop o=_Drops[_Touching[from+k]];float2 d=p-o.at;d-=far*dot(d,far)*(1-tall);float speed=length(o.run);
            float2 to=speed>.001?o.run/speed:float2(0,-1),over=float2(to.y,-to.x);
            float q1=min(1.8,speed*14),still=1-saturate(speed*25),behind=-dot(d,to),x=dot(d,over);
            // Hanging ones are never quite round; running ones are blunt in front and drawn out behind.
            float turn=atan2(d.y,d.x),r=o.r*(1+still*(.10*sin(2*turn+o.seed*40)+.07*sin(3*turn+o.seed*97)));
            float2 e=float2(x*(1+.25*q1+(behind>0?.5*q1*saturate(behind/(r*(1+q1))):0)),behind/(behind>0?1+q1:1+.1*q1));
            float rSafe=max(r,1e-5);
            float h=length(e)/rSafe;if(h>=1)continue;
            float cover=smoothstep(1,1-clamp(wide/rSafe,.14,1),h)*min(1,rSafe*rSafe/max(wide*wide,1e-12));
            if(cover>found.z)found=float3((over*e.x-to*e.y)/rSafe,cover);
        }
        return float4(found*float3(1,1,saturate((.006-wide)*500)),swept);
    }
    float Cloudy(float2 p){float2 c=floor(p),f=p-c;f*=f*(3-2*f);return lerp(lerp(Hash(c),Hash(c+float2(1,0)),f.x),lerp(Hash(c+float2(0,1)),Hash(c+1),f.x),f.y);}
    float Mist(float2 p,int pane)
    {
        if(_MistAt.x<.5)return 0;
        float m=_MistPane[pane];
        if(pane==(int)_WipeAt.x)
        {
            float4 at=_DropPanes[pane];float2 q=saturate((p-at.xy)/(float2(at.z,_DropRows[pane])*.015))*float2(12,6)-.5;q+=.35*(Cloudy(p*45)-.5);
            float2 f=frac(q);int2 most=int2(11,5),a=clamp((int2)floor(q),0,most),b=clamp((int2)floor(q)+1,0,most);
            m=lerp(lerp(_MistFront[a.y*12+a.x],_MistFront[a.y*12+b.x],f.x),lerp(_MistFront[b.y*12+a.x],_MistFront[b.y*12+b.x],f.x),f.y);
        }
        // Threads in the rear window clear their own surroundings first.
        else if(pane==(int)_MistAt.y)m*=lerp(1,smoothstep(.15,.95,abs(frac(p.y/.032)-.5)*2),_MistAt.z*step(.02,m));
        return saturate(m*(.86+.28*Cloudy(p*140)));
    }
    bool ReflectionDepth(float3 world,out float2 uv,out float rayDepth,out float delta)
    {
        float3 projected=ComputeNormalizedDeviceCoordinatesWithZ(world,UNITY_MATRIX_VP);
        uv=projected.xy;
        rayDepth=-TransformWorldToView(world).z;
        if(any(uv<=.001)||any(uv>=.999)||rayDepth<=0){delta=0;return false;}
        float sceneDepth=LinearEyeDepth(SampleCameraDepth(uv),_ZBufferParams);
        if(sceneDepth<=0||sceneDepth>=_ProjectionParams.z*.999){delta=0;return false;}
        delta=sceneDepth-rayDepth;
        return true;
    }
    float3 ScreenReflection(float3 origin,float3 direction,float3 fallback)
    {
        int steps=clamp(_VectorGlassReflectionSteps,0,32);
        if(steps==0)return fallback;
        const float maxDistance=50;
        float previousDistance=0,previousDelta=0;bool previousValid=false;
        [loop]for(int step=0;step<32;step++)
        {
            if(step>=steps)break;
            float fraction=(step+1)/(float)steps;
            float distance=.12+(maxDistance-.12)*fraction*fraction;
            float2 uv;float rayDepth,delta;
            if(!ReflectionDepth(origin+direction*distance,uv,rayDepth,delta))
            {previousValid=false;continue;}
            if(previousValid&&previousDelta>0&&delta<=0)
            {
                float low=previousDistance,high=distance;
                [unroll]for(int refine=0;refine<4;refine++)
                {
                    float middle=(low+high)*.5;float2 middleUv;float middleDepth,middleDelta;
                    if(ReflectionDepth(origin+direction*middle,middleUv,middleDepth,middleDelta)&&middleDelta>0)low=middle;
                    else high=middle;
                }
                float hitDistance=(low+high)*.5;
                if(!ReflectionDepth(origin+direction*hitDistance,uv,rayDepth,delta))return fallback;
                float thickness=max(.08,rayDepth*.01),gap=abs(delta);
                if(gap>thickness)return fallback;
                float edge=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));
                float confidence=saturate(edge*12)*(1-smoothstep(25,maxDistance,hitDistance))*(1-saturate(gap/thickness));
                return lerp(fallback,SampleCameraColor(uv,0),confidence);
            }
            previousDistance=distance;previousDelta=delta;previousValid=true;
        }
        return fallback;
    }
    float4 Frag(Varyings i):SV_Target0
    {
        float3 view=SafeNormalize(-i.world),normal=SafeNormalize(i.normal);normal*=dot(normal,view)<0?-1:1;
        float facing=saturate(dot(normal,view)),fresnel=.045+.955*pow(1-facing,5);
        float3 way=reflect(-view,normal);
        // Below the horizon stands the ground, darker than the sky.
        float3 sky=SampleSkyTexture(float3(way.x,max(way.y,.02),way.z),0,0).rgb*GetCurrentExposureMultiplier()*lerp(.35,1,saturate(way.y*4+.5));
        sky=Surrounding(i.world,way,sky);
        sky=ScreenReflection(i.world+normal*.04+way*.08,way,sky);
        float tint=lerp(.50,.06,_Inside),white=0;fresnel*=lerp(1,.22,_Inside);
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
        if(pane<8&&(_Water>.01||_Left>.5))
        {
            float2 p=i.data.xy;float wet=Water(p,pane);
            // Glass that is seen at a flat angle is wide only one way: the area of a pixel counts.
            float wide=sqrt(length(ddx(p))*length(ddy(p)));
            float4 large=Large(p,pane,wide,ddx(p),ddy(p));
            // The fine ones are taken along by those that run, and blown off at speed.
            float3 drop=Drops(p,.0055,wet*(1-.85*large.w)*(1-.35*_Blown),3,wide);
            if(large.z>drop.z*.4)drop=large.xyz;
            // A thin film still bends the view a little between the drops.
            float2 screen=i.position.xy*_ScreenSize.zw,bend=drop.xy*drop.z*float2(-.045,.075)*(_Inside>.5?1:.5);
            bend+=wet*.0035*float2(sin(p.y*190+3*sin(p.x*90)),sin(p.x*170+3*sin(p.y*80)));
            float3 seen=SampleCameraColor(saturate(screen+bend),drop.z>.05?1.5:wet*1.2).rgb;
            float rim=smoothstep(.55,1,length(drop.xy))*drop.z,spark=smoothstep(.35,.05,length(drop.xy-float2(-.32,.42)))*drop.z;
            float3 water=seen*(1-.6*rim)*(1-tint*.6)+(sky*.10+.10*_Light)*spark+sky*fresnel*.5;
            float cover=saturate(max(drop.z,wet*.55*(1-saturate(wide*300))));
            color=lerp(color,water,cover);alpha=lerp(alpha,1,cover);
        }
        float mist=pane<8?Mist(i.data.xy,pane)*lerp(.6,1,_Inside):0;
        if(mist>.004)
        {
            float2 screen=i.position.xy*_ScreenSize.zw;
            float3 behind=SampleCameraColor(screen,lerp(1,4.6,mist)).rgb,around=SampleCameraColor(screen,6.5).rgb;
            float3 dull=lerp(behind,around*.8+float3(.17,.18,.19)*_Light,.62*mist);float share=.96*smoothstep(0,.45,mist);
            color=lerp(color,dull,share);alpha=lerp(alpha,1,share);
        }
        if(_Glare.w>0&&_Inside>.5&&pane<8)
        {
            // Dust, water and mist on the glass light up around a sun that shines in the driver's face.
            float toward=saturate(dot(-view,_Glare.xyz));color+=float3(1,.90,.74)*_Glare.w*(.5*pow(toward,60)+.12*pow(toward,9))*(1+1.2*mist+.6*_Water);
        }
        color=lerp(color,float3(.62,.70,.72)*_Light,white*.8);alpha=lerp(alpha,.92,white);
        color=any(!isfinite(color))?0:clamp(color,0,65000);
        return float4(color,saturate(alpha));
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

// The inside of a shop. The light of its lamps was worked out with the shape and comes with the picture
// coordinates; the street adds nothing to it.
Shader "Hidden/VectorLab/ShopRoom"
{
    Properties
    {
        _MainTex("Picture",2D)="white"{}
        _Glow("Glow",Float)=.4
        // Photographed surfaces by layer: boards, laminate, granite tiles, terrazzo, plaster, long tiles, rubber, brick. See tools/RoomImport.
        _Surfaces("Surfaces",2DArray)="grey"{}
        _SurfaceBumps("Surface normals",2DArray)="bump"{}
        _SurfaceMasks("Surface masks",2DArray)="grey"{}
        // Furniture and fittings: pictures two further along, those with holes four.
        _Things("Things",2D)="grey"{}
        _ThingBumps("Thing normals",2D)="bump"{}
        _ThingMasks("Thing masks",2D)="grey"{}
        // 1 where the picture is Goods.png, whose cells tell what a thing is made of.
        _Sorted("Sorted",Float)=0
        [HideInInspector] _InvPrimScale("Fade",Vector)=(1,1,0,0)
    }
    HLSLINCLUDE
    #pragma target 4.5
    #pragma only_renderers d3d11 vulkan
    #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/NormalBuffer.hlsl"
    TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
    CBUFFER_START(UnityPerMaterial)
    float _Glow,_Sorted;
    float4 _InvPrimScale;
    CBUFFER_END
    void ShopFadeClip(float2 posSS)
    {
        float f=saturate(_InvPrimScale.x);
        if(f>=.999)return;
        if(f<=.001)clip(-1);
        float ign=frac(52.9829189*frac(dot(floor(posSS),float2(.06711056,.00583715))));
        clip(f-ign-.0005);
    }
    TEXTURE2D_ARRAY(_Surfaces);SAMPLER(sampler_Surfaces);TEXTURE2D_ARRAY(_SurfaceBumps);TEXTURE2D_ARRAY(_SurfaceMasks);
    TEXTURE2D(_Things);TEXTURE2D(_ThingBumps);TEXTURE2D(_ThingMasks);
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
    struct Varyings{float4 position:SV_POSITION;float3 mark:TEXCOORD0;float3 normal:TEXCOORD1;float3 place:TEXCOORD2;float3 own:TEXCOORD3;float3 ownNormal:TEXCOORD4;};
    Varyings Vert(Attributes i){Varyings o;float3 w=TransformObjectToWorld(i.position);o.position=TransformWorldToHClip(w);o.place=GetAbsolutePositionWS(w);o.mark=i.mark;o.own=i.position;o.ownNormal=i.normal;o.normal=TransformObjectToWorldNormal(i.normal);return o;}
    float4 Picture(Varyings i)
    {
        if(i.mark.x>1.5){float2 uv=float2(frac(i.mark.x*.5)*2,i.mark.y);if(i.mark.x>3.5)clip(SAMPLE_TEXTURE2D(_ThingMasks,sampler_MainTex,uv).b-.4);return SAMPLE_TEXTURE2D_BIAS(_Things,sampler_MainTex,uv,-.4);}
        float4 c=SAMPLE_TEXTURE2D_BIAS(_MainTex,sampler_MainTex,i.mark.xy,-.4);clip(c.a-.45);return c;}
    // What the sheet's cells are made of: layer, metres of one picture, how strong its pattern is, how much it shines. Layer below zero: none.
    static const float4 Made[16]={float4(0,1.7,.9,.50),float4(2,1.8,.55,.80),float4(2,1.8,.7,.82),float4(3,2.0,.9,.72),float4(4,1.6,.28,.12),float4(4,1.6,.28,.12),float4(0,1.7,.9,.55),float4(5,1.27,.9,.72),
        float4(-1,1,0,.10),float4(6,2.0,.4,.15),float4(4,2.4,.35,.30),float4(1,1.7,.8,.48),float4(6,2.0,.3,.35),float4(-1,1,0,.62),float4(7,1.4,.9,.12),float4(-1,1,0,.25)};
    // Compressed normals lie in red and green or in alpha and green.
    float3 Bump(float4 p){float2 xy=float2(p.r*p.a,p.g)*2-1;return float3(xy*.9,sqrt(max(.01,1-dot(xy,xy))));}
    struct Look{float3 colour,normal;float gloss,metal,shade;};
    Look Seen(Varyings i,float3 sheet)
    {
        Look l;l.colour=sheet;l.normal=normalize(i.ownNormal);l.gloss=.42;l.metal=0;l.shade=1;if(_Sorted<.5){l.gloss=.55;return l;}
        if(i.mark.x>1.5)
        {
            float2 uv=float2(frac(i.mark.x*.5)*2,i.mark.y);float3 mask=SAMPLE_TEXTURE2D(_ThingMasks,sampler_MainTex,uv).rgb;l.shade=mask.r;l.gloss=saturate(1-mask.g);l.metal=i.mark.x>3.5?0:mask.b*.85;
            // Along the picture as it lies on the shape, found from how both change across the screen.
            float3 px=ddx(i.own),py=ddy(i.own);float2 ux=ddx(uv),uy=ddy(uv);float3 ax=cross(py,l.normal),ay=cross(l.normal,px);float3 t=ax*ux.x+ay*uy.x,b=ax*ux.y+ay*uy.y;float most=rsqrt(max(1e-20,max(dot(t,t),dot(b,b))));
            float3 bump=Bump(SAMPLE_TEXTURE2D(_ThingBumps,sampler_MainTex,uv));l.normal=normalize((t*bump.x+b*bump.y)*most+l.normal*bump.z);return l;
        }
        float2 at=float2(i.mark.x*8,(1-i.mark.y)*8);int cell=(int)clamp(floor(at.x),0,7)+8*(int)clamp(floor(at.y),0,7);
        if(cell==63)
        {
            int ink=(int)clamp(floor(frac(at.x)*8),0,7)+8*(int)clamp(floor(frac(at.y)*8),0,7);bool metal=ink==40||ink==43||ink==44;
            l.metal=metal?1:0;l.gloss=metal?.74:ink<16&&ink>7?.40:ink==7||ink==47?.55:.46;return l;
        }
        if(cell>15){l.gloss=.50;return l;}
        float4 m=Made[cell];l.gloss=m.w;l.metal=cell==13?1:0;if(m.x<0)return l;
        // Laid over the shape in metres of the room itself, so that a train takes it along.
        float3 n=l.normal,a=abs(n),t,b;float2 uv;
        if(a.y>=a.x&&a.y>=a.z){uv=i.own.xz;t=float3(1,0,0);b=float3(0,0,1);}else if(a.x>a.z){uv=i.own.zy;t=float3(0,0,1);b=float3(0,1,0);}else{uv=i.own.xy;t=float3(1,0,0);b=float3(0,1,0);}
        uv/=m.y;float3 pattern=SAMPLE_TEXTURE2D_ARRAY(_Surfaces,sampler_Surfaces,uv,m.x).rgb,mask=SAMPLE_TEXTURE2D_ARRAY(_SurfaceMasks,sampler_Surfaces,uv,m.x).rgb;
        // The colour of the whole cell, with the pattern of the photograph over it: .216 is the middle grey it was evened out to.
        float3 whole=SAMPLE_TEXTURE2D_LOD(_MainTex,sampler_MainTex,float2((cell%8+.5)/8,1-(cell/8+.5)/8),8).rgb;
        l.colour=whole*lerp(1,pattern/.216,m.z);l.shade=lerp(1,mask.r,.8);l.gloss=saturate(m.w+(.45-mask.g)*.35);
        float3 bump=Bump(SAMPLE_TEXTURE2D_ARRAY(_SurfaceBumps,sampler_Surfaces,uv,m.x));if(m.x==4)bump=float3(bump.xy*.3,1);l.normal=normalize(t*bump.x+b*bump.y+n*bump.z);return l;
    }
    // What a smooth surface sees of the room: rows of lamps on the ceiling, bright walls, a dim floor. Not the room itself, which nobody misses
    // in a floor or a rail; in the room's own metres, with the ceiling at three.
    float3 Around(float3 own,float3 way,float rough,float light)
    {
        float up=smoothstep(-.35,.35,way.y);float3 seen=lerp(float3(.30,.29,.28),float3(.62,.62,.62),up)*light;
        if(way.y>.03)
        {
            float far=max(.2,3-own.y)/way.y;float2 at=own.xz+way.xz*far;float soft=.05+rough*(.25+far*.55);
            float row=abs(frac(at.y/2.4+.25)-.5)*2.4,piece=abs(frac(at.x/1.8)-.5)*1.8;float lamp=(1-smoothstep(.13-soft*.5,.13+soft,row))*(1-smoothstep(.62-soft*.5,.62+soft,piece));
            seen+=lamp*light*9/(1+soft*3.2)*exp(-far*.07);
        }
        return seen;
    }
    void Depth(Varyings i,out float4 buffer:SV_Target0)
    {ShopFadeClip(i.position.xy);Picture(i);NormalData d;ZERO_INITIALIZE(NormalData,d);d.normalWS=normalize(i.normal);d.perceptualRoughness=.8;EncodeIntoNormalBuffer(d,buffer);}
    // The room uses its own forward lighting. Trace towards the broad ceiling
    // light in the opaque depth buffer, including seats, props and moving doors.
    float CeilingShadow(Varyings i,float3 n)
    {
        float ao=saturate(LOAD_TEXTURE2D_X(_AmbientOcclusionTexture,uint2(i.position.xy)).r);
        float ambient=1-.62*ao;
        float3 start=GetCameraRelativePositionWS(i.place)+n*.018;
        float4 origin=TransformWorldToHClip(start);
        float weight=(1-smoothstep(8,16,origin.w))*smoothstep(-.4,.3,n.y);
        if(weight<=0 || unity_OrthoParams.w>.5)return ambient;

        float4 ray=mul(UNITY_MATRIX_VP,float4(float3(0,1,0)+n*.32,0));
        float blocked=0;
        [unroll] for(int k=1;k<=10;k++)
        {
            float t=k*(.028+.006*k);
            float4 projected=origin+ray*t;
            if(projected.w<=_ProjectionParams.y)break;
            float2 uv=projected.xy/projected.w*float2(.5,-.5)+.5;
            float border=min(min(uv.x,uv.y),min(1-uv.x,1-uv.y));
            if(border<=0)break;
            float depth=LinearEyeDepth(LoadCameraDepth(uint2(uv*_ScreenSize.xy)),_ZBufferParams);
            // Reject unrelated foreground surfaces. Accumulate partial coverage
            // so a single thin edge cannot cast a solid stripe.
            float gap=projected.w-depth;
            float hit=smoothstep(.012,.055,gap)*(1-smoothstep(.14,.38,gap));
            blocked+=hit*saturate(border*18)*(1-t);
        }
        return ambient*(1-.34*weight*(1-exp2(-blocked*.85)));
    }
    float4 Frag(Varyings i):SV_Target0
    {
        ShopFadeClip(i.position.xy);
        // The same as in the pictures of these rooms: tools/ShopRooms.
        float3 picture=Picture(i).rgb,c=picture*i.mark.z*.8;
        // What shines by itself takes no shadow and mirrors nothing.
        if(i.mark.z<1.35)
        {
            float3 normalWS=normalize(i.normal);
            float dark=_VectorShades>.5?Shadow(i.place,normalWS):1;
            dark*=CeilingShadow(i,normalWS);
            Look l=Seen(i,picture);float light=i.mark.z*.8*dark;
            // The light worked out for the flat face, bent by the pattern: most of it comes from above.
            float3 n=normalize(i.ownNormal),down=normalize(n*.55+float3(0,1,0));float bent=clamp((.35+saturate(dot(l.normal,down)))/(.35+saturate(dot(n,down))),.5,1.5);
            float3 eye=TransformWorldToObject(GetCameraRelativePositionWS(_WorldSpaceCameraPos_Internal));float3 v=normalize(i.own-eye),r=reflect(v,l.normal);
            float rough=1-l.gloss;rough*=rough;float facing=saturate(-dot(v,l.normal)),edge=pow(1-facing,5);
            float3 base=lerp(float3(.05,.05,.05),l.colour,l.metal);float3 mirror=base+(max(base,l.gloss.xxx)-base)*edge*l.gloss;
            c=l.colour*light*bent*l.shade*(1-l.metal*.62)+Around(i.own,r,rough,light)*mirror*l.shade*lerp(1,1.15,l.metal);
        }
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

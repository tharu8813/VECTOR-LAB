// Mask map of a road between dry and soaked, drawn into a texture. The picture
// has 0 in blue and a high alpha where puddles stand, 1 in blue elsewhere.
// _Wet: film on the road, water in the puddles, smoothness of the dry road.
Shader "Hidden/VectorLab/WetRoad"
{
    Properties{_MainTex("Soaked",2D)="white"{}}
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;float4 _Wet;
            struct Varyings{float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            Varyings Vert(appdata_img i){Varyings o;o.position=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord;return o;}
            float4 Frag(Varyings i):SV_Target
            {
                float4 soaked=tex2D(_MainTex,i.uv);float deep=1-soaked.b;
                // A puddle grows from its middle and shrinks back to it.
                float filled=smoothstep(1-_Wet.y,1.35-_Wet.y,deep*1.02+.34*_Wet.y);
                float share=lerp(_Wet.x,1,filled*deep)*lerp(1,max(_Wet.x*.7,filled),deep);
                return float4(soaked.rg,lerp(1,soaked.b,filled),lerp(_Wet.z,soaked.a,share));
            }
            ENDHLSL
        }
    }
}

// A picture of a broadcast out of its brightness and its two colours (BT.709, 16 to 235).
Shader "Hidden/VectorLab/Tv"
{
    Properties{_MainTex("Brightness",2D)="black"{} _Colour("Colours",2D)="gray"{}}
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Colour;float4 _Part;
            struct Varyings{float4 position:SV_POSITION;float2 uv:TEXCOORD0;};
            // The first row of the picture is the uppermost one.
            Varyings Vert(appdata_img i){Varyings o;o.position=UnityObjectToClipPos(i.vertex);o.uv=float2(i.texcoord.x*_Part.x,(1-i.texcoord.y)*_Part.y);return o;}
            float4 Frag(Varyings i):SV_Target
            {
                float y=1.1644*(tex2D(_MainTex,i.uv).r-.0627);float2 c=tex2D(_Colour,i.uv).rg-.502;
                float3 rgb=saturate(float3(y+1.7927*c.y,y-.2132*c.x-.5329*c.y,y+2.1124*c.x));
                return float4(GammaToLinearSpace(rgb),1);
            }
            ENDHLSL
        }
    }
}

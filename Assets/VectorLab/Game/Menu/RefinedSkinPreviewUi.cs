#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Colours, type and small drawing helpers shared by the menus and the
    // instruments. Lengths are in units of a 1280 x 720 window.
    public sealed partial class RefinedSkinPreview
    {
        private static readonly Color UiInk=new Color(.067f,.082f,.106f),UiPanel=new Color(.067f,.082f,.106f,.9f),UiText=new Color(.95f,.94f,.92f),
            UiMuted=new Color(.66f,.69f,.73f),UiFaint=new Color(1,1,1,.3f),UiLine=new Color(1,1,1,.09f),UiMark=new Color(1,.78f,.17f),
            UiSerious=new Color(1,.33f,.27f),UiCaution=new Color(1,.62f,.2f),UiGood=new Color(.38f,.85f,.5f),UiLight=new Color(.35f,.9f,.45f);
        // Order of the pictures made by tools/UiIcons/icons.cjs.
        private enum UiIcon { Lights, Parking, Abs, Traction, Stability, Engine, Heat, Brakes, Wheel, Drift, Warning, Sound, Silent, Camera, Sun, Mark,
            Wipers, HighBeam, Horn, Hazards, Ignition, Lever, SignalLeft, SignalRight, Fuel }
        private const int IconColumns=4,IconRows=6;
        private Font menuFont,numberFont;
        private GUIStyle menuTitle,menuHeading,menuLabel,menuValue,menuSmall,menuCard,menuRight,menuKey,speedStyle,bigStyle,stateStyle,gearStyle,dialStyle,unitStyle;
        private float menuScale;
        private Texture2D uiIcons,uiFade,uiRise,uiNeedle;
        private Rect Scaled(float x,float y,float w,float h)=>new Rect(Mathf.Round(x*menuScale),Mathf.Round(y*menuScale),Mathf.Round(w*menuScale),Mathf.Round(h*menuScale));
        private float UiWidth=>Screen.width/menuScale;
        private float UiHeight=>Screen.height/menuScale;
        private void PrepareMenuStyles()
        {
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f)*(menu!=null&&(menu.Open||menuLoad!=null)?Mathf.Min(GameSettings.MostMenuScale,gameSettings.UiScale):gameSettings.UiScale);
            if(menuTitle!=null&&scale==menuScale)return;
            menuScale=scale;
            // The system's Korean face; Unity's own font falls back to it elsewhere.
            if(menuFont==null)menuFont=Font.CreateDynamicFontFromOSFont(new[]{"Malgun Gothic","Segoe UI","Arial"},20);
            // The face of road signs and instrument dials.
            if(numberFont==null)numberFont=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Malgun Gothic","Arial"},20);
            GUIStyle Style(int size,TextAnchor anchor,FontStyle face=FontStyle.Normal,bool number=false)
            {
                var style=new GUIStyle(GUI.skin.label){font=number?numberFont:menuFont,fontSize=Mathf.Max(8,Mathf.RoundToInt(size*menuScale)),fontStyle=face,alignment=anchor,
                    wordWrap=false,clipping=TextClipping.Overflow,padding=new RectOffset()};
                style.normal.textColor=style.hover.textColor=Color.white;return style;
            }
            menuTitle=Style(38,TextAnchor.MiddleLeft,FontStyle.Bold,true);menuHeading=Style(26,TextAnchor.MiddleLeft,FontStyle.Bold);
            menuCard=Style(22,TextAnchor.MiddleLeft,FontStyle.Bold);menuLabel=Style(17,TextAnchor.MiddleLeft);menuValue=Style(17,TextAnchor.MiddleCenter);
            menuSmall=Style(15,TextAnchor.UpperLeft);menuSmall.wordWrap=true;menuRight=Style(17,TextAnchor.MiddleRight);menuKey=Style(13,TextAnchor.MiddleCenter);
            bigStyle=Style(66,TextAnchor.MiddleRight,FontStyle.Normal,true);stateStyle=Style(13,TextAnchor.MiddleCenter);speedStyle=Style(46,TextAnchor.MiddleCenter,FontStyle.Normal,true);gearStyle=Style(30,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            dialStyle=Style(13,TextAnchor.MiddleCenter,FontStyle.Normal,true);unitStyle=Style(12,TextAnchor.MiddleCenter);
            PrepareDials();
        }
        private void PrepareUiPictures()
        {
            if(uiFade!=null)return;
            uiFade=new Texture2D(64,1,TextureFormat.RGBA32,false,true){name="Fade",wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++){float t=1-i/63f;uiFade.SetPixel(i,0,new Color(1,1,1,t*t*(3-2*t)));}
            uiFade.Apply();
            uiRise=new Texture2D(1,64,TextureFormat.RGBA32,false,true){name="Rise",wrapMode=TextureWrapMode.Clamp};
            for(int i=0;i<64;i++)uiRise.SetPixel(0,i,uiFade.GetPixel(i,0));
            uiRise.Apply();
            var file=Resources.Load<TextAsset>("VectorLabIcons");
            if(file==null)return;
            uiIcons=new Texture2D(2,2,TextureFormat.RGBA32,true){name="Icons",wrapMode=TextureWrapMode.Clamp};
            uiIcons.LoadImage(file.bytes);Resources.UnloadAsset(file);
        }
        // Text comes out darker than boxes of the same colour, because only boxes are drawn in the display's own scale.
        private static void UiLabel(Rect area,string text,GUIStyle style,Color color)=>HudLabel(area,text,style,color.gamma);
        private static void UiRound(Rect area,Color color,float radius)=>
            GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
        private void UiBox(float x,float y,float w,float h,Color color,float radius=6)=>UiRound(Scaled(x,y,w,h),color,radius*menuScale);
        private void UiOutline(float x,float y,float w,float h,Color color,float radius=6,float line=1.5f)=>
            GUI.DrawTexture(Scaled(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,Mathf.Max(1,line*menuScale),radius*menuScale);
        // Dark at the left, nothing at the right.
        private void UiShade(Rect area,float strength)
        {
            var old=GUI.color;GUI.color=new Color(UiInk.r,UiInk.g,UiInk.b,strength);
            GUI.DrawTextureWithTexCoords(area,uiFade,new Rect(0,0,1,1));GUI.color=old;
        }
        // Dark at the foot of the screen, nothing above.
        private void UiShadeUp(Rect area,float strength)
        {
            var old=GUI.color;GUI.color=new Color(UiInk.r,UiInk.g,UiInk.b,strength);GUI.DrawTexture(area,uiRise);GUI.color=old;
        }
        private void UiPicture(UiIcon icon,float x,float y,float size,Color color)
        {
            if(icon==UiIcon.Fuel)
            {
                // A pump: body, window, foot, hose.
                void Bar(float a,float b,float c,float d,Color k)=>UiBox(x+a*size,y+b*size,c*size,d*size,k,size*.05f);
                Bar(.16f,.10f,.46f,.80f,color);Bar(.25f,.19f,.28f,.22f,UiInk);Bar(.08f,.84f,.62f,.09f,color);Bar(.68f,.40f,.08f,.42f,color);Bar(.68f,.76f,.20f,.07f,color);Bar(.81f,.28f,.08f,.54f,color);Bar(.72f,.22f,.12f,.08f,color);return;
            }
            if(uiIcons==null)return;
            int at=(int)icon;var old=GUI.color;GUI.color=color;
            GUI.DrawTextureWithTexCoords(Scaled(x,y,size,size),uiIcons,new Rect(at%IconColumns/(float)IconColumns,1-(at/IconColumns+1)/(float)IconRows,1f/IconColumns,1f/IconRows));
            GUI.color=old;
        }
        // A key as a small cap with what it does beside it; gives back where the next may begin.
        private float UiKey(float x,float y,string key,string text)
        {
            float cap=Mathf.Max(26,menuKey.CalcSize(new GUIContent(key)).x/menuScale+14);
            UiBox(x,y,cap,24,new Color(1,1,1,.13f),5);UiOutline(x,y,cap,24,new Color(1,1,1,.28f),5,1);
            UiLabel(Scaled(x,y,cap,23),key,menuKey,UiText);
            float width=menuLabel.CalcSize(new GUIContent(text)).x/menuScale*.86f;
            var small=menuSmall.alignment;menuSmall.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+cap+8,y,width+40,24),text,menuSmall,UiMuted);menuSmall.alignment=small;
            return x+cap+8+width+22;
        }
        private void ReleaseUi()
        {
            ReleaseMap();ReleaseCircuitMap();ReleaseMusic();ReleaseGuideVoice();
            menuTitle=null;
            foreach(var item in new UnityEngine.Object[]{menuFont,numberFont,uiIcons,uiFade,uiRise,uiNeedle,speedDial,revDial,clusterPicture,middlePicture})if(item!=null)Destroy(item);
            menuFont=numberFont=null;uiIcons=uiFade=uiRise=uiNeedle=speedDial=revDial=null;clusterPicture=middlePicture=null;
        }
    }
}
#endif

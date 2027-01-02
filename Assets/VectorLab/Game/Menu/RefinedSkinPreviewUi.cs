#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Colours, type and small drawing helpers shared by the menus and the
    // instruments. Lengths are in units of a 1280 x 720 window.
    public sealed partial class RefinedSkinPreview
    {
        private static readonly Color UiInk=new Color(.036f,.039f,.044f),UiPanel=new Color(.036f,.039f,.044f,.80f),UiText=new Color(.96f,.955f,.94f),
            UiMuted=new Color(.68f,.69f,.70f),UiFaint=new Color(1,1,1,.3f),UiLine=new Color(1,1,1,.12f),UiMark=new Color(.98f,.74f,.16f),
            UiSerious=new Color(1,.33f,.27f),UiCaution=new Color(1,.62f,.2f),UiGood=new Color(.38f,.85f,.5f),UiLight=new Color(.35f,.9f,.45f);
        // Order of the pictures made by tools/UiIcons/icons.cjs.
        private enum UiIcon { Lights, Parking, Abs, Traction, Stability, Engine, Heat, Brakes, Wheel, Drift, Warning, Sound, Silent, Camera, Sun, Mark,
            Wipers, HighBeam, Horn, Hazards, Ignition, Lever, SignalLeft, SignalRight, Fuel }
        private const int IconColumns=4,IconRows=6;
        private Font menuFont,numberFont;
        // Everything drawn with these helpers fades with it.
        private static float uiAlpha=1;
        private GUIStyle titleStyle,placeStyle,rowStyle,smallRight,stateLeft,logoStyle,gearLarge;
        private GUIStyle menuTitle,menuHeading,menuLabel,menuValue,menuSmall,menuCard,menuRight,menuKey,speedStyle,bigStyle,stateStyle,gearStyle,dialStyle,unitStyle;
        private readonly GUIContent uiScratch=new GUIContent();
        private readonly Dictionary<char,string> uiCharStrings=new Dictionary<char,string>(128);
        private readonly Dictionary<(string Text,int StyleId,int WidthPx),string> uiFitCache=new Dictionary<(string,int,int),string>(256);
        private GUIContent UiContent(string text){uiScratch.text=text??"";return uiScratch;}
        private string UiChar(char c){if(!uiCharStrings.TryGetValue(c,out var s)){if(uiCharStrings.Count>512)uiCharStrings.Clear();s=c.ToString();uiCharStrings[c]=s;}return s;}
        private float UiCalcWidth(GUIStyle style,string text)=>style.CalcSize(UiContent(text)).x;
        private float UiCalcHeight(GUIStyle style,string text,float widthPx)=>style.CalcHeight(UiContent(text),widthPx);
        private string FitCached(string text,GUIStyle style,float widthPx)
        {
            if(string.IsNullOrEmpty(text)||widthPx<=4)return text??"";
            int px=Mathf.RoundToInt(widthPx);
            var key=(text,style.GetHashCode(),px);
            if(uiFitCache.TryGetValue(key,out var cached))return cached;
            string result=text;
            if(UiCalcWidth(style,text)>widthPx)
            {
                int lo=1,hi=text.Length;
                while(lo<hi)
                {
                    int m=(lo+hi+1)/2;
                    if(UiCalcWidth(style,text.Substring(0,m).TrimEnd()+"…")<=widthPx)lo=m;
                    else hi=m-1;
                }
                result=text.Substring(0,lo).TrimEnd()+"…";
            }
            if(uiFitCache.Count>=512)uiFitCache.Clear();
            uiFitCache[key]=result;
            return result;
        }
        private float menuScale;
        private Texture2D uiIcons,uiFade,uiRise,uiNeedle,uiSoft;
        // On a map that glides, signs glide with it: put on whole pixels, each would tremble by itself.
        private bool uiGlides;
        private Rect Scaled(float x,float y,float w,float h)=>uiGlides?new Rect(x*menuScale,y*menuScale,w*menuScale,h*menuScale):new Rect(Mathf.Round(x*menuScale),Mathf.Round(y*menuScale),Mathf.Round(w*menuScale),Mathf.Round(h*menuScale));
        private float UiWidth=>Screen.width/menuScale;
        private float UiHeight=>Screen.height/menuScale;
        private void PrepareMenuStyles()
        {
            float scale=Mathf.Max(.1f,Mathf.Min(Screen.width/1280f,Screen.height/720f)*(menu!=null&&(menu.Open||curtain.Now==SceneCurtain.Phase.Held)?Mathf.Min(GameSettings.MostMenuScale,gameSettings.UiScale):gameSettings.UiScale));
            if(menuTitle!=null&&scale==menuScale)return;
            menuScale=scale;
            uiFitCache.Clear();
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
            gearLarge=Style(34,TextAnchor.MiddleLeft,FontStyle.Normal,true);bigStyle=Style(74,TextAnchor.MiddleRight,FontStyle.Normal,true);stateStyle=Style(13,TextAnchor.MiddleCenter);speedStyle=Style(46,TextAnchor.MiddleCenter,FontStyle.Normal,true);gearStyle=Style(30,TextAnchor.MiddleCenter,FontStyle.Bold,true);
            dialStyle=Style(13,TextAnchor.MiddleCenter,FontStyle.Normal,true);unitStyle=Style(12,TextAnchor.MiddleCenter);
            titleStyle=Style(40,TextAnchor.MiddleLeft,FontStyle.Normal,true);placeStyle=Style(46,TextAnchor.MiddleLeft,FontStyle.Bold);rowStyle=Style(20,TextAnchor.MiddleLeft);smallRight=Style(13,TextAnchor.MiddleRight);stateLeft=Style(13,TextAnchor.MiddleLeft);logoStyle=Style(20,TextAnchor.MiddleLeft,FontStyle.Normal,true);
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
            // A shadow with no edge, for figures that stand on the picture itself.
            uiSoft=new Texture2D(64,64,TextureFormat.RGBA32,false,true){name="Soft",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)for(int x=0;x<64;x++){float u=(x+.5f)/32-1,v=(y+.5f)/32-1,t=Mathf.Clamp01(1-Mathf.Sqrt(u*u+v*v));uiSoft.SetPixel(x,y,new Color(1,1,1,t*t*(3-2*t)));}
            uiSoft.Apply();
            var file=Resources.Load<TextAsset>("VectorLabIcons");
            if(file==null)return;
            uiIcons=new Texture2D(2,2,TextureFormat.RGBA32,true){name="Icons",wrapMode=TextureWrapMode.Clamp};
            uiIcons.LoadImage(file.bytes);Resources.UnloadAsset(file);
        }
        // Vulkan HDRP IMGUI renders onto an sRGB-converted surface where double-gamma washes out text and dark panels.
        // Lazy-cached because Unity forbids SystemInfo.graphicsDeviceType inside MonoBehaviour type initializers.
        private static bool? uiVulkanCached;
        private static bool UiVulkan=>uiVulkanCached??(uiVulkanCached=SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Vulkan).Value;
        // Text comes out darker than boxes of the same colour on D3D12/D3D11, because only boxes are drawn in the display's own scale.
        private static void UiLabel(Rect area,string text,GUIStyle style,Color color){if(!UiVulkan)color=color.gamma;color.a*=uiAlpha;if(color.a>.004f)HudLabel(area,text,style,color);}
        // On the picture itself, with nothing behind: a little of its own shadow keeps it readable on snow and sky.
        private void UiOver(Rect area,string text,GUIStyle style,Color color)
        {
            float d=Mathf.Max(1,menuScale);var dark=new Color(0,0,0,.55f*color.a);
            UiLabel(new Rect(area.x+d,area.y+d,area.width,area.height),text,style,dark);UiLabel(area,text,style,color);
        }
        // Letters with air between them (zero per-char GC via cached strings & scratch GUIContent).
        private float TrackedWidth(string text,GUIStyle style,float gap){float x=0;foreach(char c in text)x+=c==' '?style.fontSize/menuScale*.32f+gap:UiCalcWidth(style,UiChar(c))/menuScale+gap;return x;}
        private void UiTracked(float x,float y,float h,string text,GUIStyle style,Color color,float gap)
        {foreach(char c in text){string one=UiChar(c);if(c!=' ')UiLabel(Scaled(x,y,60,h),one,style,color);x+=c==' '?style.fontSize/menuScale*.32f+gap:UiCalcWidth(style,one)/menuScale+gap;}}
        private static void UiRound(Rect area,Color color,float radius)
        {if(UiVulkan)color=new Color(Mathf.GammaToLinearSpace(color.r),Mathf.GammaToLinearSpace(color.g),Mathf.GammaToLinearSpace(color.b),color.a);color.a*=uiAlpha;if(color.a>.004f)GUI.DrawTexture(area,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);}
        // Panels have crisp corners; only what is meant to be round is round.
        private static float Corner(float w,float h,float radius)=>radius>=Mathf.Min(w,h)*.45f?radius:Mathf.Min(radius,3);
        private void UiBox(float x,float y,float w,float h,Color color,float radius=3)=>UiRound(Scaled(x,y,w,h),color,Corner(w,h,radius)*menuScale);
        private void UiShadow(float x,float y,float w,float h,float strength)
        {var old=GUI.color;GUI.color=new Color(.01f,.011f,.013f,strength*uiAlpha);GUI.DrawTexture(Scaled(x,y,w,h),uiSoft);GUI.color=old;}
        // Light that dies away to the right, behind the row in focus.
        private void UiGlow(float x,float y,float w,float h,Color color)
        {var old=GUI.color;color.a*=uiAlpha;GUI.color=color;GUI.DrawTexture(Scaled(x,y,w,h),uiFade);GUI.color=old;}
        private void UiOutline(float x,float y,float w,float h,Color color,float radius=3,float line=1f)
        {if(UiVulkan)color=new Color(Mathf.GammaToLinearSpace(color.r),Mathf.GammaToLinearSpace(color.g),Mathf.GammaToLinearSpace(color.b),color.a);color.a*=uiAlpha;if(color.a>.004f)GUI.DrawTexture(Scaled(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,Mathf.Max(1,line*menuScale),Corner(w,h,radius)*menuScale);}
        // Dark at the left, nothing at the right.
        private void UiShade(Rect area,float strength)
        {
            var old=GUI.color;GUI.color=new Color(UiInk.r,UiInk.g,UiInk.b,strength*uiAlpha);
            GUI.DrawTextureWithTexCoords(area,uiFade,new Rect(0,0,1,1));GUI.color=old;
        }
        // Dark at the foot of the screen, nothing above.
        private void UiShadeUp(Rect area,float strength)
        {
            var old=GUI.color;GUI.color=new Color(UiInk.r,UiInk.g,UiInk.b,strength*uiAlpha);GUI.DrawTexture(area,uiRise);GUI.color=old;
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
            int at=(int)icon;var old=GUI.color;color.a*=uiAlpha;GUI.color=color;
            GUI.DrawTextureWithTexCoords(Scaled(x,y,size,size),uiIcons,new Rect(at%IconColumns/(float)IconColumns,1-(at/IconColumns+1)/(float)IconRows,1f/IconColumns,1f/IconRows));
            GUI.color=old;
        }
        // A key as a small cap with what it does beside it; gives back where the next may begin.
        private float UiKey(float x,float y,string key,string text)
        {
            float cap;
            if(menuPadUsed&&PadNamed(key,out var icons)){cap=-3;foreach(var icon in icons){DrawPadIconAt(x+cap+3,y-1,icon,26);cap+=29;}}
            else
            {
                cap=Mathf.Max(26,UiCalcWidth(menuKey,key)/menuScale+14);
                UiOutline(x,y+1,cap,22,new Color(1,1,1,.36f),3,1);
                UiLabel(Scaled(x,y,cap,23),key,menuKey,UiText);
            }
            float width=UiCalcWidth(menuLabel,text)/menuScale*.86f;
            var small=menuSmall.alignment;menuSmall.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+cap+8,y,width+40,24),text,menuSmall,UiMuted);menuSmall.alignment=small;
            return x+cap+8+width+22;
        }
        private void ReleaseUi()
        {
            ReleaseMap();ReleaseCircuitMap();ReleaseMusic();ReleaseGuideVoice();ReleaseTrainSounds();ReleaseCityAudio();
            uiFitCache.Clear();uiCharStrings.Clear();
            menuTitle=null;
            foreach(var item in new UnityEngine.Object[]{menuFont,numberFont,uiIcons,uiFade,uiRise,uiSoft,uiNeedle,speedDial,revDial,clusterPicture,middlePicture})if(item!=null)Destroy(item);
            menuFont=numberFont=null;uiIcons=uiFade=uiRise=uiSoft=uiNeedle=speedDial=revDial=null;clusterPicture=middlePicture=null;
        }
    }
}
#endif

#if UNITY_5_3_OR_NEWER
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The words before the game, over its title, while the first scene is built behind them.
    public sealed partial class RefinedSkinPreview
    {
        private readonly StartWarning startWarning=new StartWarning();
        private bool warningFilmed;
        // Once a frame while the game starts. True as long as the first scene has to wait.
        private bool WarnFirst(bool built)
        {
            if(startWarning.Done)return false;if(!curtain.Rested)return true;startWarning.Begin();bool yes=false;
            if(menuCheck)
            {
                yes=!uiFilm?warningFilmed:startWarning.Since>3;if(startWarning.Ready&&!warningFilmed){warningFilmed=true;if(!uiFilm){var args=System.Environment.GetCommandLineArgs();StartCoroutine(MenuCheckPicture(args[System.Array.IndexOf(args,MenuCheckFlag)+1],"00-warning"));}}
                if(warningFilmed&&warningWait++<20)yes=false;
            }
            else
            {
                int pad=PressedPadButton();
                if(built&&startWarning.Ready&&(Input.GetKeyDown(KeyCode.Escape)||pad==1)){Application.Quit();return true;}
                yes=built&&(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.Space)||Input.GetMouseButtonDown(0)||pad==0);
            }
            warningBuilt=built;bool read=startWarning.Read;startWarning.Step(Time.unscaledDeltaTime,yes);if(startWarning.Read&&!read)MenuPlay(MenuSound.Kind.Select);return !startWarning.Done;
        }
        private int warningWait;
        private bool warningBuilt;
        private GUIStyle warningText;
        private float warningScale;
        private void DrawWarning()
        {
            float seen=startWarning.Seen;if(seen<=0)return;bool korean=menu.Korean;float w=UiWidth,h=UiHeight,keep=uiAlpha;uiAlpha=1;
            HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,Mathf.Clamp01(seen*1.6f)));uiAlpha=seen;
            if(warningText==null||warningScale!=menuScale){warningScale=menuScale;warningText=new GUIStyle(menuLabel){wordWrap=true,alignment=TextAnchor.UpperLeft};}
            const float wide=760;float x=w*.5f-wide*.5f,y=Mathf.Max(24,h*.5f-262);
            UiPicture(UiIcon.Warning,x,y+4,40,UiCaution);UiLabel(Scaled(x+58,y,wide-58,48),StartWarning.Title(korean),menuHeading,UiText);y+=76;
            for(int i=0;i<StartWarning.Parts;i++)
            {
                string text=StartWarning.Text(i,korean);float tall=warningText.CalcHeight(UiContent(text),(wide-52)*menuScale)/menuScale+4;
                UiBox(x,y,wide,tall+58,UiPanel,10);UiBox(x,y+14,3,tall+30,i<2?UiCaution:UiMark,1);
                UiLabel(Scaled(x+26,y+12,wide-52,28),StartWarning.Heading(i,korean),menuCard,i<2?UiCaution:UiText);UiLabel(Scaled(x+26,y+46,wide-52,tall),text,warningText,UiText);y+=tall+72;
            }
            y+=8;
            if(startWarning.Ready&&warningBuilt)
            {
                float first=UiKey(x,y,menuPadUsed?MenuText.PadButton(0,korean):"Enter",korean?"확인하고 시작하기":"I have read it, start");
                UiKey(x+320,y,menuPadUsed?MenuText.PadButton(1,korean):"Esc",korean?"게임 끝내기":"Leave the game");
            }
            else UiLabel(Scaled(x,y,wide,26),menu.Text("Load."+(building!=null?loadAt.Id:"Picture")),menuLabel,UiMuted);
            float share=LoadShown();UiBox(x,y+44,wide,1.5f,new Color(1,1,1,.16f),0);UiBox(x,y+44,wide*share,1.5f,UiMark,0);uiAlpha=keep;
        }
    }
}
#endif

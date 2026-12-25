#if UNITY_5_3_OR_NEWER
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // How the menus look, and the mouse in them.
    public sealed partial class RefinedSkinPreview
    {
        private const float MenuLeft=64;
        private int menuFirstRow;
        private Vector2 menuMouse=new Vector2(float.NaN,float.NaN);
        private bool menuDragging,menuMouseMoved;
        // True when the menu has drawn the screen instead of the instruments.
        private bool DrawMenu()
        {
            if(menu==null||padDraft!=null||!menu.Open&&menuLoad==null)return false;
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;
                PrepareUiPictures();PrepareMenuStyles();
                var current=Event.current;float w=UiWidth,h=UiHeight;
                if(menuLoad!=null){if(current.type==EventType.Repaint)DrawLoading(w,h);return true;}
                menuMouseMoved=current.type==EventType.Repaint&&(current.mousePosition-menuMouse).sqrMagnitude>1;
                if(current.type==EventType.Repaint)menuMouse=current.mousePosition;
                if(current.rawType==EventType.MouseUp)menuDragging=false;
                if(menu.Capture!=GameMenu.CaptureKind.None&&current.type==EventType.MouseDown&&current.button==0){menu.Cancel();current.Use();return true;}
                if(menu.Page==MenuPage.Main)DrawMain(w,h);
                else if(menu.Page==MenuPage.Pause)DrawPause(w,h);
                else if(menu.Page==MenuPage.Town)DrawTownPage(w,h);
                else DrawSettings(w,h);
                if(menu.Capture!=GameMenu.CaptureKind.None&&current.type==EventType.Repaint)DrawCapture(w,h);
                return true;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
        private static bool Painting=>Event.current.type==EventType.Repaint;
        private void DrawLogo(float x,float y)
        {
            UiPicture(UiIcon.Mark,x,y,48,UiMark);
            UiLabel(Scaled(x+62,y,420,46),"VECTOR LAB",menuTitle,UiText);
        }
        private void DrawLoading(float w,float h)
        {
            HudFill(new Rect(0,0,Screen.width,Screen.height),UiInk);
            string map=menu.Text("Map."+GameMenu.Known(MapNames,gameSettings.LastMap)),time=menu.Text("Time."+GameMenu.Known(TimeNames,gameSettings.LastTime));
            DrawLogo(MenuLeft,48);
            UiLabel(Scaled(MenuLeft,h-150,700,40),map+"  ·  "+time+(Raining?"  ·  "+menu.Text("Weather.Rain"):""),menuHeading,UiText);
            UiLabel(Scaled(MenuLeft,h-104,700,24),menu.Text("Loading"),menuLabel,UiMuted);
            UiBox(MenuLeft,h-66,w-2*MenuLeft,4,UiLine,2);UiBox(MenuLeft,h-66,96,4,UiMark,2);
        }

        // ---- Mouse ----

        // Hovering focuses, clicking acts. True when the event is used up.
        private bool RowMouse(int index,Rect area,Rect less,Rect bar)
        {
            var current=Event.current;var row=menu.Rows[index];
            if(menuCheck||menu.Capture!=GameMenu.CaptureKind.None||!row.Enabled)return false;
            if(menuDragging&&index==menu.Focus&&current.type==EventType.MouseDrag&&row.Kind==GameMenu.RowKind.Slider)
            {menu.Drag((current.mousePosition.x-bar.x)/bar.width);current.Use();return true;}
            if(!area.Contains(current.mousePosition))return false;
            if(menuMouseMoved&&!menuDragging){menu.Point(index);menuPadUsed=false;}
            if(current.type!=EventType.MouseDown||current.button!=0)return false;
            menu.Point(index);current.Use();menuPadUsed=false;
            if(row.Kind==GameMenu.RowKind.Slider)
            {
                var reach=new Rect(bar.x-12*menuScale,area.y,bar.width+24*menuScale,area.height);
                if(reach.Contains(current.mousePosition)){menuDragging=true;menu.Drag((current.mousePosition.x-bar.x)/bar.width);}
            }
            else if(row.Kind==GameMenu.RowKind.Choice)menu.Adjust(less.Contains(current.mousePosition)?-1:1);
            else MenuSubmit();
            return true;
        }
        private bool Clicked(Rect area)
        {
            var current=Event.current;
            if(menuCheck||menu.Capture!=GameMenu.CaptureKind.None||current.type!=EventType.MouseDown||current.button!=0||!area.Contains(current.mousePosition))return false;
            current.Use();menuPadUsed=false;return true;
        }

        // ---- Main ----

        private void DrawMain(float w,float h)
        {
            const float width=420;
            if(Painting){UiShade(Scaled(0,0,760,h),.94f);UiShadeUp(Scaled(0,h-300,w,300),.95f);DrawLogo(MenuLeft,Mathf.Min(48,h*.06f));}
            float y=Mathf.Max(118,h*.5f-232);
            for(int i=0;i<menu.Rows.Count;i++)
            {
                var row=menu.Rows[i];bool card=row.Kind==GameMenu.RowKind.Choice,start=row.Id=="Start";
                float height=card?64:start?58:42;
                if(start)y+=6;
                if(DrawMainRow(i,MenuLeft,y,width,height,start))return;
                y+=height+(start?14:8);
            }
            if(!Painting)return;
            // What the choice is about, at the right.
            bool car=menu.Rows[menu.Focus].Id=="Car";
            string name=car?menu.Text("Car."+GameMenu.Known(CarView.Names,gameSettings.LastCar)):menu.Text("Map."+GameMenu.Known(MapNames,gameSettings.LastMap));
            float x=w-MenuLeft-380;
            UiLabel(Scaled(x,h-158,380,34),name,menuHeading,UiText);UiLabel(Scaled(x,h-120,380,64),menu.Note,menuSmall,UiMuted);
            UiLabel(Scaled(w-MenuLeft-200,h-44,200,22),Application.version+" "+menu.Text("Alpha"),menuRight,UiFaint);
            DrawMenuKeys(h,false);
        }
        private bool DrawMainRow(int i,float x,float y,float width,float height,bool start)
        {
            var row=menu.Rows[i];bool card=row.Kind==GameMenu.RowKind.Choice,focus=i==menu.Focus;
            if(RowMouse(i,Scaled(x,y,width,height),card?Scaled(x+width-92,y,46,height):default,default))return true;
            if(!Painting)return false;
            bool filled=start||focus&&!card;
            UiBox(x,y,width,height,filled?UiMark:card?UiPanel:new Color(1,1,1,.05f),8);
            if(focus&&card){UiBox(x,y,width,height,new Color(UiMark.r,UiMark.g,UiMark.b,.14f),8);UiBox(x,y+10,4,height-20,UiMark,2);}
            // Start is yellow anyway, so its focus is a frame.
            if(focus&&start)UiOutline(x-5,y-5,width+10,height+10,UiText,12,2.5f);
            else if(focus)UiOutline(x,y,width,height,UiMark,8,2);
            if(card)
            {
                UiLabel(Scaled(x+22,y+8,200,18),row.Label,menuSmall,UiMuted);
                UiLabel(Scaled(x+22,y+26,width-130,32),row.Value,menuCard,UiText);
                DrawArrow(x+width-92,y+height*.5f-19,false,focus);DrawArrow(x+width-48,y+height*.5f-19,true,focus);
            }
            else UiLabel(Scaled(x+22,y,width-44,height-1),row.Label,start?menuCard:menuLabel,filled?UiInk:UiText);
            return false;
        }
        private void DrawArrow(float x,float y,bool right,bool focus)
        {
            UiBox(x,y,38,38,new Color(1,1,1,focus?.14f:.06f),6);UiLabel(Scaled(x,y,38,37),right?"▶":"◀",menuKey,focus?UiMark:UiMuted);
        }

        // ---- Pause ----

        private void DrawPause(float w,float h)
        {
            const float width=360;
            if(Painting)
            {
                HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,.62f));UiShade(Scaled(0,0,700,h),.85f);
                string title=menu.Text(failed?"PauseFailed":outsideTrack?"PauseOutside":"Pause");
                UiLabel(Scaled(MenuLeft,h*.5f-210,600,46),title,menuTitle,failed||outsideTrack?UiCaution:UiText);
                UiLabel(Scaled(MenuLeft,h*.5f-164,600,26),menu.Text("Map."+MapNames[(int)spatialMap])+"  ·  "+menu.Text("Time."+TimeNames[(int)TimeOfDay])+"  ·  "+menu.Text("Car."+carName),menuLabel,UiMuted);
            }
            float y=h*.5f-112;
            for(int i=0;i<menu.Rows.Count;i++)
            {
                var row=menu.Rows[i];bool focus=i==menu.Focus;
                if(RowMouse(i,Scaled(MenuLeft,y,width,54),default,default))return;
                if(Painting)
                {
                    UiBox(MenuLeft,y,width,54,focus?UiMark:UiPanel,8);
                    UiLabel(Scaled(MenuLeft+22,y,width-44,53),row.Label,focus?menuCard:menuLabel,focus?UiInk:row.Enabled?UiText:UiFaint);
                }
                y+=62;
            }
            if(!Painting)return;
            DrawPauseSide(w-MenuLeft-430,Mathf.Max(24,h*.5f-250),430);DrawMenuKeys(h,false);
        }
        private static readonly DriveKey[] ShownKeys={DriveKey.Forward,DriveKey.Reverse,DriveKey.Left,DriveKey.Right,DriveKey.Brake,DriveKey.ParkingBrake,
            DriveKey.GearUp,DriveKey.GearDown,DriveKey.LeverBack,DriveKey.LeverOn,DriveKey.Starter,DriveKey.Horn,DriveKey.Lights,DriveKey.HighBeam,DriveKey.SignalLeft,DriveKey.SignalRight,
            DriveKey.Hazards,DriveKey.Wipers,DriveKey.Power,DriveKey.Washer,DriveKey.Defroster,DriveKey.Radio,DriveKey.RadioNext,DriveKey.Music,DriveKey.Navigation,DriveKey.Reset,DriveKey.Camera,DriveKey.TimeOfDay,DriveKey.Map,DriveKey.Foot};
        private void DrawPauseSide(float x,float y,float width)
        {
            DrivingNotices.Collect(spatialSession,spatialParkingBrake,1,RefinedDrivingPowertrain.ShiftDecision.None,notices);
            float height=54+Mathf.Max(1,notices.Count)*30;
            UiBox(x,y,width,height,UiPanel,10);UiLabel(Scaled(x+20,y+10,300,26),menu.Text("Condition"),menuLabel,UiMark);
            float at=y+42;
            if(notices.Count==0){UiBox(x+22,at+8,8,8,UiGood,4);UiLabel(Scaled(x+42,at,300,24),menu.Text("AllWell"),menuLabel,UiText);}
            foreach(var notice in notices)
            {
                UiPicture(NoticeIcon(notice),x+18,at+2,20,DrivingNotices.Serious(notice)?UiSerious:UiCaution);
                UiLabel(Scaled(x+46,at,width-60,24),NoticeText(notice),menuLabel,UiText);at+=30;
            }
            int lines=menuPadUsed?9:(ShownKeys.Length+1)/2+1;float line=menuPadUsed?28:26;
            y+=height+12;height=54+lines*line;
            UiBox(x,y,width,height,UiPanel,10);UiLabel(Scaled(x+20,y+10,300,26),menu.Text("Controls"),menuLabel,UiMark);
            y+=44;
            if(menuPadUsed)
            {
                for(int i=0;i<4;i++)UiKey(x+20,y+i*line,MenuText.PadAxis(GameSettings.AxisOf(padProfile,i),menu.Korean),menu.Text("Axis."+i));
                UiKey(x+20,y+4*line,menu.Text("RightStick"),menu.Text("LookAround"));
                for(int i=1;i<GameSettings.PadActionCount;i++)
                    UiKey(x+20+(i-1)%2*200,y+(5+(i-1)/2)*line,MenuText.PadButton(gameSettings.PadButton((PadAction)i),menu.Korean),menu.Text("Key."+(PadAction)i));
                UiKey(x+20,y+8*line,menu.Text("DPad"),menu.Text("DPadHint"));
                return;
            }
            for(int i=0;i<ShownKeys.Length;i++)
                UiKey(x+20+i%2*200,y+i/2*line,MenuText.KeyLabel(gameSettings.Key(ShownKeys[i]),menu.Korean),menu.Text("Key."+ShownKeys[i]));
            UiKey(x+20,y+(lines-1)*line,menu.Text("Mouse"),menu.Text("LookAround"));UiKey(x+220,y+(lines-1)*line,menu.Text("Wheel"),menu.Text("Zoom"));
        }

        // ---- Settings ----

        private void DrawSettings(float w,float h)
        {
            const float top=134,pitch=46,height=40;
            if(Painting)
            {
                HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,menu.Page==MenuPage.Seat&&InDriverSeat&&Time.timeScale==0?.62f:.88f));
                UiLabel(Scaled(MenuLeft,22,400,44),menu.Text("Settings"),menuHeading,UiText);
            }
            float tab=Mathf.Min(150,(w-2*MenuLeft)/GameMenu.Tabs.Length);
            for(int i=0;i<GameMenu.Tabs.Length;i++)
            {
                var page=GameMenu.Tabs[i];bool here=page==menu.Page;float x=MenuLeft+i*tab;
                if(Clicked(Scaled(x,72,tab,44))){menu.Show(page);menuFirstRow=0;return;}
                if(!Painting)continue;
                bool over=!menuCheck&&Scaled(x,72,tab,44).Contains(menuMouse);
                if(here||over)UiBox(x,72,tab-8,40,here?UiMark:UiLine,8);
                UiLabel(Scaled(x,72,tab-8,39),menu.Text(page.ToString()),menuValue,here?UiInk:UiText);
            }
            var rows=menu.Rows;float width=Mathf.Min(660,w-2*MenuLeft-320),note=MenuLeft+width+44;
            int visible=Mathf.Max(3,Mathf.FloorToInt((h-top-66)/pitch));
            // Scroll so the focus and one row around it are in sight.
            int last=Mathf.Max(0,rows.Count-visible);
            if(menu.Focus-2<menuFirstRow)menuFirstRow=menu.Focus-2;
            if(menu.Focus+1>=menuFirstRow+visible)menuFirstRow=menu.Focus+2-visible;
            menuFirstRow=Mathf.Clamp(menuFirstRow,0,last);
            var current=Event.current;
            if(current.type==EventType.ScrollWheel&&current.delta.y!=0){menu.Move(current.delta.y>0?1:-1);current.Use();return;}
            for(int i=menuFirstRow;i<Mathf.Min(rows.Count,menuFirstRow+visible);i++)
                if(DrawSettingsRow(i,MenuLeft,top+(i-menuFirstRow)*pitch,width,height))return;
            if(!Painting){DrawMenuKeys(h,true);return;}
            if(last>0)
            {
                float track=visible*pitch-6,size=track*visible/rows.Count;
                UiBox(MenuLeft+width+12,top,4,track,UiLine,2);UiBox(MenuLeft+width+12,top+(track-size)*menuFirstRow/last,4,size,UiMuted,2);
            }
            var focus=rows[menu.Focus];
            UiBox(note,top,w-MenuLeft-note,200,UiLine,10);
            UiLabel(Scaled(note+20,top+14,w-MenuLeft-note-40,28),focus.Label,menuCard,UiText);
            UiLabel(Scaled(note+20,top+54,w-MenuLeft-note-40,136),menu.Note,menuSmall,menu.Rejected?UiCaution:UiMuted);
            DrawMenuKeys(h,true);
        }
        private bool DrawSettingsRow(int i,float x,float y,float width,float height)
        {
            var row=menu.Rows[i];bool focus=i==menu.Focus;
            if(row.Kind==GameMenu.RowKind.Heading)
            {
                if(Painting){UiLabel(Scaled(x+4,y+12,width,26),row.Label,menuSmall,UiMark);HudFill(Scaled(x,y+height-4,width,1),UiLine);}
                return false;
            }
            const float value=270;float right=x+width-18,left=right-value;
            var bar=Scaled(left+10,y+height*.5f-2.5f,value-84,5);
            if(RowMouse(i,Scaled(x,y,width,height),Scaled(left,y,value*.5f,height),bar))return true;
            if(!Painting)return false;
            UiBox(x,y,width,height,focus?new Color(UiMark.r,UiMark.g,UiMark.b,.17f):UiLine,7);
            if(focus){UiBox(x,y+7,4,height-14,UiMark,2);UiOutline(x,y,width,height,UiMark,7,1.5f);}
            var ink=row.Enabled?UiText:UiFaint;
            UiLabel(Scaled(x+18,y,width-value-30,height-1),row.Label,menuLabel,ink);
            switch(row.Kind)
            {
                case GameMenu.RowKind.Choice:
                    UiLabel(Scaled(left,y,28,height-1),"◀",menuKey,focus?UiMark:UiMuted);UiLabel(Scaled(right-28,y,28,height-1),"▶",menuKey,focus?UiMark:UiMuted);
                    UiLabel(Scaled(left+28,y,value-56,height-1),row.Value,menuValue,ink);break;
                case GameMenu.RowKind.Toggle:
                    bool on=row.Fraction>.5f;
                    UiLabel(Scaled(right-160,y,96,height-1),row.Value,menuRight,on?ink:UiMuted);
                    UiBox(right-50,y+height*.5f-12,50,24,on?UiMark:new Color(1,1,1,.16f),12);
                    UiBox(on?right-23:right-47,y+height*.5f-9,18,18,on?UiInk:UiMuted,9);break;
                case GameMenu.RowKind.Slider:
                    UiRound(bar,new Color(1,1,1,.16f),2.5f*menuScale);UiRound(new Rect(bar.x,bar.y,bar.width*row.Fraction,bar.height),UiMark,2.5f*menuScale);
                    UiRound(new Rect(bar.x+bar.width*row.Fraction-8*menuScale,bar.center.y-8*menuScale,16*menuScale,16*menuScale),UiText,8*menuScale);
                    UiLabel(Scaled(right-60,y,60,height-1),row.Value,menuRight,ink);break;
                case GameMenu.RowKind.Binding:
                    float end=right;var parts=row.Value.Split(new[]{"  /  "},System.StringSplitOptions.None);
                    for(int k=parts.Length-1;k>=0;k--)
                    {
                        float cap=Mathf.Max(30,menuKey.CalcSize(new GUIContent(parts[k])).x/menuScale+18);end-=cap;
                        UiBox(end,y+7,cap,26,new Color(1,1,1,.13f),5);UiOutline(end,y+7,cap,26,new Color(1,1,1,.28f),5,1);
                        UiLabel(Scaled(end,y+7,cap,25),parts[k],menuKey,ink);end-=8;
                    }
                    break;
            }
            return false;
        }
        private void DrawCapture(float w,float h)
        {
            HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.6f));
            const float width=480,height=190;float x=(w-width)*.5f,y=(h-height)*.5f;
            var row=menu.Rows[menu.Focus];
            UiBox(x,y,width,height,new Color(.1f,.12f,.15f),12);UiOutline(x,y,width,height,UiMark,12,2);
            UiLabel(Scaled(x,y+24,width,24),row.Label,menuValue,UiMuted);
            var middle=menuHeading.alignment;menuHeading.alignment=TextAnchor.MiddleCenter;
            UiLabel(Scaled(x,y+54,width,44),row.Value,menuHeading,UiText);menuHeading.alignment=middle;
            float left=Mathf.Clamp01((menuCaptureUntil-Time.unscaledTime)/CaptureTimeout);
            UiBox(x+40,y+114,width-80,5,UiLine,2);UiBox(x+40,y+114,(width-80)*left,5,UiMark,2);
            UiKey(x+width*.5f-46,y+140,menuPadUsed&&menu.Capture!=GameMenu.CaptureKind.Button?"B":"Esc",menu.Text("Cancel"));
        }
        // Keys along the lower edge; in the settings the one for back can be clicked.
        private void DrawMenuKeys(float h,bool settings)
        {
            float y=h-46;
            if(settings&&Clicked(Scaled(MenuLeft,y-6,110,36))){menu.Cancel();return;}
            if(!Painting)return;
            float x=MenuLeft;bool pad=menuPadUsed;
            if(settings||(menu.Page==MenuPage.Pause||menu.Page==MenuPage.Town)&&CanResume)x=UiKey(x,y,pad?"B":"Esc",menu.Text("Back"));
            if(settings)x=UiKey(x,y,pad?"LB RB":"Q E",menu.Text("Tabs"));
            x=UiKey(x,y,pad?menu.Text("DPad"):"↑ ↓",menu.Text("MoveRows"));
            if(menu.Page!=MenuPage.Pause&&menu.Page!=MenuPage.Town&&!pad)x=UiKey(x,y,"← →",menu.Text("ChangeRow"));
            UiKey(x,y,pad?"A":"Enter",menu.Text("Select"));
        }
    }
}
#endif

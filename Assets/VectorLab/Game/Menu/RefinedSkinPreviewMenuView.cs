#if UNITY_5_3_OR_NEWER
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // How the menus look, and the mouse in them. Words stand on the picture itself, with
    // thin lines between them; one yellow bar glides to the row in focus.
    public sealed partial class RefinedSkinPreview
    {
        private const float MenuLeft=72;
        private float menuFirstRow;
        private Vector2 menuMouse=new Vector2(float.NaN,float.NaN);
        private bool menuDragging,menuMouseMoved;
        // When the page came up, and which one it was; rows come in one after another.
        private float pageSince;private MenuPage pageShown;
        // Values that have just changed slide in from the side they came from.
        private readonly Dictionary<string,(string Value,float At)> valueShown=new Dictionary<string,(string,float)>();
        private int menuTurned=1;
        private float PageAge=>motion.Still?9:motion.Now-pageSince;
        private float Entered(int i)=>UiMotion.Out((PageAge-i*.028f)/.32f);
        private float Aside(float entered)=>Calm?0:-16*(1-entered);
        // True when the menu has drawn the screen instead of the instruments.
        private bool DrawMenu()
        {
            if(menu==null||padDraft!=null||!menu.Open){pageShown=MenuPage.Closed;return false;}
            var matrix=GUI.matrix;var color=GUI.color;var content=GUI.contentColor;
            try
            {
                GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.contentColor=Color.white;
                PrepareUiPictures();PrepareMenuStyles();
                var current=Event.current;float w=UiWidth,h=UiHeight;
                if(current.type==EventType.Repaint&&menu.Page!=pageShown)
                {
                    bool among=menu.InSettings&&pageShown>=MenuPage.Driving;pageShown=menu.Page;pageSince=motion.Now;menuFirstRow=0;motion.Forget("row");motion.Forget("scroll");motion.Forget("note");valueShown.Clear();
                    if(!among)motion.Forget("shade");
                }
                DrawLastPicture();
                menuMouseMoved=current.type==EventType.Repaint&&(current.mousePosition-menuMouse).sqrMagnitude>1;
                if(current.type==EventType.Repaint)menuMouse=current.mousePosition;
                if(current.rawType==EventType.MouseUp)menuDragging=false;
                if(journey!=null&&current.isMouse){current.Use();return true;}
                if(menu.Capture!=GameMenu.CaptureKind.None&&current.type==EventType.MouseDown&&current.button==0){menu.Cancel();current.Use();return true;}
                if(menu.Page==MenuPage.Main)DrawMain(w,h);
                else if(menu.Page==MenuPage.Pause)DrawPause(w,h);
                else if(menu.Page==MenuPage.Town)DrawTownPage(w,h);
                else DrawSettings(w,h);
                if(menu.Open&&menu.Capture!=GameMenu.CaptureKind.None&&current.type==EventType.Repaint)DrawCapture(w,h);
                return true;
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.contentColor=content;}
        }
        private static bool Painting=>Event.current.type==EventType.Repaint;
        private void DrawLogo(float x,float y)
        {
            float a=Entered(0);UiPicture(UiIcon.Mark,x,y,26,new Color(UiMark.r,UiMark.g,UiMark.b,a));
            UiTracked(x+38,y-1,27,"VECTOR LAB",logoStyle,new Color(UiText.r,UiText.g,UiText.b,a),4);
        }
        // Over the whole screen, coming up with the page.
        private void Dim(float strength)
        {float a=motion.To("shade",0,strength,9,0);HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(UiInk.r,UiInk.g,UiInk.b,a*uiAlpha));}
        // The bar of the row in focus, gliding from the one before; its light behind the row.
        private void FocusBar(float x,float y,float width,float height,float strength=1)
        {
            float at=motion.To("row",0,y,22),tall=motion.To("row",1,height,22),a=UiMotion.Out(PageAge/.3f)*strength;
            UiGlow(x,at,width,tall,new Color(1,1,1,.105f*a));UiBox(x,at,3,tall,new Color(UiMark.r,UiMark.g,UiMark.b,a),0);
        }
        private void Line(float x,float y,float width,float a=1){var c=UiLine;c.a*=a;UiBox(x,y,width,1,c,0);}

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
            else if(row.Kind==GameMenu.RowKind.Choice){menuTurned=less.Contains(current.mousePosition)?-1:1;menu.Adjust(menuTurned);}
            else MenuSubmit();
            return true;
        }
        private bool Clicked(Rect area)
        {
            var current=Event.current;
            if(menuCheck||menu.Capture!=GameMenu.CaptureKind.None||current.type!=EventType.MouseDown||current.button!=0||!area.Contains(current.mousePosition))return false;
            current.Use();menuPadUsed=false;return true;
        }
        // The value of a row; a new one slides in.
        private void DrawValue(string id,string value,float x,float y,float w,float h,GUIStyle style,Color color)
        {
            if(!valueShown.TryGetValue(id,out var was)){valueShown[id]=was=(value,-9);}
            else if(was.Value!=value)valueShown[id]=was=(value,motion.Now);
            float t=motion.Still?1:UiMotion.Out((motion.Now-was.At)/.26f);color.a*=t;UiLabel(Scaled(x+(Calm?0:menuTurned*14*(1-t)),y,w,h),value,style,color);
        }
        // Thin arrows either side of a choice, only where they do something.
        private void Arrow(float x,float y,bool right,float a)
        {
            if(a<=.01f)return;var c=new Color(UiMark.r,UiMark.g,UiMark.b,a*uiAlpha);float s=5*menuScale;var p=new Vector2(x,y)*menuScale;float d=right?1:-1;
            Stroke(p+new Vector2(-d*s*.5f,-s),p+new Vector2(d*s*.5f,0),1.7f*menuScale,c);Stroke(p+new Vector2(d*s*.5f,0),p+new Vector2(-d*s*.5f,s),1.7f*menuScale,c);
        }

        // ---- Main ----

        private void DrawMain(float w,float h)
        {
            const float width=432,choice=54,action=44;
            if(Painting){float a=Entered(0);UiShade(Scaled(0,0,820,h),.90f*a);UiShadeUp(Scaled(0,h-260,w,260),.80f*a);DrawLogo(MenuLeft,Mathf.Max(28,h*.075f));}
            float y=Mathf.Max(118,h*.5f-196);
            // The bar first, so that the words lie over its light.
            if(Painting){float at=y;for(int i=0;i<menu.Rows.Count;i++){float tall=menu.Rows[i].Kind==GameMenu.RowKind.Choice?choice:menu.Rows[i].Id=="Start"?60:action;if(menu.Rows[i].Id=="Start")at+=20;if(i==menu.Focus&&menu.Rows[i].Id!="Start")FocusBar(MenuLeft-18,at,width+18,tall);else if(i==menu.Focus){motion.To("row",0,at,22);motion.To("row",1,tall,22);}at+=tall+(menu.Rows[i].Id=="Start"?12:0);}}
            for(int i=0;i<menu.Rows.Count;i++)
            {
                var row=menu.Rows[i];bool card=row.Kind==GameMenu.RowKind.Choice,start=row.Id=="Start",focus=i==menu.Focus;float height=card?choice:start?60:action;if(start)y+=20;
                if(RowMouse(i,Scaled(MenuLeft-18,y,width+18,height),card?Scaled(MenuLeft+100,y,width*.4f,height):default,default))return;
                if(Painting)
                {
                    float a=Entered(i+1),x=MenuLeft+Aside(a),lit=motion.To("lit",i,focus?1:0,16,0);
                    if(card)
                    {
                        UiLabel(Scaled(x,y,96,height-1),row.Label,stateLeft,new Color(UiMuted.r,UiMuted.g,UiMuted.b,a*.95f));
                        DrawValue(row.Id,row.Value,x+100,y,width-150,height-1,menuCard,new Color(UiText.r,UiText.g,UiText.b,a*Mathf.Lerp(.74f,1,lit)));
                        Arrow(x+width-52,y+height*.5f,false,lit*a);Arrow(x+width-20,y+height*.5f,true,lit*a);
                        if(i<3)Line(x,y+height-.5f,width,a);
                    }
                    else if(start)
                    {
                        // Fills from the left when it is the choice.
                        UiBox(x,y,width,height,new Color(1,1,1,.07f*a),2);UiBox(x,y,width*lit,height,new Color(UiMark.r,UiMark.g,UiMark.b,a),2);
                        UiLabel(Scaled(x+22+(Calm?0:6*lit),y,width-60,height-1),row.Label,menuCard,Color.Lerp(new Color(UiText.r,UiText.g,UiText.b,a),new Color(UiInk.r,UiInk.g,UiInk.b,a),lit));
                        var p=new Vector2(x+width-34+(Calm?0:5*lit),y+height*.5f)*menuScale;var c=Color.Lerp(UiMuted,UiInk,lit);c.a=a*uiAlpha;float s=menuScale;
                        Stroke(p-new Vector2(11*s,0),p+new Vector2(9*s,0),2*s,c);Stroke(p+new Vector2(3*s,-6*s),p+new Vector2(9*s,0),2*s,c);Stroke(p+new Vector2(3*s,6*s),p+new Vector2(9*s,0),2*s,c);
                    }
                    else UiLabel(Scaled(x+(Calm?0:6*lit),y,width-20,height-1),row.Label,rowStyle,new Color(UiText.r,UiText.g,UiText.b,a*Mathf.Lerp(.74f,1,lit)));
                }
                y+=height+(start?12:0);
            }
            if(!Painting)return;
            // What the choice is about, at the lower right; it changes with a breath between.
            bool car=menu.Rows[menu.Focus].Id=="Car";
            string name=car?menu.Text("Car."+GameMenu.Known(CarView.Names,gameSettings.LastCar)):menu.Text("Map."+GameMenu.Known(MapNames,gameSettings.LastMap));
            if(name!=aboutName){if(aboutName!="")motion.Set("about",0,0);aboutName=name;}
            float seen=motion.To("about",0,1,6,0)*Entered(5),tx=w-MenuLeft-400,ty=h-196;
            UiBox(tx,ty,28,2,new Color(UiMark.r,UiMark.g,UiMark.b,seen),0);UiLabel(Scaled(tx,ty+12+(Calm?0:6*(1-seen)),400,38),name,menuHeading,new Color(UiText.r,UiText.g,UiText.b,seen));
            UiLabel(Scaled(tx,ty+54,400,72),menu.Note,menuSmall,new Color(UiMuted.r,UiMuted.g,UiMuted.b,seen));
            // The scene behind is on its way.
            float busy=motion.To("busy",0,BuildingScene?1:0,8,0);
            if(busy>0){UiBox(tx,h-62,400,1.5f,new Color(1,1,1,.16f*busy),0);UiBox(tx,h-62,400*motion.To("busyShare",0,BuildingScene?loadAt.Share:1,6,0),1.5f,new Color(UiMark.r,UiMark.g,UiMark.b,busy),0);}else motion.Set("busyShare",0,0);
            UiLabel(Scaled(w-MenuLeft-200,h-46,200,22),Application.version+" "+menu.Text("Alpha"),smallRight,UiFaint);
            DrawMenuKeys(h,false);
        }
        private string aboutName="";

        // ---- Pause ----

        private void DrawPause(float w,float h)
        {
            const float width=360,pitch=50;float y=h*.5f-96;
            if(Painting)
            {
                float a=Entered(0);Dim(.68f);UiShade(Scaled(0,0,760,h),.70f*a);
                string title=menu.Text(failed?"PauseFailed":outsideTrack?"PauseOutside":"Pause");var ink=failed||outsideTrack?UiCaution:UiText;
                UiLabel(Scaled(MenuLeft+Aside(a),h*.5f-206,700,56),title,placeStyle,new Color(ink.r,ink.g,ink.b,a));
                UiLabel(Scaled(MenuLeft+2+Aside(a),h*.5f-150,600,26),menu.Text("Map."+MapNames[(int)spatialMap])+"   ·   "+menu.Text("Time."+TimeNames[(int)TimeOfDay])+"   ·   "+menu.Text("Car."+carName),menuLabel,new Color(UiMuted.r,UiMuted.g,UiMuted.b,a));
                FocusBar(MenuLeft-18,y+menu.Focus*pitch,width+18,pitch-4);
            }
            for(int i=0;i<menu.Rows.Count;i++,y+=pitch)
            {
                var row=menu.Rows[i];
                if(RowMouse(i,Scaled(MenuLeft-18,y,width+18,pitch-4),default,default))return;
                if(!Painting)continue;
                float a=Entered(i+1),lit=motion.To("lit",i,i==menu.Focus?1:0,16,0);var ink=row.Enabled?UiText:UiFaint;ink.a*=a*Mathf.Lerp(.76f,1,lit);
                UiLabel(Scaled(MenuLeft+Aside(a)+(Calm?0:6*lit),y,width-24,pitch-5),row.Label,rowStyle,ink);
            }
            if(!Painting)return;
            DrawPauseSide(w-MenuLeft-420,h*.5f-206,420);DrawMenuKeys(h,false);
        }
        // What a drive needs; the rest is in the settings.
        private static readonly DriveKey[] ShownKeys={DriveKey.Forward,DriveKey.Reverse,DriveKey.Left,DriveKey.Right,DriveKey.Brake,DriveKey.ParkingBrake,
            DriveKey.Starter,DriveKey.Lights,DriveKey.SignalLeft,DriveKey.SignalRight,DriveKey.Wipers,DriveKey.Horn,DriveKey.Navigation,DriveKey.Radio,DriveKey.Foot,DriveKey.Camera,DriveKey.Reset,DriveKey.Hud};
        private void DrawPauseSide(float x,float y,float width)
        {
            float a=Entered(3);var mark=new Color(UiMuted.r,UiMuted.g,UiMuted.b,a);float keep=uiAlpha;uiAlpha*=a;x-=Aside(a);
            DrivingNotices.Collect(spatialSession,spatialParkingBrake,1,RefinedDrivingPowertrain.ShiftDecision.None,notices);
            UiLabel(Scaled(x,y,300,22),menu.Text("Condition"),stateLeft,mark);Line(x,y+26,width);y+=36;
            if(notices.Count==0){UiBox(x+1,y+8,8,8,UiGood,4);UiLabel(Scaled(x+24,y,300,24),menu.Text("AllWell"),menuLabel,UiText);y+=30;}
            foreach(var notice in notices)
            {
                UiPicture(NoticeIcon(notice),x-2,y+2,20,DrivingNotices.Serious(notice)?UiSerious:UiCaution);
                UiLabel(Scaled(x+28,y,width-40,24),NoticeText(notice),menuLabel,UiText);y+=30;
            }
            y+=20;const float line=28;
            UiLabel(Scaled(x,y,300,22),menu.Text("Controls"),stateLeft,mark);Line(x,y+26,width);y+=36;
            if(menuPadUsed)
            {
                for(int i=0;i<4;i++)UiKey(x,y+i*line,MenuText.PadAxis(GameSettings.AxisOf(padProfile,i),menu.Korean),menu.Text("Axis."+i));
                UiKey(x,y+4*line,menu.Text("RightStick"),menu.Text("LookAround"));
                for(int i=1;i<GameSettings.PadActionCount;i++)
                    UiKey(x+(i-1)%2*212,y+(5+(i-1)/2)*line,MenuText.PadButton(gameSettings.PadButton((PadAction)i),menu.Korean),menu.Text("Key."+(PadAction)i));
                UiKey(x,y+8*line,menu.Text("DPad"),menu.Text("DPadHint"));y+=9*line;
            }
            else
            {
                for(int i=0;i<ShownKeys.Length;i++)
                    UiKey(x+i%2*212,y+i/2*line,MenuText.KeyLabel(gameSettings.Key(ShownKeys[i]),menu.Korean),menu.Text("Key."+ShownKeys[i]));
                y+=ShownKeys.Length/2*line;UiKey(x,y,menu.Text("Mouse"),menu.Text("LookAround"));UiKey(x+212,y,menu.Text("Wheel"),menu.Text("Zoom"));y+=line;
            }
            UiLabel(Scaled(x,y+10,width,22),menu.Text(menuPadUsed?"AllPad":"AllKeys"),stateLeft,UiFaint);uiAlpha=keep;
        }

        // ---- Settings ----

        private void DrawSettings(float w,float h)
        {
            const float top=142,pitch=44,height=42;
            bool sight=menu.Page==MenuPage.Seat&&InDriverSeat&&Time.timeScale==0;
            if(Painting){Dim(sight?.42f:.86f);if(sight)UiShade(Scaled(0,0,w*1.15f,h),.80f);UiLabel(Scaled(MenuLeft,26,400,40),menu.Text("Settings"),menuHeading,UiText);}
            float tx=MenuLeft,barX=0,barW=0;
            for(int i=0;i<GameMenu.Tabs.Length;i++)
            {
                var page=GameMenu.Tabs[i];bool here=page==menu.Page;string name=menu.Text(page.ToString());float wide=menuLabel.CalcSize(new GUIContent(name)).x/menuScale;
                if(Clicked(Scaled(tx-12,76,wide+24,40))){menu.Show(page);return;}
                if(here){barX=tx;barW=wide;}
                if(Painting)
                {
                    bool over=!menuCheck&&Scaled(tx-12,76,wide+24,40).Contains(menuMouse);float lit=motion.To("tab",i,here?1:over?.6f:0,14);
                    UiLabel(Scaled(tx,78,wide+20,34),name,menuLabel,new Color(UiText.r,UiText.g,UiText.b,Mathf.Lerp(.56f,1,lit)));
                }
                tx+=wide+36;
            }
            if(Painting){Line(MenuLeft,114,w-2*MenuLeft);UiBox(motion.To("tabBar",0,barX,18),113,motion.To("tabBar",1,barW,18),2,UiMark,0);}
            var rows=menu.Rows;float width=Mathf.Min(660,w-2*MenuLeft-320),note=MenuLeft+width+64;
            int visible=Mathf.Max(3,Mathf.FloorToInt((h-top-70)/pitch));
            // Scroll so the focus and one row around it are in sight.
            float last=Mathf.Max(0,rows.Count-visible);
            if(menu.Focus-2<menuFirstRow)menuFirstRow=menu.Focus-2;
            if(menu.Focus+1>=menuFirstRow+visible)menuFirstRow=menu.Focus+2-visible;
            menuFirstRow=Mathf.Clamp(menuFirstRow,0,last);
            var current=Event.current;
            if(current.type==EventType.ScrollWheel&&current.delta.y!=0){menu.Move(current.delta.y>0?1:-1);current.Use();return;}
            float first=Painting?scrollShown=motion.To("scroll",0,menuFirstRow,20):scrollShown;
            if(Painting)FocusBar(MenuLeft-18,top+(menu.Focus-first)*pitch,width+18,height);
            float keep=uiAlpha;
            for(int i=Mathf.Max(0,Mathf.FloorToInt(first));i<Mathf.Min(rows.Count,Mathf.CeilToInt(first+visible));i++)
            {
                // Rows on their way out of the list fade at its edge.
                float at=i-first,a=Mathf.Clamp01(1+at*1.6f)*Mathf.Clamp01(1+(visible-1-at)*1.6f)*Entered(Mathf.Min(12,Mathf.Max(0,(int)at)));uiAlpha=keep*a;
                bool used=DrawSettingsRow(i,MenuLeft+(Calm?0:-10*(1-Entered(Mathf.Min(12,Mathf.Max(0,(int)at))))),top+at*pitch,width,height);uiAlpha=keep;if(used)return;
            }
            if(!Painting){DrawMenuKeys(h,true);return;}
            if(last>0)
            {
                float track=visible*pitch-6,size=track*visible/rows.Count;
                UiBox(MenuLeft+width+20,top,2,track,UiLine,0);UiBox(MenuLeft+width+20,top+(track-size)*first/last,2,size,UiMuted,0);
            }
            var focus=rows[menu.Focus];float seen=NoteSeen(focus.Id);
            UiBox(note,top+4,28,2,new Color(UiMark.r,UiMark.g,UiMark.b,seen),0);
            UiLabel(Scaled(note,top+18,w-MenuLeft-note,30),focus.Label,menuCard,new Color(UiText.r,UiText.g,UiText.b,seen));
            var said=menu.Rejected?UiCaution:UiMuted;UiLabel(Scaled(note,top+58,w-MenuLeft-note,220),menu.Note,menuSmall,new Color(said.r,said.g,said.b,seen));
            DrawMenuKeys(h,true);
        }
        private float scrollShown;private string noteOf="";
        private float NoteSeen(string id){if(id!=noteOf){noteOf=id;motion.Set("note",0,.15f);}return motion.To("note",0,1,11,0);}
        private bool DrawSettingsRow(int i,float x,float y,float width,float height)
        {
            var row=menu.Rows[i];bool focus=i==menu.Focus;
            if(row.Kind==GameMenu.RowKind.Heading)
            {
                if(Painting)UiLabel(Scaled(x,y+16,width,22),row.Label,stateLeft,UiMark);
                return false;
            }
            const float value=270;float right=x+width-6,left=right-value;
            var bar=Scaled(left+10,y+height*.5f-1,value-84,2);
            if(RowMouse(i,Scaled(x-18,y,width+18,height),Scaled(left,y,value*.5f,height),bar))return true;
            if(!Painting)return false;
            float lit=motion.To("lit",i,focus?1:0,16,0);Line(x,y+height+.5f,width);
            var ink=row.Enabled?UiText:UiFaint;ink.a*=Mathf.Lerp(.82f,1,lit);
            UiLabel(Scaled(x+(Calm?0:4*lit),y,width-value-20,height-1),row.Label,menuLabel,ink);
            switch(row.Kind)
            {
                case GameMenu.RowKind.Choice:
                    if(row.Enabled){Arrow(left+14,y+height*.5f,false,Mathf.Lerp(.35f,1,lit));Arrow(right-6,y+height*.5f,true,Mathf.Lerp(.35f,1,lit));}
                    DrawValue(row.Id,row.Value,left+28,y,value-50,height-1,menuValue,ink);break;
                case GameMenu.RowKind.Toggle:
                    float on=motion.To("on "+row.Id,0,row.Fraction,18);
                    UiLabel(Scaled(right-160,y,102,height-1),row.Value,menuRight,on>.5f?ink:UiMuted);
                    UiBox(right-44,y+height*.5f-10,44,20,Color.Lerp(new Color(1,1,1,.20f),UiMark,on),10);UiBox(right-41+24*on,y+height*.5f-7,14,14,Color.Lerp(UiText,UiInk,on),7);break;
                case GameMenu.RowKind.Slider:
                    float share=menuDragging&&focus?row.Fraction:motion.To("bar "+row.Id,0,row.Fraction,24),knob=Mathf.Lerp(5,6.5f,lit)*menuScale;
                    UiRound(bar,new Color(1,1,1,.24f),0);UiRound(new Rect(bar.x,bar.y,bar.width*share,bar.height),UiMark,0);
                    UiRound(new Rect(bar.x+bar.width*share-knob,bar.center.y-knob,knob*2,knob*2),UiText,knob);
                    UiLabel(Scaled(right-62,y,62,height-1),row.Value,menuRight,ink);break;
                case GameMenu.RowKind.Binding:
                    float end=right;var parts=row.Value.Split(new[]{"  /  "},System.StringSplitOptions.None);
                    for(int k=parts.Length-1;k>=0;k--)
                    {
                        float cap=Mathf.Max(30,menuKey.CalcSize(new GUIContent(parts[k])).x/menuScale+18);end-=cap;
                        UiOutline(end,y+9,cap,24,new Color(1,1,1,Mathf.Lerp(.30f,.6f,lit)),3,1);UiLabel(Scaled(end,y+9,cap,23),parts[k],menuKey,ink);end-=8;
                    }
                    break;
            }
            return false;
        }
        private void DrawCapture(float w,float h)
        {
            HudFill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.66f*uiAlpha));
            const float width=480,height=190;float x=(w-width)*.5f,y=(h-height)*.5f;
            var row=menu.Rows[menu.Focus];
            UiBox(x,y,width,height,new Color(.06f,.064f,.07f,.98f));UiBox(x,y,width,2,UiMark,0);
            UiLabel(Scaled(x,y+24,width,24),row.Label,menuValue,UiMuted);
            var middle=menuHeading.alignment;menuHeading.alignment=TextAnchor.MiddleCenter;
            UiLabel(Scaled(x,y+54,width,44),row.Value,menuHeading,UiText);menuHeading.alignment=middle;
            float left=Mathf.Clamp01((menuCaptureUntil-Time.unscaledTime)/CaptureTimeout);
            UiBox(x+40,y+114,width-80,2,UiLine,0);UiBox(x+40,y+114,(width-80)*left,2,UiMark,0);
            UiKey(x+width*.5f-46,y+140,menuPadUsed&&menu.Capture!=GameMenu.CaptureKind.Button?"B":"Esc",menu.Text("Cancel"));
        }
        // Keys along the lower edge; in the settings the one for back can be clicked.
        private void DrawMenuKeys(float h,bool settings)
        {
            float y=h-48;
            if(settings&&Clicked(Scaled(MenuLeft-8,y-6,118,36))){menu.Cancel();return;}
            if(!Painting)return;
            float x=MenuLeft;bool pad=menuPadUsed;float keep=uiAlpha;uiAlpha*=.85f*Entered(6);
            if(settings||(menu.Page==MenuPage.Pause||menu.Page==MenuPage.Town)&&CanResume)x=UiKey(x,y,pad?"B":"Esc",menu.Text("Back"));
            if(settings)x=UiKey(x,y,pad?"LB RB":"Q E",menu.Text("Tabs"));
            x=UiKey(x,y,pad?menu.Text("DPad"):"↑ ↓",menu.Text("MoveRows"));
            if(menu.Page!=MenuPage.Pause&&menu.Page!=MenuPage.Town&&!pad)x=UiKey(x,y,"← →",menu.Text("ChangeRow"));
            UiKey(x,y,pad?"A":"Enter",menu.Text("Select"));uiAlpha=keep;
        }
    }
}
#endif

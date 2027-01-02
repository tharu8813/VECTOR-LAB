#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // Music on the car's screen: whatever a program on this computer plays, worked by the driver's hand.
    public sealed partial class RefinedSkinPreview
    {
        private IMusicSource music;
        private bool musicOn,musicHeld;
        private Texture2D musicArt;
        private int musicArtNumber=-1;
        private float screenTouched=-99,touchWait=-1;
        private string musicTold="";
        private Action touchAct;
        private int touched;
        private bool ScreenPower=>controls.Supply!=CarControls.Power.Off&&!controls.Cranking;
        // Only somebody who plays controls their own music; checks and pictures have songs of their own.
        private IMusicSource Music=>music??=menu!=null&&!menuCheck||Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-music-windows")>=0?new WindowsMusic():(IMusicSource)new PretendMusic();
        // The hand goes to the screen first where there is one to see.
        private void Touch(int place,Action act)
        {
            screenTouched=Time.unscaledTime;if(!HasDriver||OnFoot||boardWay!=0){act();return;}
            touchAct?.Invoke();touchAct=act;touchWait=DriverHabits.TouchAfter;touched=place;habits.Touch();
        }
        private void PressMusic()
        {
            if(!ScreenPower){Toast(UiIcon.Silent,PlayerText("Music")+"  ·  "+PlayerText("NoPower"));return;}
            Touch(0,()=>
            {
                if(!musicOn){musicOn=true;musicTold="";if(radio.On)radio.Press();Music.Awake=true;var now=Music.Now;if(now!=null&&!now.Playing)Music.Do(MusicCommand.Toggle);Toast(UiIcon.Sound,PlayerText("Music"));}
                else if(Music.Now!=null)Music.Do(MusicCommand.Toggle);else{MusicOff();Toast(UiIcon.Silent,PlayerText("Music")+"  "+PlayerText("Off"));}
            });
        }
        private void TurnMusic(int way)=>Touch(way,()=>Music.Do(way>0?MusicCommand.Next:MusicCommand.Back));
        // Like a telephone in a car: the song waits while the driver is outside or the power is off, and goes on afterwards.
        private void HoldMusic()
        {
            bool away=(OnFoot&&!phoneMusic)||(!OnFoot&&!ScreenPower&&!controls.Cranking);if(!musicOn){musicHeld=false;return;}var now=Music.Now;if(now==null||touchWait>=0)return;
            if(away&&!musicHeld&&now.Playing){musicHeld=true;Music.Do(MusicCommand.Toggle);}
            else if(!away&&musicHeld){musicHeld=false;if(!now.Playing)Music.Do(MusicCommand.Toggle);}
        }
        private void MusicOff(){if(!musicOn)return;musicOn=musicHeld=false;if(Music.Now?.Playing==true)Music.Do(MusicCommand.Toggle);musicTold="";}
        private void WorkMusic()
        {
            if(touchWait>=0&&(touchWait-=running?Mathf.Min(Time.unscaledDeltaTime,.1f):0)<0){var act=touchAct;touchAct=null;act?.Invoke();}
            if(music==null)return;HoldMusic();if(music.Awake!=musicOn&&!musicOn&&touchWait<0&&Time.unscaledTime-screenTouched>3)music.Awake=false;
            var now=musicOn?music.Now:null;if(now==null)return;
            if(now.ArtNumber!=musicArtNumber)
            {
                musicArtNumber=now.ArtNumber;if(musicArt!=null)Destroy(musicArt);musicArt=null;
                if(now.Art!=null&&now.Art.Length>0){musicArt=new Texture2D(2,2,TextureFormat.RGBA32,true){name="Album",wrapMode=TextureWrapMode.Clamp};if(!musicArt.LoadImage(now.Art)){Destroy(musicArt);musicArt=null;}}
            }
            string song=now.Title+" - "+now.Artist;if(song==musicTold||now.Title=="")return;musicTold=song;
            // The screen of the car says it to a driver inside.
            if(!InDriverSeat&&!OnFoot)Toast(UiIcon.Sound,now.Title+(now.Artist!=""?"  ·  "+now.Artist:""));
        }
        private void ReleaseMusic(){music?.Dispose();music=null;if(musicArt!=null)Destroy(musicArt);musicArt=null;musicArtNumber=-1;}

        // ---- On the screen of the car, 360 x 180 ----

        private void DrawScreen(float wide,float tall)
        {
            bool full=Time.unscaledTime-screenTouched<6;
            if(musicOn&&(full||!CityMap)){DrawMusicPage(wide,tall);return;}
            if(!CityMap){DrawTrip(wide,tall);return;}
            const float map=186;var me=DrawnPlace;var up=MapForward;float metres=MapMetres(Mathf.Abs(DrivingForwardSpeed))*.95f;
            PaintTown(0,0,map,tall,new Vector2((float)me.X,(float)me.Z)+up*(tall*.22f*metres),up,metres,false);
            UiBox(map,0,wide-map+4,tall,new Color(.035f,.042f,.055f),0);UiBox(map,0,2,tall,UiLine,0);float x=map+14,w=wide-map-26;
            if(Guiding)
            {
                bool soon=guide.NextIn<Math.Max(45,Math.Abs(DrivingForwardSpeed)*5);if(soon)UiBox(map+6,6,wide-map-12,78,new Color(.10f,.30f,.62f),8);
                DrawTurn(guide.Next,x,16,50,UiText);UiLabel(Scaled(x+58,14,w-58,34),Far(guide.NextIn),menuCard,UiText);
                UiLabel(Scaled(x+58,50,w-58,20),Far(guide.Left)+" · "+Minutes(guide.Seconds),unitLeft,soon?UiText:UiMuted);
            }
            else
            {
                float unit=gameSettings.Mph?1609.344f:1000;UiLabel(Scaled(x,8,w,24),PlayerText("Trip"),menuLabel,UiMark);
                UiLabel(Scaled(x,36,w,20),(tripMetres/unit).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+(gameSettings.Mph?" mi":" km"),menuLabel,UiText);
                UiLabel(Scaled(x,58,w,20),((int)tripSeconds/60)+":"+((int)tripSeconds%60).ToString("00"),menuLabel,UiMuted);
            }
            UiBox(x,90,w,1.5f,UiLine,1);
            if(musicOn)
            {
                var now=Music.Now;Album(x,100,46);UiLabel(Scaled(x+54,100,w-54,22),Fit(now==null||now.Title==""?PlayerText("Music.None"):now.Title,unitLeft,w-54),unitLeft,UiText);
                UiLabel(Scaled(x+54,122,w-54,20),Fit(now==null?"":now.Artist,unitLeft,w-54),unitLeft,UiMuted);if(now!=null)Progress(now,x,156,w);
            }
            else if(radio.Speaking)
            {
                UiPicture(UiIcon.Sound,x,102,20,UiMark);UiLabel(Scaled(x+28,100,w-28,24),Fit(radio.Station.Name(RadioKorean),menuLabel,w-28),menuLabel,UiText);
                var state=radio.Now;UiLabel(Scaled(x+28,126,w-28,20),radio.Station.Frequency!=""&&state==RadioStream.Condition.Playing?radio.Station.Frequency+" MHz":PlayerText("Radio."+state),unitLeft,UiMuted);
            }
            else if(DefrosterState>0){UiLabel(Scaled(x,100,w,22),PlayerText("Key.Defroster"),menuLabel,UiMuted);UiLabel(Scaled(x,124,w,22),PlayerText("Defroster."+DefrosterNames[DefrosterState]),menuLabel,controls.Ignition?UiCaution:UiFaint);}
            else{float unit=gameSettings.Mph?1609.344f:1000,mean=tripSeconds>1?tripMetres/tripSeconds*3600/unit:0;UiLabel(Scaled(x,100,w,22),PlayerText("Trip.Mean"),unitLeft,UiMuted);UiLabel(Scaled(x,122,w,26),Mathf.RoundToInt(mean)+" "+SpeedUnit,menuLabel,UiText);}
        }
        private void Album(float x,float y,float size)
        {
            if(musicArt!=null){GUI.DrawTexture(Scaled(x,y,size,size),musicArt,ScaleMode.ScaleAndCrop,true,0,Color.white,0,size*.1f*menuScale);return;}
            // A record instead.
            UiBox(x,y,size,size,new Color(.12f,.15f,.2f),size*.1f);UiBox(x+size*.14f,y+size*.14f,size*.72f,size*.72f,new Color(.025f,.028f,.035f),size*.36f);
            UiOutline(x+size*.25f,y+size*.25f,size*.5f,size*.5f,new Color(1,1,1,.08f),size*.25f,1);UiBox(x+size*.37f,y+size*.37f,size*.26f,size*.26f,UiMark,size*.13f);UiBox(x+size*.47f,y+size*.47f,size*.06f,size*.06f,UiInk,size*.03f);
        }
        private void Progress(MusicState now,float x,float y,float w)
        {UiBox(x,y,w,4,new Color(1,1,1,.14f),2);if(now.Length>0)UiBox(x,y,Mathf.Max(4,w*Mathf.Clamp01((float)(now.Now/now.Length))),4,UiMark,2);}
        private static string Clock(double seconds)=>(int)seconds/60+":"+((int)seconds%60).ToString("00");
        private GUIStyle musicWrapStyle,musicRightStyle;
        private int musicStyleFontSize;
        private void EnsureMusicStyles()
        {
            if(musicWrapStyle!=null&&musicStyleFontSize==unitLeft.fontSize)return;
            musicStyleFontSize=unitLeft.fontSize;
            musicWrapStyle=new GUIStyle(unitLeft){wordWrap=true,alignment=TextAnchor.UpperLeft};
            musicRightStyle=new GUIStyle(unitLeft){alignment=TextAnchor.MiddleRight};
        }
        private void DrawMusicPage(float wide,float tall)
        {
            EnsureMusicStyles();
            var now=Music.Now;UiPicture(UiIcon.Sound,16,8,18,UiMark);UiLabel(Scaled(40,6,wide-60,22),PlayerText("Music")+(now!=null&&now.Program!=""&&!(music is PretendMusic)?"  ·  "+Fit(now.Program,unitLeft,150):""),unitLeft,UiMark);
            Album(16,36,86);float x=116,w=wide-x-16;
            if(now==null||now.Title==""){UiLabel(Scaled(x,46,w,24),PlayerText("Music.None"),menuLabel,UiText);UiLabel(Scaled(x,72,w,40),PlayerText("Music.Open"),musicWrapStyle,UiMuted);}
            else
            {
                UiLabel(Scaled(x,34,w,28),Fit(now.Title,menuCard,w),menuCard,UiText);UiLabel(Scaled(x,62,w,22),Fit(now.Artist+(now.Album!=""?"  ·  "+now.Album:""),unitLeft,w),unitLeft,UiMuted);
                Progress(now,x,94,w);UiLabel(Scaled(x,100,80,18),Clock(now.Now),unitLeft,UiMuted);if(now.Length>0)UiLabel(Scaled(x+w-80,100,80,18),Clock(now.Length),musicRightStyle,UiMuted);
            }
            // The three buttons; the one that was pressed last lights up for a moment.
            float lit=Mathf.Clamp01(1-(Time.unscaledTime-screenTouched-DriverHabits.TouchAfter)*2.2f);if(touchWait>=0)lit=0;
            for(int i=-1;i<=1;i++)
            {
                float cx=wide*.5f+i*78,cy=tall-27;bool here=i==touched&&lit>0;UiBox(cx-30,cy-19,60,38,here?Color.Lerp(new Color(.10f,.12f,.15f),UiMark,lit):new Color(.10f,.12f,.15f),10);
                bool can=now!=null&&(i==0||(i<0?now.CanBack:now.CanNext));var ink=here&&lit>.5f?UiInk:can?UiText:UiFaint;
                if(i==0&&now!=null&&now.Playing){UiBox(cx-8,cy-9,5.5f,18,ink,1);UiBox(cx+2.5f,cy-9,5.5f,18,ink,1);continue;}
                void Wedge(float at,float way){var p=new Vector2(at,cy)*menuScale;if(mapArrow==null)mapArrow=PaintArrow();for(float s=0;s<1;s+=.09f)UiBox(at+way*(s*13-6.5f)-(way<0?1.4f:0),cy-9*(1-s),1.4f,18*(1-s),ink,0);}
                if(i==0){Wedge(cx,1);continue;}Wedge(cx,i);UiBox(cx+i*8-1.2f,cy-9,2.6f,18,ink,1);
            }
        }
        private string Fit(string text,GUIStyle style,float width)=>FitCached(text,style,width*menuScale);
    }
}
#endif

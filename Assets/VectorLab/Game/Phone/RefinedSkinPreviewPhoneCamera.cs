#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VectorLab.Game.Menu;

namespace VectorLab.Research
{
    // The camera of the telephone: held across before the eyes, or turned round at arm's length. What it takes is the picture
    // of the game itself, without the display over it, and is kept with the settings of the player.
    public sealed partial class RefinedSkinPreview
    {
        private sealed class PhonePhoto{public Texture2D Picture;public string File;public string Taken="";}
        private const int MostPhotos=24;
        private readonly List<PhonePhoto> phonePhotos=new List<PhonePhoto>();private bool phoneShoots,phoneSelfie,photosRead,phoneTakes;private float phoneZoom=1,phoneFlash=-9;
        private string PhotoFolder=>menuCheck?null:Path.Combine(Application.persistentDataPath,"Photos");

        private void BeginShoot(){if(phoneShoots)return;phoneShoots=true;phoneSelfie=false;phoneZoom=1;footCamera.Turn(0,3-footCamera.Pitch);KeepView(.25f);LoadPhotos();}
        private void EndShoot(){if(!phoneShoots)return;phoneShoots=false;KeepView(.25f);}
        private void ShootKey(PhoneKey key)
        {
            switch(key)
            {
                case PhoneKey.Back:EndShoot();phone.Home();break;case PhoneKey.Select:if(!phoneTakes)StartCoroutine(Shoot());break;case PhoneKey.Other:phoneSelfie=!phoneSelfie;phoneZoom=1;KeepView(.2f);PhoneSound("Tap",.12f);break;
                case PhoneKey.Up:case PhoneKey.Right:Zooms(1);break;case PhoneKey.Down:case PhoneKey.Left:Zooms(-1);break;
            }
            void Zooms(int way){float to=Mathf.Clamp(phoneZoom*(way>0?1.25f:.8f),1,phoneSelfie?1.6f:6);if(Mathf.Abs(to-phoneZoom)>.01f)PhoneSound("Tap",.08f);phoneZoom=to;}
        }
        // The part of the screen that is in the picture, in points of the display.
        private static Rect FinderPlace(float w,float h){float tall=h*.84f,wide=Mathf.Min(tall*4/3,w*.80f);tall=wide*.75f;return new Rect((w-wide)*.5f,(h-tall)*.5f,wide,tall);}
        private System.Collections.IEnumerator Shoot()
        {
            phoneTakes=true;
            try
            {
                yield return null;yield return new WaitForEndOfFrame();
                if(!phoneShoots||!PhoneOut)yield break;
                var part=FinderPlace(Screen.width/menuScale,Screen.height/menuScale);
                int x=Mathf.Clamp(Mathf.RoundToInt(part.x*menuScale),0,Mathf.Max(0,Screen.width-1));
                int y=Mathf.Clamp(Mathf.RoundToInt(Screen.height-part.yMax*menuScale),0,Mathf.Max(0,Screen.height-1));
                int w=Mathf.Clamp(Mathf.RoundToInt(part.width*menuScale),0,Screen.width-x);
                int h=Mathf.Clamp(Mathf.RoundToInt(part.height*menuScale),0,Screen.height-y);
                if(w<2||h<2)yield break;
                var t=new Texture2D(w,h,TextureFormat.RGB24,false){name="Photo",wrapMode=TextureWrapMode.Clamp};var was=RenderTexture.active;RenderTexture.active=null;t.ReadPixels(new Rect(x,y,w,h),0,0);t.Apply();RenderTexture.active=was;phoneFlash=motion.Now;PhoneSound("Shutter",.34f);
                var photo=new PhonePhoto{Picture=t,Taken=PhoneDate+"  "+PhoneTime};string folder=PhotoFolder;if(folder!=null)try{Directory.CreateDirectory(folder);photo.File=Path.Combine(folder,"photo-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",System.Globalization.CultureInfo.InvariantCulture)+".jpg");File.WriteAllBytes(photo.File,t.EncodeToJPG(90));}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){photo.File=null;}
                phonePhotos.Insert(0,photo);while(phonePhotos.Count>MostPhotos)Forgets(phonePhotos.Count-1);
            }
            finally{phoneTakes=false;}
        }
        private void Forgets(int i){var p=phonePhotos[i];phonePhotos.RemoveAt(i);if(p.Picture!=null)Destroy(p.Picture);if(p.File!=null)try{File.Delete(p.File);}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){}}
        private void LoadPhotos()
        {
            if(photosRead)return;photosRead=true;string folder=PhotoFolder;if(folder==null||!Directory.Exists(folder))return;var files=Directory.GetFiles(folder,"photo-*.jpg");Array.Sort(files,StringComparer.Ordinal);
            for(int i=files.Length-1;i>=0&&phonePhotos.Count<MostPhotos;i--)try{byte[] bytes=File.ReadAllBytes(files[i]);string taken=File.GetLastWriteTime(files[i]).ToString("yyyy-MM-dd  HH:mm",System.Globalization.CultureInfo.InvariantCulture);var t=new Texture2D(2,2,TextureFormat.RGB24,false){name="Photo",wrapMode=TextureWrapMode.Clamp};if(t.LoadImage(bytes))phonePhotos.Add(new PhonePhoto{Picture=t,File=files[i],Taken=taken});else Destroy(t);}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException){}
        }
        private void ReleasePhotos(){foreach(var p in phonePhotos)if(p.Picture!=null)Destroy(p.Picture);phonePhotos.Clear();photosRead=false;}

        // Where its lens is. False when nobody takes a picture.
        private bool PlacePhoneCamera()
        {
            if(!phoneShoots||foot==null||footView==null||drivingCamera==null)return false;var by=Riding||BusAboard?carrier:transform;if(outsideNear<0)outsideNear=drivingCamera.nearClipPlane;drivingCamera.nearClipPlane=.06f;Vector3 eye,look;
            if(phoneSelfie)
            {
                // At arm's length, a little to the side and above; the look of the player moves it about them.
                float turn=Mathf.Clamp(Mathf.DeltaAngle((float)(90-foot.Heading*180/Math.PI),footCamera.Yaw),-55,55),lift=Mathf.Clamp(footCamera.Pitch,-20,30);var arm=Quaternion.Euler(0,turn+13,0)*new Vector3(0,0,.86f);eye=footView.InFront(new Vector3(arm.x,1.66f+lift*.007f,arm.z));look=footView.InFront(new Vector3(.10f,1.55f,0));
            }
            else{var head=footView.Eyes;var way=Quaternion.Euler(footCamera.Pitch,footCamera.Yaw,0)*Vector3.forward;eye=head+way*.16f;look=eye+way;}
            drivingCamera.transform.position=by.TransformPoint(eye);drivingCamera.transform.LookAt(by.TransformPoint(look),by.up);drivingCamera.fieldOfView=2*Mathf.Atan(Mathf.Tan((phoneSelfie?66:58)*.5f*Mathf.Deg2Rad)/phoneZoom)*Mathf.Rad2Deg;cameraSnap=true;BlendView();return true;
        }
        // What one sees of it: the frame, the thirds, the shutter.
        private void DrawFinder(float w,float h)
        {
            if(phoneTakes)return;ps=menuScale;pox=poy=0;var p=FinderPlace(w,h);const float side=96;float x0=p.x-side,x1=p.xMax+side,y0=p.y-13,y1=p.yMax+13;var dark=new Color(0,0,0,.62f);PB(0,0,w,y0,dark);PB(0,y1,w,h-y1,dark);PB(0,y0,x0,y1-y0,dark);PB(x1,y0,w-x1,y1-y0,dark);
            var body=new Color(.012f,.012f,.015f);PB(x0,y0,x1-x0,p.y-y0,body);PB(x0,p.yMax,x1-x0,y1-p.yMax,body);PB(x0,y0,side,y1-y0,body);PB(p.xMax,y0,side,y1-y0,body);PRing(x0-3,y0-3,x1-x0+6,y1-y0+6,new Color(.42f,.43f,.46f),10,3);
            var thin=new Color(1,1,1,.26f);for(int i=1;i<3;i++){PB(p.x+p.width*i/3,p.y,1,p.height,thin);PB(p.x,p.y+p.height*i/3,p.width,1,thin);}
            // What it looks at, for a moment sharp in a yellow square.
            if(!phoneSelfie)PRing(p.center.x-46,p.center.y-46,92,92,new Color(1,.80f,.16f,.75f),4,1.6f);string zoom=phoneZoom.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+"×";PB(p.center.x-29,p.yMax-46,58,32,new Color(0,0,0,.45f),16);PT(p.center.x-29,p.yMax-46,58,31,zoom,15,new Color(1,.80f,.16f),PMid,true);
            float cx=p.xMax+side*.5f,cy=p.center.y;PRing(cx-34,cy-34,68,68,Color.white,34,4);PB(cx-27,cy-27,54,54,Color.white,27);PT(p.xMax,cy+48,side,22,Say("사진","PHOTO"),13.5f,new Color(1,.80f,.16f),PMid,true);
            if(phonePhotos.Count>0)GUI.DrawTexture(PR(cx-26,p.yMax-66,52,52),phonePhotos[0].Picture,ScaleMode.ScaleAndCrop,false,0,Color.white,0,9*ps);else PB(cx-26,p.yMax-66,52,52,new Color(1,1,1,.10f),9);
            PRing(cx-22,p.y+14,44,44,new Color(1,1,1,.5f),22,1.6f);PRing(cx-11,p.y+25,22,22,Color.white,11,2.2f);PB(cx+3,p.y+22,10,9,body);PL(cx+4,p.y+24,cx+11,p.y+27,2.2f,Color.white);PL(cx+11,p.y+27,cx+12,p.y+20,2.2f,Color.white);
            float sx=p.x-side*.5f;PT(p.x-side,p.y+10,side,24,PhoneTime,17,Color.white,PMid,false,true);PB(sx-6,p.center.y-52,12,104,Color.black,6);
            bool pad=menuPadUsed;string keys=pad?Say("A 촬영   ·   X 셀카   ·   십자키 확대   ·   B 닫기","A: shoot   ·   X: selfie   ·   D-pad: zoom   ·   B: close"):Say("Enter 촬영   ·   E 셀카   ·   ↑↓ 확대   ·   Backspace 닫기","Enter: shoot   ·   E: selfie   ·   ↑↓: zoom   ·   Backspace: close");PT(0,Mathf.Min(h-34,y1+8),w,26,keys,15,new Color(1,1,1,.9f),PMid);
            float flash=1-(motion.Now-phoneFlash)*4.5f;if(flash>0&&!motion.Still)PB(p.x,p.y,p.width,p.height,new Color(0,0,0,flash));
        }

        // ---- The album ----

        private void KeyInPhotos(PhoneKey key)
        {
            int n=phonePhotos.Count;if(phone.Page==1){int at=phone.Arg;if(key==PhoneKey.Other&&at<n){Forgets(at);PhoneSound("Tap",.12f);phone.Pop();if(phone.Focus>=phonePhotos.Count)phone.Aim(Math.Max(0,phonePhotos.Count-1));return;}int to=key==PhoneKey.Left?at-1:key==PhoneKey.Right?at+1:at;if(to!=at&&to>=0&&to<n){phone.Pop();phone.Aim(to);phone.Push(1,to);PhoneSound("Tap",.10f);}return;}
            if(n==0)return;int f=phone.Focus,next=key==PhoneKey.Left?f-1:key==PhoneKey.Right?f+1:key==PhoneKey.Up?f-3:key==PhoneKey.Down?Math.Min(n-1,f+3):f;if(key==PhoneKey.Select){PhoneSound("Tap",.12f);phone.Push(1,f);}else if(next!=f&&next>=0&&next<n){phone.Aim(next);PhoneSound("Tap",.10f);}
        }
        private void PaintPhotos()
        {
            int n=phonePhotos.Count;if(phone.Page==1&&phone.Arg<n)
            {
                var one=phonePhotos[phone.Arg];float tall=PhoneWide*one.Picture.height/one.Picture.width;GUI.DrawTexture(PR(0,422-tall*.5f,PhoneWide,tall),one.Picture,ScaleMode.StretchToFill,false);PaintBack("");PT(60,56,PhoneWide-120,34,one.Taken,15,Color.white,PMid,true);PT(0,770,PhoneWide,24,(phone.Arg+1)+" / "+n,14,PhoneSoft,PMid);return;
            }
            if(n==0){PT(20,62,PhoneWide-40,44,phoneTitle,34,PhoneInk,TextAnchor.MiddleLeft,true);PT(20,390,PhoneWide-40,30,Say("사진이 없습니다","No photos"),21,PhoneInk,PMid,true);PT(20,420,PhoneWide-40,26,Say("카메라 앱으로 찍으면 여기에 모입니다","What you take with the camera is kept here"),15,PhoneSoft,PMid);return;}
            const float gap=3;float cell=(PhoneWide-2*gap)/3;int row=phone.Focus/3;float want=Mathf.Clamp(row*(cell+gap)-260,0,Mathf.Max(0,((n+2)/3)*(cell+gap)-690));phoneScroll=motion.Still?want:Mathf.Lerp(phoneScroll,want,1-Mathf.Exp(-14*Mathf.Min(Time.unscaledDeltaTime,.05f)));poy=-phoneScroll;PT(20,62,PhoneWide-40,44,phoneTitle,34,PhoneInk,TextAnchor.MiddleLeft,true);
            for(int i=0;i<n;i++){float x=i%3*(cell+gap),y=116+i/3*(cell+gap);if(y-phoneScroll>PhoneTall||y+cell-phoneScroll<0)continue;GUI.DrawTexture(PR(x,y,cell,cell),phonePhotos[i].Picture,ScaleMode.ScaleAndCrop,false);if(i==phone.Focus){PRing(x+1,y+1,cell-2,cell-2,PhoneBlue,6,5);PRing(x+6,y+6,cell-12,cell-12,Color.white,3,1.5f);}}
            poy=0;
        }
    }
}
#endif

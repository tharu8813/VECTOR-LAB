#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Up the tower on foot: through the hall, with the lift, and round the deck with its telescopes.
    public sealed partial class RefinedSkinPreview
    {
        private string towerText;
        // Only words, no key to press.
        private bool towerTells;
        private void Tell(float w,float h,string text){float width=menuLabel.CalcSize(UiContent(text)).x/menuScale+36;UiBox(w*.5f-width*.5f,h-96,width,40,UiPanel,10);UiLabel(Scaled(w*.5f-width*.5f,h-96,width,40),text,menuValue,UiText);}
        private bool InTower=>OnFoot&&CityActive&&SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z)!=SpatialCityTower.Place.Outside;
        // The telescope one looks through.
        private Indoor.Thing scope;
        private AudioSource liftHum;
        private void StepTower(float dt)
        {
            towerText=null;towerTells=false;if(!SpatialCityTower.Here||!SpatialCityTower.Near(foot.Position.X,foot.Position.Z,30)){if(!InOverpassLift)HumLift(0);return;}
            var lift=SpatialCityTower.Lift;SpatialCityTower.Local(foot.Position.X,foot.Position.Z,out float a,out float b);// The doors see whoever stands in them, and whoever walks up to them.
            bool coming=foot.Speed>.3&&Math.Cos(foot.Heading)*SpatialCityTower.Into.x+Math.Sin(foot.Heading)*SpatialCityTower.Into.z>.5,doorway=Math.Abs(a)<SpatialCityTower.Gap+.3f&&b<-SpatialCityTower.Car+.35f&&b>-SpatialCityTower.Core-(coming?1.5f:.35f);
            cityLife.FootHigh=footY;cityLife.LiftDriven=cityLife.World.Time+dt*1.5;
            lift.Step(dt,doorway||cityLife.LiftHeld);var place=SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z);bool aboard=place==SpatialCityTower.Place.Lift;
            bool hears=aboard||place!=SpatialCityTower.Place.Outside&&lift.Here==(place==SpatialCityTower.Place.Deck?1:0);if(lift.Came&&hears)FootNoise(FootSound.Kind.Bell,.35f);if(lift.Left&&hears)FootNoise(FootSound.Kind.Click,.25f);HumLift(aboard?(float)Math.Abs(lift.Speed/TowerLift.Most):0);
            towerTells=aboard&&lift.Moves;if(towerTells)towerText=(lift.Goal==1?Say("전망대로 올라가는 중","Going up to the deck"):Say("1층으로 내려가는 중","Going down to the hall"))+"  ·  "+(int)Math.Round(lift.Rise)+" m";
        }
        // A low hum while it goes, made once.
        private void HumLift(float share,Vector3? at=null)
        {
            if(share<=0||soundMuted||Application.isBatchMode){if(liftHum!=null&&liftHum.isPlaying)liftHum.Stop();return;}
            if(liftHum==null)
            {
                const int rate=22050;var data=new float[rate*2];var dice=new System.Random(7);double low=0;for(int i=0;i<data.Length;i++){double t=i/(double)rate;low+=(dice.NextDouble()*2-1-low)*.03;data[i]=(float)(.16*Math.Sin(2*Math.PI*62*t)+.07*Math.Sin(2*Math.PI*124*t)+.03*Math.Sin(2*Math.PI*310*t)+low*.5);}
                // Its end runs into its beginning.
                for(int i=0;i<2000;i++){float k=i/2000f;data[data.Length-2000+i]=data[data.Length-2000+i]*(1-k)+data[i]*k;}
                var clip=AudioClip.Create("Lift",data.Length-2000,1,rate,false);var cut=new float[data.Length-2000];Array.Copy(data,2000,cut,0,cut.Length);clip.SetData(cut,0);var g=new GameObject("TowerLiftHum");g.transform.SetParent(transform,false);liftHum=g.AddComponent<AudioSource>();liftHum.clip=clip;liftHum.loop=true;liftHum.playOnAwake=false;liftHum.spatialBlend=.72f;liftHum.dopplerLevel=0;liftHum.minDistance=2.5f;liftHum.maxDistance=22f;liftHum.rolloffMode=AudioRolloffMode.Logarithmic;
            }
            liftHum.transform.position=at??SpatialCityTower.At(0,0,SpatialCityTower.Low+(float)SpatialCityTower.Lift.Rise+2.6f);
            liftHum.volume=.05f+.16f*share;liftHum.pitch=.75f+.4f*share;if(!liftHum.isPlaying)liftHum.Play();
        }
        private void ReleaseTower(){scope=null;footCamera.Scope=null;towerText=null;HumLift(0);}
        // How high the lift was when the player was last drawn in it; body, feet and view go exactly as far as it went since.
        private double rodeAt=double.NaN;
        private void RideLift()
        {
            if(!InTower||SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z)!=SpatialCityTower.Place.Lift){rodeAt=double.NaN;return;}
            double now=SpatialCityTower.Lift.Rise;if(!double.IsNaN(rodeAt)&&now!=rodeAt){float up=(float)(now-rodeAt);footView.Carry(up);footCamera.Carry(up);}rodeAt=now;
        }
        // What there is to do in the tower; true while nothing else may be done.
        private bool UseTower(bool pressed)
        {
            var place=SpatialCityTower.Here&&CityActive?SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z):SpatialCityTower.Place.Outside;if(place==SpatialCityTower.Place.Outside){if(scope!=null)ReleaseTower();return false;}
            if(scope!=null)
            {
                footWish=default;footRun=false;towerText=Say("망원경에서 눈 떼기","Step back from the telescope");if(pressed){scope=null;footCamera.Scope=null;FootNoise(FootSound.Kind.Click,.2f);towerText=null;}return true;
            }
            var lift=SpatialCityTower.Lift;if(place==SpatialCityTower.Place.Lift)
            {
                if(lift.Moves)return true;int to=1-lift.Here;if(lift.Goal==to){towerText=Say("문이 닫힙니다","The doors are closing");towerTells=true;}else{towerText=to==1?Say("전망대로 올라가기","Go up to the deck"):Say("1층 로비로 내려가기","Go down to the hall");if(pressed){lift.Press(to);FootNoise(FootSound.Kind.Click,.25f);}}return true;
            }
            int floor=place==SpatialCityTower.Place.Deck?1:0;SpatialCityTower.Local(foot.Position.X,foot.Position.Z,out float a,out float b);
            if(Math.Abs(a)<1.5f&&b<-SpatialCityTower.Core&&b>-SpatialCityTower.Core-1.5f)
            {
                if(lift.Here==floor&&lift.Passes)towerText=null;else if(lift.Moves||lift.Goal!=lift.Here){towerText=Say("엘리베이터가 오고 있습니다","The lift is on its way")+"  ·  "+(int)Math.Round(lift.Rise)+" m";towerTells=true;}
                else{towerText=Say("엘리베이터 부르기","Call the lift");if(pressed){lift.Press(floor);FootNoise(FootSound.Kind.Click,.25f);}}return true;
            }
            Indoor.Thing best=null;float least=float.MaxValue;var at=FootStands;var face=new Vector3((float)Math.Cos(foot.Heading),0,(float)Math.Sin(foot.Heading));
            foreach(var t in SpatialCityTower.Things)
            {
                if(t.Taken||t.What!=ShopRooms.Use.Seat&&t.What!=ShopRooms.Use.Telescope&&t.What!=ShopRooms.Use.Staff||Math.Abs(t.At.y-at.y)>1.1f)continue;var d=t.At-at;d.y=0;float far=d.magnitude;if(far>(t.What==ShopRooms.Use.Staff?2.3f:1f))continue;if(t.What==ShopRooms.Use.Staff&&Vector3.Dot(d*-1,t.Way)<.3f)continue;
                float score=far-(t.What==ShopRooms.Use.Staff?1.2f:0)-.35f*Vector3.Dot(face,far<.35f?t.Way:d/far);if(score<least){least=score;best=t;}
            }
            if(best==null)return true;
            towerText=best.What==ShopRooms.Use.Seat?Say("앉기","Sit down"):best.What==ShopRooms.Use.Telescope?Say("망원경 보기","Look through the telescope"):best.Arg==1?Say("커피 주문하기","Order a coffee"):best.Arg==2?Say("기념품 사기","Buy a souvenir"):Say("안내 직원에게 묻기","Ask at the desk");
            if(!pressed)return true;towerText=null;
            if(best.What==ShopRooms.Use.Seat)SitOn(best);
            else if(best.What==ShopRooms.Use.Telescope)
            {
                scope=best;Turn(best.Way);footCamera.Behind(Math.Atan2(best.Way.z,best.Way.x));footCamera.Turn(0,16-footCamera.Pitch);footCamera.Scope=best.At+best.Way*1.32f+Vector3.up*1.42f;FootNoise(FootSound.Kind.Click,.25f);
            }
            else if(best.Arg==1){Turn(best.Way*-1);AskGoods(1,Say("전망대 카페","Coffee on the deck"),()=>{});}
            else if(best.Arg==2){Turn(best.Way*-1);AskGoods(9,Say("기념품점","Souvenirs"),()=>{});}
            else{Turn(best.Way*-1);Panel(Say("한산타워 안내","Hansan Tower"),()=>{Line(Say("전망대 높이","Height of the deck"),Say("땅에서 82 m","82 m above the ground"));Line(Say("시내에서 보면","Over the streets of the city"),(int)(SpatialCityHill.Top+SpatialCityTower.High)+" m");Line(Say("엘리베이터","The lift"),Say("약 21초","about 21 seconds"));Line(Say("주차장","Car park"),Say("서쪽 진입로, 56면","on the west side, 56 places"));Line(Say("팔각정","Pavilion"),Say("남쪽 전망 마당","on the terrace in the south"));Close();});}
            return true;
        }

        // ---- For checks and pictures ----

        // Walks in from the square, goes up with the lift, looks round and comes down again.
        private System.Collections.IEnumerator TowerCheck(string folder,bool deck)
        {
            System.Collections.IEnumerator Wait(float seconds){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(completed<end&&Time.unscaledTime<late)yield return null;}
            System.Collections.IEnumerator Until(Func<bool> done,float seconds,string what){int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;while(!done()&&completed<end&&Time.unscaledTime<late)yield return null;MenuCheckRequire(done(),what);}
            System.Collections.IEnumerator Press(){placeScript=true;yield return null;yield return null;yield return Wait(.12f);}
            System.Collections.IEnumerator Shot(string name){SpatialCityTower.Local(foot.Position.X,foot.Position.Z,out float a,out float b);var e=drivingCamera.transform.position;Debug.Log(FormattableString.Invariant($"VECTOR LAB TOWER | {name} at {a:F1}, {b:F1}, feet {footY:F2}, ground {footGround(foot.Position.X,foot.Position.Z):F2}, eye {e.x:F1} {e.y:F1} {e.z:F1}, {SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z)}, lift {SpatialCityTower.Lift.Rise:F1}, error {menuCheckError}"));yield return PlacePicture(folder,"tower-"+name);}
            System.Collections.IEnumerator Walk(float a,float b,float seconds,string what)
            {
                int end=completed+(int)(seconds*120);float late=Time.unscaledTime+seconds*4+5;TrafficVector gap;var goal=SpatialCityTower.At(a,b);
                do{gap=new TrafficVector(goal.x,goal.z)-foot.Position;footScript=(gap*(1/Math.Max(.6,gap.Length)),false);yield return null;}while(gap.Length>.25&&completed<end&&Time.unscaledTime<late);footScript=(default,false);SpatialCityTower.Local(foot.Position.X,foot.Position.Z,out float x,out float y);MenuCheckRequire(gap.Length<=.3,what+FormattableString.Invariant($": at {x:F1}, {y:F1}, {footY-SpatialCityTower.Top.y:F1} m"));
            }
            MenuCheckRequire(SpatialCityTower.Here,"The big city");AskFoot();yield return Until(()=>OnFoot&&boardWay==0,9,"Out of the car");if(!OnFoot)yield break;footScript=(default,false);
            Appear(SpatialCityTower.At(0,-20),SpatialCityTower.Into);yield return Wait(1);if(deck){SpatialCityTower.Lift.Set(SpatialCityTower.Way,1);Appear(SpatialCityTower.At(0,-4,SpatialCityTower.High),SpatialCityTower.Into*-1);yield return Until(()=>cityView.TowerShown,20,"The rooms of the tower");yield return Wait(2);yield return Deck();yield break;}yield return Until(()=>cityView.TowerShown,20,"The rooms of the tower");
            footCamera.Turn(20,4);yield return Wait(3);yield return Shot("01-outside");footCamera.Hold=.2f;yield return Walk(0,-13.6f,14,"Up the steps");yield return Shot("02-door");yield return Walk(0,-9.6f,9,"Through the door");MenuCheckRequire(InTower,"In the hall");yield return Wait(1.5f);yield return Shot("03-hall");SetRain(true);weather.Set(SpatialWeather.FrontFor(1),1,1);WeatherJumped();yield return Wait(1.5f);yield return Shot("20-hall-rain");SetRain(false);WeatherJumped();yield return Wait(.5f);foreach(var q in SpatialCityTower.Things)if(q.What==ShopRooms.Use.Staff&&q.Arg==2){Appear(q.At+q.Way*2.6f,q.Way*-1);yield return Wait(1);yield return Shot("21-souvenirs");break;}Appear(SpatialCityTower.At(2.8f,4.2f,SpatialCityTower.Low),SpatialCityTower.Into);yield return Wait(1);yield return Shot("22-model");footCamera.Turn(180,0);yield return Wait(.5f);yield return Shot("23-core");Appear(SpatialCityTower.At(0,-9.1f,SpatialCityTower.Low),SpatialCityTower.Into);yield return Wait(1);
            footCamera.Turn(120,0);yield return Wait(.5f);yield return Shot("04-hall-back");yield return Walk(0,-2.8f,12,"To the lift");yield return Wait(.3f);MenuCheckRequire(towerText!=null||SpatialCityTower.Lift.Here==0&&SpatialCityTower.Lift.Passes,"A button at the lift");yield return Shot("05-call");if(!(SpatialCityTower.Lift.Here==0&&SpatialCityTower.Lift.Passes))yield return Press();yield return Until(()=>SpatialCityTower.Lift.Here==0&&SpatialCityTower.Lift.Passes,45,"The doors open");yield return Walk(0,.3f,8,"Into the cabin");
            footCamera.Behind(foot.Heading);footCamera.Hold=1e6f;yield return Wait(.5f);yield return Shot("06-cabin");yield return Press();yield return Until(()=>SpatialCityTower.Lift.Moves,12,"It sets off");double from=footY;yield return Until(()=>SpatialCityTower.Lift.Rise>22,15,"It goes up");MenuCheckRequire(footY-from>20&&Math.Abs(footY-SpatialCityTower.Top.y-SpatialCityTower.Low-SpatialCityTower.Lift.Rise)<.2,"The player goes along: "+(footY-from));
            yield return Shot("07-rising");yield return Until(()=>SpatialCityTower.Lift.Rise>55,15,"Higher");yield return Shot("08-higher");footCamera.Turn(180,0);yield return Wait(.3f);yield return Shot("09-cabin-door");yield return Until(()=>SpatialCityTower.Lift.Here==1&&SpatialCityTower.Lift.Passes,20,"Up there");footCamera.Hold=.2f;yield return Walk(0,-4f,9,"Out on the deck");
            MenuCheckRequire(SpatialCityTower.Of(foot.Position.X,footY,foot.Position.Z)==SpatialCityTower.Place.Deck,"On the deck");yield return Shot("10-deck");
            System.Collections.IEnumerator Deck()
            {
            footCamera.Hold=1e6f;
            yield return Walk(-1.4f,-9.7f,14,"To the window");footCamera.Behind(foot.Heading);footCamera.Turn(0,6);yield return Wait(.6f);yield return Shot("11-view");SetRain(true);weather.Set(SpatialWeather.FrontFor(1),1,1);WeatherJumped();yield return Wait(1.5f);yield return Shot("24-deck-rain");SetRain(false);WeatherJumped();foreach(var (pa,pb,turn) in new[]{(1.2f,-5.2f,0),(7.4f,-1.2f,200),(-1.5f,8.0f,150)}){Appear(SpatialCityTower.At(pa,pb,SpatialCityTower.High),SpatialCityTower.Into*-1);footCamera.Turn(turn,0);yield return Wait(1);yield return Shot("25-deck-"+turn);}
            foreach(int k in new[]{0,3,6})
            {
                Indoor.Thing t=null;foreach(var q in SpatialCityTower.Things)if(q.What==ShopRooms.Use.Telescope&&q.Arg==k)t=q;MenuCheckRequire(t!=null,"A telescope");if(t==null)break;Appear(t.At,t.Way);yield return Wait(.6f);yield return Shot("12-side-"+k);MenuCheckRequire(towerText!=null,"At the telescope");yield return Press();MenuCheckRequire(scope!=null,"Looks through it");yield return Wait(.4f);yield return Shot("13-scope-"+k);yield return Press();MenuCheckRequire(scope==null,"Steps back");
            }
            foreach(var q in SpatialCityTower.Things)if(q.What==ShopRooms.Use.Staff&&q.Arg==1){Appear(q.At+q.Way*1.7f,q.Way*-1);yield return Wait(.7f);yield return Shot("14-cafe");yield return Press();MenuCheckRequire(InShop,"Coffee");yield return Press();EndAsk();yield return Wait(2);break;}
            foreach(var q in SpatialCityTower.Things)if(q.What==ShopRooms.Use.Seat&&!q.Taken&&q.At.y>footY-1){Appear(q.At+q.Way*.4f,q.Way);yield return Wait(.6f);yield return Press();yield return Until(()=>seatShare>=1,5,"Sits");footCamera.Turn(35,0);yield return Wait(.4f);yield return Shot("15-seat");yield return Press();yield return Until(()=>seatOn==null,5,"Stands up");break;}
            // The city by night.
            SetHour(20.5);foreach(var q in SpatialCityTower.Things)if(q.What==ShopRooms.Use.Telescope&&q.Arg==3){Appear(q.At,q.Way);yield return Wait(4);yield return Shot("17-night");footCamera.Turn(150,0);yield return Wait(1);yield return Shot("18-night-deck");}
            Appear(SpatialCityTower.At(0,-17),SpatialCityTower.Into);yield return Wait(4);yield return Shot("19-night-door");SetHour(13);Appear(SpatialCityTower.At(0,-4,SpatialCityTower.High),SpatialCityTower.Into);yield return Wait(1);
            }
            if(deck)Appear(SpatialCityTower.At(0,-3,SpatialCityTower.High),SpatialCityTower.Into);else{yield return Walk(-2.6f,-5,14,"Back");yield return Walk(0,-3,14,"To the doors again");}yield return Wait(.6f);if(!SpatialCityTower.Lift.Passes)yield return Press();yield return Until(()=>SpatialCityTower.Lift.Passes,5,"Open again");yield return Walk(0,.2f,8,"Into the cabin again");yield return Press();yield return Until(()=>SpatialCityTower.Lift.Here==0&&SpatialCityTower.Lift.Passes,45,"Down again");yield return Walk(0,-5,12,"Out of the lift");footCamera.Hold=.2f;yield return Walk(0,-16,16,"Out of the tower");MenuCheckRequire(!InTower,"Outside");yield return Shot("16-out");
        }
    }
}
#endif

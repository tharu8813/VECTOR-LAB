#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VectorLab.Research
{
    // The maps for somebody under the ground: the streets fade away, and the line with its trains, the platforms and the
    // stairs up to the street come out instead. The large map can be turned over to the other side at any time.
    public sealed partial class RefinedSkinPreview
    {
        private static readonly Color DeepEarth=new Color(.045f,.055f,.075f),DeepBore=new Color(.17f,.20f,.27f),DeepLine=new Color(.27f,.56f,1),DeepFloor=new Color(.33f,.38f,.47f),DeepWall=new Color(.66f,.72f,.82f),DeepThing=new Color(.20f,.23f,.30f),DeepExit=new Color(.98f,.80f,.16f);
        private bool MapBelow=>CityActive&&(Riding||Below);
        // From the streets (0) to what lies under them (1), on the small map and on the large one.
        private float mapDeep,bigDeep;
        private bool bigBelow;
        private static float Deepen(float now,bool below,bool still)=>still?below?1:0:Mathf.MoveTowards(now,below?1:0,Mathf.Min(Time.unscaledDeltaTime,.1f)*3.2f);
        private void TurnBig(){if(MetroTrack.Current==null)return;bigBelow=!bigBelow;bigOn=null;FootNoise(FootSound.Kind.Soft,.12f);}
        // Which signs belong on the side of the map that is shown.
        private bool OnThisSide(MapSpot s,bool below)=>!below||s.Id=="Metro";

        // The line with no more points than its bends need.
        private readonly Dictionary<MetroTrack,List<Vector2>> linePoints=new Dictionary<MetroTrack,List<Vector2>>();
        private static readonly Color DeepSecond=new Color(.24f,.76f,.38f);
        private static readonly Color DeepRail=new Color(.10f,.74f,.78f);
        private static Color LineColour(int line)=>line==0?DeepLine:line==1?DeepSecond:DeepRail;
        private List<Vector2> LinePoints(MetroTrack t)
        {
            if(linePoints.TryGetValue(t,out var line))return line;if(linePoints.Count>8)linePoints.Clear();line=new List<Vector2>();var from=t.At(0);var last=from;double way=0;bool fresh=true;line.Add(new Vector2(from.x,from.z));
            for(double s=2;s<t.Length;s+=2){var p=t.At(s);double h=Math.Atan2(p.z-last.z,p.x-last.x);if(fresh){way=h;fresh=false;}else if(Math.Abs(Math.IEEERemainder(h-way,2*Math.PI))>.07){line.Add(new Vector2(last.x,last.z));way=h;}last=p;}
            line.Add(line[0]);linePoints[t]=line;return line;
        }
        private static void Slab(Vector2 a,Vector2 b,float thick,Color color,float round)
        {
            var d=b-a;float l=d.magnitude;if(l<.01f)return;var old=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,a);UiRound(new Rect(a.x,a.y-thick*.5f,l,thick),color,Mathf.Min(round,Mathf.Min(l,thick)*.5f));GUI.matrix=old;
        }
        private void PaintBelow(Func<double,double,Vector2> at,Vector2 middle,float reach,float px,float metres,float deep,bool large)
        {
            var track=MetroTrack.Current;if(track==null||deep<=0)return;Color C(Color c,float a=1){c.a=a*deep;return c;}Vector2 V(Vector3 p)=>at(p.x,p.z);bool Seen(Vector2 p,float room)=>(p-middle).magnitude<(reach+room)*px;
            // The bore of the tunnel and the rails in it, never thinner than one can see.
            float bore=Mathf.Max(5.4f*px,7*menuScale),rail=Mathf.Max(1.5f*px,3*menuScale);
            for(int pass=0;pass<2;pass++)foreach(var one in MetroTrack.All)
            {
                var line=LinePoints(one);for(int i=1;i<line.Count;i++)
                {
                var a=at(line[i-1].x,line[i-1].y);var b=at(line[i].x,line[i].y);var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(middle-a,d)/Mathf.Max(.01f,d.sqrMagnitude));if(Seen(a+d*t,8))Stroke(a,b,pass==0?bore:rail,C(pass==0?DeepBore:LineColour(one.Line)));
                }
            }
            foreach(var station in SpatialCityEntrances.Ways)
            {
                var s=station.Station;int shown=Mathf.Clamp(indoor?.Site==s&&!Riding?inRoom:1,1,s.Halls.Length-1);float w=s.PlatformWide,edge=s.HallDeep-MetroLine.Edge;if(!Seen(V(s.At(w*.5f,edge*.5f)),w))continue;float rim=1.6f*menuScale;
                Slab(V(s.At(0,edge*.5f)),V(s.At(w,edge*.5f)),edge*px+rim*2,C(DeepWall),3*menuScale);Slab(V(s.At(.1f,edge*.5f)),V(s.At(w-.1f,edge*.5f)),edge*px-rim,C(DeepFloor),2*menuScale);
                if(metres>.75f)continue;
                // What stands there, the doors to the train, and the stairs up.
                foreach(var b in HouseOf(s).Rooms[shown].Things){float z=(b.Min.z+b.Max.z)*.5f;if(b.Min.y<s.LevelY(shown)+1.9f&&b.Max.x-b.Min.x<9&&b.Max.z-b.Min.z<9)Slab(at(b.Min.x,z),at(b.Max.x,z),(b.Max.z-b.Min.z)*px,C(DeepThing),menuScale);}
                foreach(var call in MetroTrack.At(s))if(call.Level==shown)for(int k=0;k<MetroLine.Doors;k++){float c=w*.5f+MetroLine.Door(k);Slab(V(call.At(c-MetroLine.DoorHalf,edge)),V(call.At(c+MetroLine.DoorHalf,edge)),Mathf.Max(.5f*px,2.4f*menuScale),C(DeepExit),menuScale);}
                Stairs(s.At(ShopRooms.StairWide*.5f,ShopRooms.StairFrom),s.At(ShopRooms.StairWide*.5f,ShopRooms.StairFrom+ShopRooms.StairLong),ShopRooms.StairWide);
            }
            // The passages to the street, and the hall with its shops where the platform does not lie under it.
            if(metres<=2.2f)foreach(var w in SpatialCityEntrances.Ways)
            {
                var s=w.Station;if(!Seen(V(s.At(21,0)),60))continue;foreach(int pass in new[]{0,1}){float grow=pass==0?3*menuScale:0;var ink=C(pass==0?DeepWall:DeepFloor);foreach(var f in w.Floors){float z=(f.Z0+f.Z1)*.5f;Slab(V(s.At(f.X0,z)),V(s.At(f.X1,z)),(f.Z1-f.Z0)*px+grow,ink,pass==0?2*menuScale:0);}
                float a=s.PlatformWide+.6f,b=MetroLine.Concourse;Slab(V(s.At(a,s.HallDeep*.5f)),V(s.At(b,s.HallDeep*.5f)),s.HallDeep*px+grow,ink,pass==0?2*menuScale:0);}
            }
            foreach(var e in SpatialCityEntrances.All)
            {
                if(metres>2.2f||!Seen(at(e.X,e.Z),14))continue;const float half=SpatialCityEntrances.Half;Slab(V(e.At(0,SpatialCityEntrances.From)),V(e.At(0,SpatialCityEntrances.End)),half*2*px+3*menuScale,C(DeepWall),2*menuScale);Slab(V(e.At(0,SpatialCityEntrances.From)),V(e.At(0,SpatialCityEntrances.End-.3f)),half*2*px,C(DeepFloor),menuScale);
                Stairs(e.At(0,SpatialCityEntrances.To),e.At(0,SpatialCityEntrances.From),half*2);
            }
            // The trains, where they are now.
            double time=MetroShown;foreach(var one in MetroTrack.All)for(int i=0;i<one.Trains;i++)
            {
                double s=one.Train(i,time,out _,out _,out _);for(int c=0;c<MetroLine.Cars;c++){var p=one.Car(s,c);var way=new Vector3(p.Way.x,0,p.Way.z).normalized*(MetroLine.Car*.5f-.35f);if(!Seen(V(p.At),12))continue;float wide=Mathf.Max(MetroLine.Half*2*px,5*menuScale);Slab(V(p.At-way),V(p.At+way),wide+2*menuScale,C(new Color(.03f,.05f,.10f)),3*menuScale);Slab(V(p.At-way),V(p.At+way),wide,C(Riding&&one.First+i==rideTrain&&c==rideCar?new Color(.55f,.76f,1):new Color(.90f,.93f,.97f)),2.5f*menuScale);}
            }
            // Steps with the way to the street at their upper end.
            void Stairs(Vector3 low,Vector3 high,float wide)
            {
                var a=V(low);var b=V(high);Slab(a,b,wide*px,C(new Color(.24f,.27f,.34f)),menuScale);int n=(int)Mathf.Clamp((b-a).magnitude/(4*menuScale),3,14);var side=new Vector2(-(b-a).y,(b-a).x).normalized*(wide*px*.42f);for(int i=1;i<n;i++){var p=Vector2.Lerp(a,b,i/(float)n);Stroke(p-side,p+side,1.2f*menuScale,C(DeepWall,.75f));}
                if(metres>1.2f)return;float r=(large?11:8.5f);var q=b/menuScale;UiBox(q.x-r-1.5f,q.y-r-1.5f,2*r+3,2*r+3,C(DeepEarth),5);UiBox(q.x-r,q.y-r,2*r,2*r,C(DeepExit),4);var ink=C(new Color(.08f,.08f,.10f));
                Stroke(new Vector2(q.x,q.y+r*.55f)*menuScale,new Vector2(q.x,q.y-r*.5f)*menuScale,2.2f*menuScale,ink);foreach(int e in new[]{-1,1})Stroke(new Vector2(q.x,q.y-r*.55f)*menuScale,new Vector2(q.x+e*r*.45f,q.y-r*.1f)*menuScale,2.2f*menuScale,ink);
            }
        }
        // Over the small map, in place of the next turn: where one is and when the train comes.
        private void DrawBelowCard(float x,float y,float wide,float tall)
        {
            var track=MetroTrack.Current;if(track==null)return;string name,more;string Soon(double t)=>Math.Max(1,(int)Math.Ceiling(t)).ToString(CultureInfo.InvariantCulture);
            if(Riding)
            {
                track=rideTrack;track.Train(rideTrain-track.First,MetroNow,out int stop,out double since,out _);bool stands=since<MetroLine.Stands;int to=stands?stop:(stop+1)%track.Stops.Length;double left=((track.Due[to]-track.Due[stop]-since)%track.Loop+track.Loop)%track.Loop;
                name=MetroLine.Name(track.Calls[to].Station,PlayerKorean);more=stands?Say("이번 역  ·  정차 중","This stop"):Say("다음 역  ·  "+Soon(left)+"초 뒤 도착","Next stop  ·  in "+Soon(left)+" s");
            }
            else if(indoor?.Site!=null&&indoor.Site.Sunk){name=MetroLine.Name(MetroLine.Stop(indoor.Site),PlayerKorean);if(inRoom<1){var ways=new List<string>();foreach(var c in MetroTrack.At(indoor.Site))ways.Add(MetroLine.Mark(c.Track.Line)+"-"+MetroLine.Way(c.Track.Line,c.Track.Way,PlayerKorean));more=string.Join("  ",ways);}else{var c=CallAt(new Vector3((float)foot.Position.X,0,(float)foot.Position.Z));if(c==null)return;double wait=MetroLine.Wait(c.Since(MetroNow),c.Track.Round);string to=MetroLine.Name(c.Next,PlayerKorean);more=wait<=0?Say(to+" 방면 · 정차 중","To "+to+": here"):Say(to+" 방면  "+Soon(wait)+"초","To "+to+"  "+Soon(wait)+" s");}}
            else{var station=StationAt(foot.Position.X,footY,foot.Position.Z);if(station==null)return;name=MetroLine.Name(MetroLine.Stop(station),PlayerKorean);more=Say("개찰구로 가는 길","Way to the gates");}
            UiBox(x,y,wide,tall,UiPanel,12);SpotSign("Metro",x+tall*.5f,y+tall*.5f,34,1);UiLabel(Scaled(x+tall,y+4,wide-tall-8,28),name,menuCard,UiText);UiLabel(Scaled(x+tall,y+31,wide-tall-8,20),Fit(more,unitLeft,wide-tall-8),unitLeft,UiMuted);
        }
        private void BelowTag(float x,float y,float wide,float alpha){if(alpha<=.01f)return;var c=DeepLine;c.a=.95f*alpha;UiBox(x,y,wide,22,c,6);UiLabel(Scaled(x,y,wide,21),Say("지하","Below"),unitStyle,new Color(1,1,1,alpha));}
    }
}
#endif

#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // A tick has three parts: what the driver wants and where the town's cars are, the car itself and the town after it,
    // and what follows from them. The middle one takes nearly all of the time and touches nothing of the engine. When the next frame will need a tick, its first
    // part is done after everything has been placed for this picture, car and town go on beside the drawing, and the last part comes when
    // the tick is due. In between no script runs: the first that does, the instruments, waits for the car.
    // The order is that of a tick done in one piece, and so is the result, to the last bit.
    public sealed partial class RefinedSkinPreview
    {
        private CarWorker carWorker;
        private bool ahead;
        // Off for comparing, and on small processors: -vector-physics-inline
        private readonly bool aheadOn=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-physics-inline")<0&&Environment.ProcessorCount>=4;
        private int aheadTicks,allTicks;private double aheadWaited;
        private void LookAhead()
        {
            drawnFrom=System.Diagnostics.Stopwatch.GetTimestamp();
            if(!aheadOn||aheadInline||ahead||!drivingMode||!running||failed||spatialSession==null||solver==null||BuildingScene||padDraft!=null||menu!=null&&menu.Open||completed>=limit||Time.timeScale<=0)return;
            // A scene just built may go back behind the menu before it has moved at all.
            if(completed==0)return;
            // Not for a tick that is not due yet: the car would be seen too early.
            if(tickClock.PendingSeconds+Time.unscaledDeltaTime<tickClock.TickSeconds)return;
            try{TickFirst();}catch(Exception e){StopOnError(e);return;}
            ahead=true;carWorker??=new CarWorker();carWorker.Begin(tickBeside??=()=>{TickCar();TickTown();});
        }
        private Action tickBeside;
        // Before any script looks at the car.
        private void JoinAhead()
        {
            if(drawnFrom!=0){drawnMs=(System.Diagnostics.Stopwatch.GetTimestamp()-drawnFrom)*1000.0/System.Diagnostics.Stopwatch.Frequency;drawnFrom=0;}
            if(!ahead||!carWorker.Busy)return;
            long from=System.Diagnostics.Stopwatch.GetTimestamp();try{carWorker.Finish();}catch(Exception e){ahead=false;StopOnError(e);}
            aheadWaited+=(System.Diagnostics.Stopwatch.GetTimestamp()-from)*1000.0/System.Diagnostics.Stopwatch.Frequency;
        }
        // A tick that is due: the rest of the one that was begun, or a whole one.
        private void NextTick()
        {
            allTicks++;if(!ahead){Tick();return;}
            using var marked=TickMark.Auto();ahead=false;aheadTicks++;carWorker.Finish();TickRest();
        }
        // Standing still: nothing half done is left behind.
        private void SettleAhead()
        {
            if(!ahead)return;ahead=false;
            try{carWorker.Finish();if(solver!=null&&!failed)TickRest();}catch(Exception e){failed=true;Debug.LogException(e,this);}
        }
        private void DropAhead(){carWorker?.Drop();ahead=false;}

        // Both ways in one drive, by turns of half a second, so that whatever else the computer does weighs on both:
        // -vector-render-frames <seconds> -vector-ahead-compare
        private readonly bool aheadCompare=Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-ahead-compare")>=0;
        private long drawnFrom;private double drawnMs,waitedBefore;private int comparing=-1,settling;
        private readonly System.Collections.Generic.List<float>[] compared={new System.Collections.Generic.List<float>(),new System.Collections.Generic.List<float>()};
        private readonly double[] comparedPhysics=new double[2],comparedDrawn=new double[2],comparedWait=new double[2];
        // How old the keys and pads are when their tick is done: they are read by the engine at the start of a frame.
        private long frameFrom,tickAsked;private readonly System.Collections.Generic.List<float>[] ages={new System.Collections.Generic.List<float>(),new System.Collections.Generic.List<float>()};
        private void NoteAge(){if(comparing>=0&&settling<=0)ages[comparing].Add((float)((System.Diagnostics.Stopwatch.GetTimestamp()-tickAsked)*1000.0/System.Diagnostics.Stopwatch.Frequency));}
        private void CompareAhead(float time,float ms)
        {
            if(!aheadCompare)return;int turn=(int)(time*2)%2;double waited=aheadWaited-waitedBefore;waitedBefore=aheadWaited;
            if(turn!=comparing){comparing=turn;aheadInline=turn==0;settling=3;return;}
            // The first frames still have something of the other way, and the first second is spent on loading.
            if(settling-->0||time<1)return;compared[turn].Add(ms);comparedPhysics[turn]+=framePhysicsMs;comparedDrawn[turn]+=drawnMs;comparedWait[turn]+=waited;
        }
        private string AheadReport()
        {
            string text="VECTOR LAB AHEAD COMPARE";
            for(int k=0;k<2;k++)
            {
                var all=compared[k];if(all.Count==0)continue;all.Sort();double sum=0;foreach(float v in all)sum+=v;int n=all.Count;
                text+=FormattableString.Invariant($" | {(k==0?"in one piece":"beside the drawing")}: {n} frames, ms mean {sum/n:F2} p50 {all[n/2]:F2} p95 {all[n*95/100]:F2} p99 {all[n*99/100]:F2}, physics {comparedPhysics[k]/n:F2} drawing {comparedDrawn[k]/n:F2} waited {comparedWait[k]/n:F2}");
                var old=ages[k];if(old.Count==0)continue;old.Sort();double years=0;foreach(float v in old)years+=v;
                text+=FormattableString.Invariant($", input age mean {years/old.Count:F2} p50 {old[old.Count/2]:F2} p95 {old[old.Count*95/100]:F2}");
            }
            return text;
        }

        // The same drive twice, in one piece and ahead of the picture: -vector-ahead-check [ticks [map]]
        private System.Collections.IEnumerator CheckAhead(int ticks)
        {
            string text="";bool good=true;scriptedDrive=true;aheadCheck=true;var maps=new[]{SpatialMap.Meadow,SpatialMap.CrashArea,SpatialMap.City};
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-vector-ahead-check");if(at+2<args.Length&&Enum.TryParse(args[at+2],out SpatialMap one))maps=new[]{one};
            foreach(var map in maps)
            {
                ulong first=0;
                for(int run=0;run<2;run++)
                {
                    aheadInline=run==0;spatialMap=map;ResetPreview();float late=Time.realtimeSinceStartup+90;
                    while((BuildingScene||spatialSession==null||!running&&completed==0)&&!failed&&Time.realtimeSinceStartup<late){if(!BuildingScene&&spatialSession!=null&&!running)RunPreview();yield return null;}
                    limit=ticks;aheadTicks=allTicks=0;aheadWaited=0;
                    while(completed<ticks&&!failed&&!outsideTrack&&Time.realtimeSinceStartup<late){if(!running)RunPreview();yield return null;}
                    if(failed||completed!=ticks){good=false;text+=$" | {map} stopped at {completed} of {ticks}, failed {failed}";break;}
                    if(run==0){first=seenSum;if(aheadTicks!=0)good=false;}
                    else{bool same=first==seenSum;good&=same&&aheadTicks>0;text+=FormattableString.Invariant($" | {map}: {(same?"equal":"DIFFERENT")} {seenSum:x16}, {aheadTicks} of {allTicks} ticks ahead, waited {aheadWaited:F0} ms, {DrivingForwardSpeed:F1} m/s, broken {brokenBeams}");}
                }
            }
            Debug.Log("VECTOR LAB AHEAD "+(good?"PASS":"FAIL")+text);aheadCheck=false;Application.Quit(good?0:1);
        }
        private bool aheadCheck,aheadInline;private ulong seenSum;
        // Pedals and wheel by the number of the tick alone.
        private void AheadScript()
        {
            float t=completed*Dt;scriptedThrottle=t%7<5?1:0;scriptedBrake=t%7>6.2f?.8f:0;scriptedReverse=0;scriptedSteer=Mathf.Sin(t*.9f)*.35f;
        }
        private void AheadSum()
        {
            void Mix(float v){seenSum=(seenSum^(uint)BitConverter.SingleToInt32Bits(v))*1099511628211UL;}
            if(completed==1)seenSum=1469598103934665603UL;
            for(int i=0;i<solver.NodeCount;i++){var p=solver.Position(i);var v=solver.Velocity(i);Mix(p.x);Mix(p.y);Mix(p.z);Mix(v.x);Mix(v.y);Mix(v.z);}Mix((float)powertrain.EngineRpm);Mix(steering);
            if(cityLife==null)return;
            foreach(var car in cityLife.Cars){Mix((float)car.Body.Position.X);Mix((float)car.Body.Position.Z);Mix((float)car.Body.Speed);}
            foreach(var who in cityLife.People){Mix((float)who.Position.X);Mix((float)who.Position.Z);}
        }
    }
}
#endif

using System;
using System.Globalization;

namespace VectorLab.Research
{
    // Times laps of the circuit from where the car is; it changes nothing about the car.
    // A lap counts when the whole course was driven, forwards and without leaving the track.
    public sealed class LapTimer
    {
        public const int Sectors=3;
        // A step along the course longer than this between two ticks is a short cut.
        private const double Jump=15;
        public const double ShownSeconds=5;
        private readonly double[] now=new double[Sectors],best=new double[Sectors];
        private double last,done,shown,away;
        private bool known;
        public bool Running { get; private set; }
        public bool Valid { get; private set; }
        public double Current { get; private set; }
        public double LastLap { get; private set; }
        public bool LastValid { get; private set; }
        public bool Record { get; private set; }
        public double Best { get; private set; }
        public int Laps { get; private set; }
        public int Sector { get; private set; }
        // Against the best lap at the last sector line; NaN when there is nothing to compare.
        public double Delta { get; private set; }=double.NaN;
        // A lap or a sector has just ended.
        public bool ShowsLap=>shown>0&&Sector==0&&LastLap>0;
        public bool ShowsDelta=>shown>0&&!double.IsNaN(Delta);
        public bool WrongWay=>away>1.5;
        // Share of the lap that is done.
        public double Progress=>Running?Math.Max(0,Math.Min(1,done/Circuit.Length)):0;
        // Once a tick, so a pause does not count.
        public void Sample(double dt,double x,double z)
        {
            if(!(dt>0))return;shown=Math.Max(0,shown-dt);if(Running)Current+=dt;
            if(!Circuit.Nearest(x,z,out var at)){if(Running)Valid=false;away=0;return;}
            double step=known?at.Along-last:0;if(step>Circuit.Length*.5)step-=Circuit.Length;else if(step<-Circuit.Length*.5)step+=Circuit.Length;
            if(!known){known=true;double to=at.Along-Circuit.LineAt;done=to>Circuit.Length*.5?to-Circuit.Length:to;}
            last=at.Along;done+=step;away=step<-.02?away+dt:step>.005?0:away;
            if(Running&&(Math.Abs(step)>Jump||Math.Abs(at.Side)>Circuit.TrackLimit&&!Circuit.InPit(x,z)))Valid=false;
            // How long ago the line was crossed within this tick.
            double Late(double line)=>step>1e-9?Math.Min(1,Math.Max(0,(done-line)/step))*dt:0;
            if(!Running)
            {
                if(step>0&&done>=0&&done-step<0)Begin(Late(0),0);
                else if(done>Circuit.Length*.5)done-=Circuit.Length;
                return;
            }
            // Back over the line: the lap is given up.
            if(done<-1){Running=false;Current=0;Sector=0;return;}
            double end=Circuit.Length*(Sector+1)/Sectors;
            if(step<=0||done<end)return;
            double late=Late(end),time=Current-late;now[Sector]=time;Delta=Best>0&&Valid?time-best[Sector]:double.NaN;shown=ShownSeconds;
            if(++Sector<Sectors)return;
            LastLap=time;LastValid=Valid;Laps++;Record=Valid&&(Best<=0||time<Best);
            if(Record){Best=time;Array.Copy(now,best,Sectors);}
            Begin(late,done-Circuit.Length);
        }
        private void Begin(double late,double from){Running=Valid=true;Current=late;done=from;Sector=0;}
        // A new car at the start; the best lap stays.
        public void Restart(){known=Running=Valid=LastValid=Record=false;Current=LastLap=last=done=shown=away=0;Laps=Sector=0;Delta=double.NaN;}
        public void Forget(){Restart();Best=0;Array.Clear(best,0,Sectors);}
        // The best lap as text, for the next sitting.
        public string Encode()=>Best>0?string.Join(";",Array.ConvertAll(best,x=>x.ToString("R",CultureInfo.InvariantCulture))):"";
        public bool Decode(string text)
        {
            var part=(text??"").Split(';');if(part.Length!=Sectors)return false;var read=new double[Sectors];double before=0;
            for(int i=0;i<Sectors;i++){if(!double.TryParse(part[i],NumberStyles.Float,CultureInfo.InvariantCulture,out read[i])||!(read[i]>before&&read[i]<36000))return false;before=read[i];}
            Array.Copy(read,best,Sectors);Best=read[Sectors-1];return true;
        }
        public static string Text(double seconds)
        {
            long ms=(long)Math.Round(Math.Max(0,seconds)*1000);return FormattableString.Invariant($"{ms/60000}:{ms/1000%60:00}.{ms%1000:000}");
        }
    }
}

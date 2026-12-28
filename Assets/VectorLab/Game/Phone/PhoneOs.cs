using System;
using System.Collections.Generic;

namespace VectorLab.Research
{
    // What the telephone in the hand of the player knows and does by itself: which screen it is on, where the focus is, what
    // came in, whom one is speaking with. Nothing of it draws, and it knows nothing of the town; the game fills its pages.
    public enum PhoneApp { Phone, Messages, Maps, Music, Camera, Photos, Bank, Transit, Taxi, Radio, Car, Weather, Clock, Calculator, Blocks, Health, Settings }
    public enum PhoneKey { Up, Down, Left, Right, Select, Back, Other }
    public enum PhoneContact { Police, Rescue, Tow, Valet, Taxi, Bank, Witness, Driver }

    // A value that follows its goal like something on a spring: quick at first, a trace beyond, then still.
    public struct PhoneSpring
    {
        public double At,Speed;
        public void Step(double goal,double dt,double stiff=260,double damp=26)
        {
            for(int i=0;i<4;i++){double h=Math.Min(dt,.1)/4;Speed+=((goal-At)*stiff-Speed*damp)*h;At+=Speed*h;}if(Math.Abs(goal-At)<.0005&&Math.Abs(Speed)<.005){At=goal;Speed=0;}
        }
    }

    public sealed class PhoneLine{public bool Mine;public string Text;public double When;}
    public sealed class PhoneThread{public PhoneContact With;public string Name;public readonly List<PhoneLine> Lines=new List<PhoneLine>();public int Unread;public double Last=>Lines.Count==0?0:Lines[Lines.Count-1].When;}
    public sealed class PhoneBanner{public PhoneApp App;public string Title,Text;public double Since,Until;public PhoneContact With;}
    public sealed class PhoneCall
    {
        public enum State { Rings, Comes, Talks, Ended }
        public PhoneContact With;public string Name,Says="";public State Now;public double Since,Talked,Ends=double.PositiveInfinity;public readonly List<string> Options=new List<string>();public int Pick;public bool Incoming,Answered;
    }
    // One entry of the list of calls.
    public sealed class PhoneRecent{public PhoneContact With;public string Name;public double When,Lasted;public bool Incoming,Missed;}

    public sealed class PhoneOs
    {
        public enum Screen { Locked, Home, App }
        public const int Columns=4,Dock=4;
        // The dock first, then the rows of the home screen.
        public static readonly PhoneApp[] InDock={PhoneApp.Phone,PhoneApp.Messages,PhoneApp.Maps,PhoneApp.Music};
        public static readonly PhoneApp[] OnHome={PhoneApp.Camera,PhoneApp.Photos,PhoneApp.Bank,PhoneApp.Transit,PhoneApp.Taxi,PhoneApp.Car,PhoneApp.Radio,PhoneApp.Weather,PhoneApp.Clock,PhoneApp.Health,PhoneApp.Calculator,PhoneApp.Blocks,PhoneApp.Settings};
        public static int HomeRows=>(OnHome.Length+Columns-1)/Columns;

        public bool Out{get;private set;}
        public Screen Now{get;private set;}=Screen.Locked;
        public PhoneApp App{get;private set;}
        // Focus on the home screen: column and row, the dock being the last row.
        public int Column{get;private set;}public int Row{get;private set;}
        // The page of the open app, 0 being its first, and the row in focus on each.
        private readonly List<(int Page,int Row,int Arg)> pages=new List<(int,int,int)>();
        public int Page=>pages.Count==0?0:pages[pages.Count-1].Page;public int Focus=>pages.Count==0?0:pages[pages.Count-1].Row;public int Arg=>pages.Count==0?0:pages[pages.Count-1].Arg;public int Depth=>pages.Count;
        public double Clock{get;private set;}
        // How far things have moved: up into view, unlocked, an app out of its icon, the call over everything, the next page pushed in.
        public PhoneSpring Shown,Unlocked,Opened,Calling,Pushed;public double PushFrom{get;private set;}
        public readonly List<PhoneBanner> Banners=new List<PhoneBanner>(),Missed=new List<PhoneBanner>();
        public readonly List<PhoneThread> Threads=new List<PhoneThread>();public readonly List<PhoneRecent> Recents=new List<PhoneRecent>();
        public PhoneCall Call{get;private set;}
        public bool Silent;public int Wallpaper;public double LastUsed{get;private set;}=-1e9;
        public readonly PhoneCalculator Calculator=new PhoneCalculator();public readonly PhoneBlocks Blocks=new PhoneBlocks(20261228);public readonly PhoneWatch Watch=new PhoneWatch();
        // Small sounds the last inputs made, for whoever plays them.
        public enum Noise { Tap, Lock, Unlock, Banner, Hang }
        public readonly Queue<Noise> Noises=new Queue<Noise>();
        private void Sound(Noise n){if(Noises.Count<8)Noises.Enqueue(n);}

        public bool Busy=>Call!=null&&Call.Now!=PhoneCall.State.Ended;
        public PhoneApp Focused=>Row>=HomeRows?InDock[Math.Min(Column,Dock-1)]:OnHome[Math.Min(Row*Columns+Column,OnHome.Length-1)];
        public int Badge(PhoneApp a){int n=0;if(a==PhoneApp.Messages)foreach(var t in Threads)n+=t.Unread;if(a==PhoneApp.Phone)foreach(var r in Recents)if(r.Missed)n++;return n;}

        public void TakeOut()
        {
            if(Out)return;Out=true;
            // Used a moment ago it is still open.
            if(Clock-LastUsed>25&&!Busy){Now=Screen.Locked;Unlocked=default;Opened=default;}else if(Now==Screen.Locked)Now=Screen.Home;Sound(Noise.Unlock);
        }
        public void PutAway(){if(!Out)return;Out=false;LastUsed=Clock;Sound(Noise.Lock);}
        public void Open(PhoneApp app,int page=0,int arg=0)
        {
            Now=Screen.App;App=app;pages.Clear();pages.Add((0,0,0));if(page!=0)pages.Add((page,0,arg));Pushed=new PhoneSpring{At=1};int dock=Array.IndexOf(InDock,app),at=Array.IndexOf(OnHome,app);if(dock>=0){Row=HomeRows;Column=dock;}else if(at>=0){Row=at/Columns;Column=at%Columns;}
            if(app==PhoneApp.Phone)foreach(var r in Recents)r.Missed=false;
        }
        public void Home(){Now=Screen.Home;}
        // A further page of the same app, or back from it.
        public void Push(int page,int arg=0){pages.Add((page,0,arg));Pushed=default;PushFrom=1;}
        public bool Pop(){if(pages.Count<2)return false;pages.RemoveAt(pages.Count-1);Pushed=default;PushFrom=-1;return true;}
        public void Aim(int row){if(pages.Count>0){var p=pages[pages.Count-1];p.Row=row;pages[pages.Count-1]=p;}}
        // Moves the focus in a list of that many rows. True when it moved.
        public bool Moves(PhoneKey key,int rows){if(key!=PhoneKey.Up&&key!=PhoneKey.Down||rows<=0)return false;int to=Math.Max(0,Math.Min(rows-1,Focus+(key==PhoneKey.Down?1:-1)));if(to==Focus)return false;Aim(to);Sound(Noise.Tap);return true;}

        public enum Asks { Nothing, PutAway, App, Launch, Option, Answer, Hang }
        // What a button means where one is. For the page of an app the game answers itself.
        public Asks Press(PhoneKey key)
        {
            if(!Out)return Asks.Nothing;LastUsed=Clock;
            if(Call!=null)
            {
                var c=Call;if(c.Now==PhoneCall.State.Ended)return Asks.Nothing;
                if(key==PhoneKey.Back||key==PhoneKey.Other)return Asks.Hang;
                if(c.Now==PhoneCall.State.Comes)return key==PhoneKey.Select?Asks.Answer:Asks.Nothing;
                if(c.Options.Count>0){if(key==PhoneKey.Up||key==PhoneKey.Down){int to=Math.Max(0,Math.Min(c.Options.Count-1,c.Pick+(key==PhoneKey.Down?1:-1)));if(to!=c.Pick)Sound(Noise.Tap);c.Pick=to;return Asks.Nothing;}if(key==PhoneKey.Select){Sound(Noise.Tap);return Asks.Option;}}
                return Asks.Nothing;
            }
            if(Now==Screen.Locked){if(key==PhoneKey.Back)return Asks.PutAway;if(key==PhoneKey.Select||key==PhoneKey.Up){Now=Screen.Home;Sound(Noise.Unlock);}return Asks.Nothing;}
            if(Now==Screen.App)return Asks.App;
            int rows=HomeRows;switch(key)
            {
                case PhoneKey.Back:return Asks.PutAway;case PhoneKey.Select:Sound(Noise.Tap);Open(Focused);return Asks.Launch;
                case PhoneKey.Left:if(Column>0)Column--;else if(Row>0&&Row<rows){Row--;Column=Columns-1;}Sound(Noise.Tap);break;case PhoneKey.Right:{int most=Row==rows?Dock:Math.Min(Columns,OnHome.Length-Row*Columns);if(Column<most-1)Column++;else if(Row<rows){Row++;Column=0;}Sound(Noise.Tap);break;}
                case PhoneKey.Up:if(Row>0){Row--;Column=Math.Min(Column,Math.Min(Columns,OnHome.Length-Row*Columns)-1);Sound(Noise.Tap);}break;case PhoneKey.Down:if(Row<rows){Row++;if(Row<rows)Column=Math.Min(Column,Math.Min(Columns,OnHome.Length-Row*Columns)-1);Sound(Noise.Tap);}break;
            }
            return Asks.Nothing;
        }
        // Back in an app: a page less, else to the home screen.
        public void Backs(){Sound(Noise.Tap);if(!Pop())Home();}

        // ---- what comes in ----

        public PhoneThread Thread(PhoneContact with,string name){foreach(var t in Threads)if(t.With==with)return t;var made=new PhoneThread{With=with,Name=name};Threads.Add(made);return made;}
        public void Message(PhoneContact with,string name,string text,bool mine=false)
        {
            var t=Thread(with,name);t.Lines.Add(new PhoneLine{Mine=mine,Text=text,When=Clock});if(t.Lines.Count>60)t.Lines.RemoveAt(0);Threads.Sort((a,b)=>b.Last.CompareTo(a.Last));
            if(mine)return;bool seen=Out&&Now==Screen.App&&App==PhoneApp.Messages&&Page==1&&Arg==(int)with;if(seen)return;t.Unread++;Notify(PhoneApp.Messages,name,text,with);
        }
        public void Notify(PhoneApp app,string title,string text,PhoneContact with=default)
        {
            foreach(var o in Banners)if(o.App==app&&o.With==with&&o.Until>Clock+.4)o.Until=Clock+.4;
            var b=new PhoneBanner{App=app,Title=title,Text=text,With=with,Since=Clock,Until=Clock+5.5};Banners.Add(b);Missed.Insert(0,b);if(Missed.Count>4)Missed.RemoveAt(4);if(!Silent)Sound(Noise.Banner);
        }

        // ---- calls ----

        public PhoneCall Dial(PhoneContact with,string name){if(Busy)return null;return Call=new PhoneCall{With=with,Name=name,Now=PhoneCall.State.Rings,Since=Clock};}
        public PhoneCall Rings(PhoneContact with,string name){if(Busy)return null;return Call=new PhoneCall{With=with,Name=name,Now=PhoneCall.State.Comes,Since=Clock,Incoming=true};}
        public void Answer(){if(Call==null||Call.Now==PhoneCall.State.Ended||Call.Now==PhoneCall.State.Talks)return;Call.Now=PhoneCall.State.Talks;Call.Answered=true;Call.Talked=Clock;}
        public void Hang()
        {
            if(!Busy)return;var c=Call;c.Now=PhoneCall.State.Ended;c.Ends=Clock+.9;c.Options.Clear();Sound(Noise.Hang);Recents.Insert(0,new PhoneRecent{With=c.With,Name=c.Name,When=Clock,Lasted=c.Answered?Clock-c.Talked:0,Incoming=c.Incoming,Missed=c.Incoming&&!c.Answered});if(Recents.Count>20)Recents.RemoveAt(20);
        }

        public void Step(double dt)
        {
            Clock+=dt;Watch.Step(dt);Shown.Step(Out?1:0,dt,230,27);Unlocked.Step(Now==Screen.Locked?0:1,dt,210,27);Opened.Step(Now==Screen.App?1:0,dt,250,27);Calling.Step(Busy?1:0,dt,230,28);Pushed.Step(1,dt,260,30);
            Banners.RemoveAll(b=>Clock>b.Until);if(Call!=null)
            {
                if(Call.Now==PhoneCall.State.Comes&&Clock>Call.Since+18)Hang();if(Call.Now==PhoneCall.State.Talks&&Clock>Call.Ends)Hang();if(Call.Now==PhoneCall.State.Ended&&Clock>Call.Ends)Call=null;
            }
            if(Out&&Now==Screen.App&&App==PhoneApp.Messages&&Page==1)foreach(var t in Threads)if((int)t.With==Arg)t.Unread=0;
        }
    }

    // Four functions, sign, percent; as one knows it from a telephone.
    public sealed class PhoneCalculator
    {
        public static readonly string[] Keys={"C","±","%","÷","7","8","9","×","4","5","6","−","1","2","3","+","0","00",".","="};
        public int Pick=12;public string Text{get;private set;}="0";private double kept;private string pending="";private bool fresh=true;
        public string Pending=>pending;
        public void Move(PhoneKey k){int c=Pick%4,r=Pick/4;if(k==PhoneKey.Left)c=Math.Max(0,c-1);if(k==PhoneKey.Right)c=Math.Min(3,c+1);if(k==PhoneKey.Up)r=Math.Max(0,r-1);if(k==PhoneKey.Down)r=Math.Min(4,r+1);Pick=r*4+c;}
        public void Press(string key)
        {
            var inv=System.Globalization.CultureInfo.InvariantCulture;double now=double.TryParse(Text,System.Globalization.NumberStyles.Float,inv,out double v)?v:0;
            if(key.Length>0&&(char.IsDigit(key[0])||key==".")){if(fresh){Text=key=="."?"0.":key=="00"?"0":key;fresh=false;}else if(key!="."||!Text.Contains("."))if(Text.Length+key.Length<=12)Text=Text=="0"&&key!="."?key=="00"?"0":key:Text+key;return;}
            switch(key){case "C":Text="0";kept=0;pending="";fresh=true;return;case "±":Show(-now);return;case "%":Show(now/100);return;}
            if(pending!=""&&!fresh){double r=pending=="+"?kept+now:pending=="−"?kept-now:pending=="×"?kept*now:now==0?double.NaN:kept/now;Show(r);now=r;}
            kept=now;pending=key=="="?"":key;fresh=true;
            void Show(double x)=>Text=double.IsNaN(x)||double.IsInfinity(x)?"0으로 나눌 수 없음":Math.Abs(x)>=1e12?x.ToString("0.####e0",inv):Math.Round(x,8).ToString("0.########",inv);
        }
    }
    // Slide the numbers together: equal ones become one, twice as large.
    public sealed class PhoneBlocks
    {
        public const int Size=4;public readonly int[] Cells=new int[Size*Size];public int Score{get;private set;}public int Best{get;private set;}public bool Over{get;private set;}private uint seed;
        // The place that was filled last, for a small pop.
        public int Fresh{get;private set;}=-1;public double Moved{get;set;}
        public PhoneBlocks(uint seed){this.seed=seed;Restart();}
        private int Next(int n){unchecked{seed=seed*1664525u+1013904223u;}return (int)((seed>>10)%(uint)n);}
        public void Restart(){Array.Clear(Cells,0,Cells.Length);Score=0;Over=false;Adds();Adds();}
        private void Adds(){int free=0;foreach(int c in Cells)if(c==0)free++;if(free==0)return;int k=Next(free);for(int i=0;i<Cells.Length;i++)if(Cells[i]==0&&k--==0){Cells[i]=Next(10)==0?4:2;Fresh=i;return;}}
        private bool Slides(PhoneKey k,bool act)
        {
            bool moved=false;var line=new int[Size];for(int a=0;a<Size;a++)
            {
                int At(int b)=>k==PhoneKey.Left?a*Size+b:k==PhoneKey.Right?a*Size+Size-1-b:k==PhoneKey.Up?b*Size+a:(Size-1-b)*Size+a;int n=0;bool joined=false;Array.Clear(line,0,Size);
                for(int b=0;b<Size;b++){int v=Cells[At(b)];if(v==0)continue;if(n>0&&!joined&&line[n-1]==v){line[n-1]=v*2;joined=true;if(act){Score+=v*2;Best=Math.Max(Best,Score);}}else{line[n++]=v;joined=false;}}
                for(int b=0;b<Size;b++){if(Cells[At(b)]!=line[b])moved=true;if(act)Cells[At(b)]=line[b];}
            }
            return moved;
        }
        public bool Slide(PhoneKey k){if(Over||k>PhoneKey.Right||!Slides(k,false))return false;Slides(k,true);Adds();Over=true;for(var t=PhoneKey.Up;t<=PhoneKey.Right;t++)if(Slides(t,false))Over=false;return true;}
    }
    // Stopwatch and timer.
    public sealed class PhoneWatch
    {
        public bool Runs{get;private set;}public double Time{get;private set;}public readonly List<double> Laps=new List<double>();public int Minutes=3;public double Left{get;private set;}public bool Counts{get;private set;}public bool Rang;
        public void Toggle(){Runs=!Runs;}public void Lap(){if(Runs)Laps.Insert(0,Time);else{Time=0;Laps.Clear();}}
        public void Count(){if(Counts){Counts=false;Left=0;}else{Left=Minutes*60;Counts=true;}}
        public void Step(double dt){if(Runs)Time+=dt;if(Counts&&(Left-=dt)<=0){Counts=false;Left=0;Rang=true;}}
    }
}

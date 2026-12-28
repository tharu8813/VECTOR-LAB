using System;

namespace VectorLab.Research
{
    // What the navigation says and when: from afar, shortly before a turn, and at it.
    public sealed class GuideWords
    {
        private int number=-1,reckonings,said=-1;
        private double at=-1,busy;
        private bool late;
        private bool was;
        private TownGuide.Turn turn;
        private static string Way(TownGuide.Turn t,bool korean)=>t switch
        {
            TownGuide.Turn.Left=>korean?"좌회전":"turn left",TownGuide.Turn.Right=>korean?"우회전":"turn right",TownGuide.Turn.Around=>korean?"유턴":"make a U-turn",TownGuide.Turn.Bus=>korean?"버스 승차":"take the bus",TownGuide.Turn.Metro=>korean?"지하철 승차":"take the metro",TownGuide.Turn.Alight=>korean?"하차":"get off",_=>korean?"목적지":"your destination"
        };
        private static string Metres(double metres,bool korean){int m=(int)Math.Round(metres/(metres>=200?100:50))*(metres>=200?100:50);return korean?m+"미터":m+" metres";}
        // One sentence, or null while there is nothing to say. Speed in m/s.
        // It lets itself finish: about eight syllables a second.
        public string Step(TownGuide g,double speed,bool onFoot,bool korean,double seconds)
        {
            busy=Math.Max(0,busy-seconds);string text=Think(g,speed,onFoot,korean);if(text!=null)busy=.35+text.Length*(korean?.125:.065);return text;
        }
        private string Think(TownGuide g,double speed,bool onFoot,bool korean)
        {
            if(g==null)return null;
            if(!g.Active)
            {
                bool ended=was;was=false;number=g.Number;said=-1;
                return ended&&g.Arrived?korean?"목적지 부근에 도착했습니다. 안내를 종료합니다.":"You have arrived. Guidance has ended.":null;
            }
            if(!was||g.Number!=number)
            {
                bool again=was&&g.Reckonings!=reckonings;bool first=!was;was=true;number=g.Number;reckonings=g.Reckonings;said=-1;late=false;turn=g.Next;at=g.NextIn;
                if(first)return korean?"경로 안내를 시작합니다. "+Ahead(g,true):"Guidance has started. "+Ahead(g,false);
                if(again)return korean?"경로를 벗어나 다시 탐색했습니다. "+Ahead(g,true):"The route has been changed. "+Ahead(g,false);
            }
            bool next=g.Next!=turn||g.NextIn>at+15;turn=g.Next;at=g.NextIn;if(next){said=-1;late=true;}if(busy>0)return null;next=late;late=false;
            // The faster, the earlier.
            double near=onFoot?18:Math.Max(45,speed*5.5),now=onFoot?7:Math.Max(16,speed*2);int step=g.NextIn<now?2:g.NextIn<near+15?1:!onFoot&&g.NextIn<330?0:-1;
            if(step<0||step<=said)return null;
            // A turn right after another one is told at once.
            bool follows=next&&g.NextIn<130;bool begins=said<0;said=step;string way=Way(g.Next,korean);bool end=g.Next==TownGuide.Turn.Arrive;
            if(step==2)return begins&&!follows||end?null:korean?way+"입니다.":char.ToUpperInvariant(way[0])+way.Substring(1)+".";
            if(follows&&!end&&step<2&&g.NextIn<now+speed*2.6+12){said=2;return korean?"이어서 바로 "+way+"입니다.":"Then immediately "+way+".";}
            if(follows&&!end&&step<2){said=Math.Max(said,g.NextIn<near+15?1:0);return korean?"이어서 "+Metres(Math.Max(50,g.NextIn),true)+" 앞, "+way+"입니다.":"Then, in "+Metres(Math.Max(50,g.NextIn),false)+", "+way+".";}
            if(end)return step==1?korean?"잠시 후 목적지 부근입니다.":"Your destination is just ahead.":null;
            return step==1?korean?"잠시 후 "+way+"입니다.":"Shortly, "+way+".":begins&&g.NextIn<200?null:korean?Metres(g.NextIn,true)+" 앞, "+way+"입니다.":"In "+Metres(g.NextIn,false)+", "+way+".";
        }
        private string Ahead(TownGuide g,bool korean)
        {
            if(g.Next==TownGuide.Turn.Arrive)return korean?"목적지까지 "+Metres(Math.Max(50,g.NextIn),true)+"입니다.":"Your destination is "+Metres(Math.Max(50,g.NextIn),false)+" ahead.";
            // So near that nothing more can be said before it.
            said=g.NextIn<70?2:g.NextIn<130?1:g.NextIn<330?0:-1;if(said==2)return korean?"곧 "+Way(g.Next,true)+"입니다.":"Very soon, "+Way(g.Next,false)+".";
            return korean?Metres(Math.Max(50,g.NextIn),true)+" 앞, "+Way(g.Next,true)+"입니다.":"In "+Metres(Math.Max(50,g.NextIn),false)+", "+Way(g.Next,false)+".";
        }
    }
}

using System;
using VectorLab.Research;

namespace VectorLab
{
    // Automated checks for PhoneOs: lock/unlock, home grid & dock navigation, app push/pop, notifications,
    // call lifecycle, calculator arithmetic, 2048 blocks game, and stopwatch/timer.
    public static class PhoneChecks
    {
        public static void Run()
        {
            var p=new PhoneOs();
            void Step(double sec){for(double t=0;t<sec;t+=.025)p.Step(.025);}
            void Need(bool ok,string msg){if(!ok)throw new Exception("PHONE CHECK FAIL | "+msg);}

            // 1. Take out -> Locked -> Unlock -> Home -> Navigate -> Launch -> Back -> Put away
            Need(!p.Out,"Starts pocketed");
            p.TakeOut();Step(.5);
            Need(p.Out&&p.Now==PhoneOs.Screen.Locked,"Starts on lock screen");
            Need(p.Shown.At>.9,"Slides into view");
            Need(p.Press(PhoneKey.Select)==PhoneOs.Asks.Nothing&&p.Now==PhoneOs.Screen.Home,"Unlocks to home screen");
            Step(.5);Need(p.Unlocked.At>.9,"Unlock spring settles");

            // Navigate down to dock
            for(int i=0;i<PhoneOs.HomeRows;i++)p.Press(PhoneKey.Down);
            Need(p.Row==PhoneOs.HomeRows&&p.Focused==PhoneApp.Phone,"Reaches Phone in dock");
            Need(p.Press(PhoneKey.Select)==PhoneOs.Asks.Launch&&p.Now==PhoneOs.Screen.App&&p.App==PhoneApp.Phone,"Launches Phone app");
            p.Push(1,42);Need(p.Page==1&&p.Arg==42&&p.Depth==2,"Pushes subpage");
            p.Backs();Need(p.Page==0&&p.Depth==1,"Pops subpage");
            p.Backs();Need(p.Now==PhoneOs.Screen.Home,"Returns to home screen");
            Need(p.Press(PhoneKey.Back)==PhoneOs.Asks.PutAway,"Back on home asks to put away");
            p.PutAway();Step(.5);Need(!p.Out&&p.Shown.At<.1,"Slides away");

            // 2. Quick re-open stays unlocked
            p.TakeOut();Need(p.Now==PhoneOs.Screen.Home,"Quick re-open skips lock screen");

            // 3. Messages & unread badges & banners
            p.Message(PhoneContact.Tow,"Tow","Truck dispatched");
            Need(p.Badge(PhoneApp.Messages)==1&&p.Banners.Count==1,"Unread badge and banner added");
            p.Open(PhoneApp.Messages,1,(int)PhoneContact.Tow);Step(.1);
            Need(p.Badge(PhoneApp.Messages)==0,"Reading thread clears unread badge");

            // 4. Call lifecycle
            var call=p.Dial(PhoneContact.Tow,"Tow");
            Need(call!=null&&p.Busy&&call.Now==PhoneCall.State.Rings,"Dialing starts ringing");
            p.Answer();call.Options.Add("Accident");call.Options.Add("Hang up");
            Need(call.Now==PhoneCall.State.Talks,"Answered call talks");
            p.Press(PhoneKey.Down);Need(call.Pick==1,"D-pad moves call option");
            Need(p.Press(PhoneKey.Select)==PhoneOs.Asks.Option,"Select picks call option");
            p.Hang();Step(1.2);
            Need(!p.Busy&&p.Call==null&&p.Recents.Count==1,"Call ends and logs to recents");

            // 5. Calculator
            var c=p.Calculator;
            c.Press("C");c.Press("1");c.Press("2");c.Press("+");c.Press("3");c.Press("0");c.Press("=");
            Need(c.Text=="42","Calculator 12+30=42, got "+c.Text);
            c.Press("÷");c.Press("0");c.Press("=");
            Need(c.Text.Contains("0"),"Calculator div-by-0 handled");

            // 6. 2048 Blocks
            var b=p.Blocks;int nonZero=0;foreach(int v in b.Cells)if(v>0)nonZero++;
            Need(nonZero==2,"2048 starts with 2 tiles");
            bool moved=false;for(var k=PhoneKey.Up;k<=PhoneKey.Right;k++)if(b.Slide(k)){moved=true;break;}
            Need(moved,"2048 slides tiles");

            // 7. Stopwatch & Timer
            var w=p.Watch;
            w.Toggle();Step(1.0);w.Lap();
            Need(w.Time>.9&&w.Laps.Count==1,"Stopwatch runs and records lap");
            w.Minutes=1;w.Count();Step(61.0);
            Need(!w.Counts&&w.Rang,"Timer finishes and rings");

            // 8. The third button and Back end a call; an unanswered one is missed; a silent phone makes no sound
            p.Silent=true;p.Noises.Clear();p.Notify(PhoneApp.Clock,"a","b");Need(p.Noises.Count==0,"Silent stays silent");p.Silent=false;
            p.Rings(PhoneContact.Taxi,"Taxi");Need(p.Press(PhoneKey.Select)==PhoneOs.Asks.Answer&&p.Press(PhoneKey.Back)==PhoneOs.Asks.Hang,"A answers, B hangs up");Step(20);Need(p.Call==null&&p.Recents[0].Missed&&p.Badge(PhoneApp.Phone)==1,"Left ringing it is missed");p.Open(PhoneApp.Phone);Need(p.Badge(PhoneApp.Phone)==0,"Seen in the list");

            // 9. Every app can be reached with the cross from every other place, and nothing leaves the grid
            p.Home();var seen=new System.Collections.Generic.HashSet<PhoneApp>();for(int i=0;i<4;i++)p.Press(PhoneKey.Left);for(int r=0;r<9;r++)p.Press(PhoneKey.Up);for(int i=0;i<40;i++){seen.Add(p.Focused);p.Press(PhoneKey.Right);}int expected=PhoneOs.InDock.Length+PhoneOs.OnHome.Length;Need(seen.Count==expected,"All apps in one row of presses: "+seen.Count+" (expected "+expected+")");
            var dice=new Random(4);for(int i=0;i<4000;i++){p.Press((PhoneKey)dice.Next(4));Need(p.Row>=0&&p.Row<=PhoneOs.HomeRows&&p.Column>=0&&p.Column<PhoneOs.Columns&&Enum.IsDefined(typeof(PhoneApp),p.Focused),"Off the grid");}

            // 10. 2048 to its end, never losing a number on the way
            var game=new PhoneBlocks(7);for(int i=0;i<4000&&!game.Over;i++){int before=0,after=0;foreach(int v in game.Cells)before+=v;if(!game.Slide((PhoneKey)dice.Next(4)))continue;foreach(int v in game.Cells)after+=v;Need(after==before+2||after==before+4,"A number is lost: "+before+" to "+after);}Need(game.Over&&game.Score>0,"The game ends");

            // 11. BankStatementLedger records tagged deposits/payments and caps history
            var ledger=new BankStatementLedger();var bw=new TownWallet();
            ledger.Step(0,bw,"Deposit","Payment");
            ledger.TagNext("Fuel station");bw.Pay(50000);ledger.Step(10,bw,"Deposit","Payment");
            ledger.TagNext("Delivery");bw.Earn(15000);ledger.Step(20,bw,"Deposit","Payment");
            Need(ledger.Entries.Count==2&&ledger.Entries[0].At=="Delivery"&&ledger.Entries[0].Won==15000&&ledger.Entries[1].At=="Fuel station"&&ledger.Entries[1].Won==-50000,"Bank ledger tracks tagged deltas");

            Console.WriteLine($"VECTOR LAB PHONE OS PASS | {PhoneOs.InDock.Length+PhoneOs.OnHome.Length} apps, lock/home/dock/messages/calls/calc/2048/watch/ledger ok");
        }
    }
}

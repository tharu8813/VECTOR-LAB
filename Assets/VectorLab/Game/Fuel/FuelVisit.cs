using System;

namespace VectorLab.Research
{
    // One visit to a self-service pump: choose and pay, open the flap, take the nozzle,
    // put it in, hold the trigger, hang it up, shut the flap.
    public sealed class FuelVisit
    {
        public enum Place { Holder, Hand, Car }
        public enum Act { None, Pay, Confirm, EngineOff, OpenFlap, ShutFlap, Take, Insert, Remove, HangUp }
        // Won for a litre, litres a second with the trigger pulled.
        public const int Price=1689;
        public const double Rate=38/60.0,Slow=5/60.0,Opens=.5;
        // Won; 0 fills the tank.
        public static readonly int[] Amounts={0,30000,50000,70000};
        public int Choice { get; private set; }
        public bool Choosing { get; private set; }
        public bool Paid { get; private set; }
        public bool Flap { get; private set; }
        public Place Nozzle { get; private set; }=Place.Holder;
        public double Litres { get; private set; }
        public int Won=>(int)Math.Round(Litres*Price);
        // The nozzle has shut itself: the tank is full or the money is used up.
        public bool Stopped { get; private set; }
        public double Flow { get; private set; }
        public bool Clicked { get; private set; }
        // Which pump it is, -1 for none.
        public int Pump { get; private set; }=-1;
        public bool Busy=>Nozzle!=Place.Holder;
        // The last finished visit, for the receipt.
        public double LastLitres { get; private set; }
        public int LastWon { get; private set; }

        public void Turn(int by){if(Choosing)Choice=(Choice+by%Amounts.Length+Amounts.Length)%Amounts.Length;}
        public void Cancel(){Choosing=false;}
        // What the key does here. Pump: the one within reach or -1.
        public Act Next(int pump,bool flap,bool engineOn)
        {
            if(Choosing)return pump<0?Act.None:Act.Confirm;
            // Pump and flap may both be within reach: what comes next is meant.
            if(pump>=0&&pump==Pump&&Nozzle==Place.Hand&&Litres>0)return Act.HangUp;
            if(flap&&Flap&&Nozzle==Place.Holder&&!Paid)return Act.ShutFlap;
            if(flap&&Nozzle==Place.Hand)return Flap?Act.Insert:Act.OpenFlap;
            if(flap&&Nozzle==Place.Car)return Act.Remove;
            if(pump>=0)
            {
                if(Nozzle==Place.Hand)return pump==Pump?Act.HangUp:Act.None;
                if(Nozzle==Place.Car)return Act.None;
                if(engineOn)return Act.EngineOff;
                return Paid&&pump==Pump?Act.Take:Act.Pay;
            }
            if(flap)return Flap?Act.ShutFlap:Act.OpenFlap;
            return Act.None;
        }
        public Act Do(int pump,bool flap,bool engineOn)
        {
            var act=Next(pump,flap,engineOn);
            switch(act)
            {
                case Act.Pay:Choosing=true;break;
                case Act.Confirm:Choosing=false;Paid=true;Pump=pump;Litres=0;Stopped=false;break;
                case Act.OpenFlap:Flap=true;break;
                case Act.ShutFlap:Flap=false;break;
                case Act.Take:Nozzle=Place.Hand;break;
                case Act.Insert:Nozzle=Place.Car;break;
                case Act.Remove:Nozzle=Place.Hand;Flow=0;break;
                case Act.HangUp:
                    Nozzle=Place.Holder;
                    // Nothing poured: the choice still stands.
                    if(Litres>0){LastLitres=Litres;LastWon=Won;Paid=false;Pump=-1;}
                    break;
            }
            return act;
        }
        // The car went away with it: the hose lets go.
        public bool Snatch(){if(Nozzle==Place.Holder)return false;Nozzle=Place.Holder;Flow=0;LastLitres=Litres;LastWon=Won;Paid=false;Pump=-1;return true;}
        public void Step(bool trigger,bool engineOn,FuelTank tank,double dt)
        {
            Clicked=false;double want=0;
            if(Nozzle==Place.Car&&trigger&&!Stopped&&!engineOn)
            {
                double left=Amounts[Choice]==0?double.PositiveInfinity:Amounts[Choice]/(double)Price-Litres,room=FuelTank.Capacity-tank.Litres;
                // The last of a paid sum runs slowly, so that it ends on the won.
                want=left<.6?Slow:Rate;
                if(left<=1e-6||room<=1e-6){Stopped=Clicked=true;want=0;}
            }
            Flow+=Math.Max(-dt*Rate/.12,Math.Min(dt*Rate/Opens,want-Flow));if(Stopped)Flow=0;
            if(Flow<=0||Nozzle!=Place.Car)return;
            double give=Flow*dt;if(Amounts[Choice]>0)give=Math.Min(give,Amounts[Choice]/(double)Price-Litres);
            double went=tank.Fill(give);Litres+=went;
            if(went<Flow*dt-1e-9){Stopped=Clicked=true;Flow=0;}
        }
        public void Reset(){Choosing=Paid=Flap=Stopped=false;Nozzle=Place.Holder;Litres=Flow=0;Pump=-1;}
    }
}

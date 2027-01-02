using System;
using System.Globalization;
using System.Text;

namespace VectorLab.Research
{
    public enum DrivingJobKind { None, Delivery, Taxi, Express }

    public readonly struct DrivingJobPayout
    {
        public readonly int BasePay,SafeBonus,FastBonus,StreakBonus,RankBonus,Total;
        public DrivingJobPayout(int basePay,int safeBonus,int fastBonus,int streakBonus,int rankBonus)
        {
            BasePay=basePay;SafeBonus=safeBonus;FastBonus=fastBonus;StreakBonus=streakBonus;RankBonus=rankBonus;
            Total=basePay+safeBonus+fastBonus+streakBonus+rankBonus;
        }
    }

    // Persistent driving career state: driver rank, completed jobs, streaks, clean distance,
    // and wallet snapshot. Pure C# so ResearchHarness can test serialization and payout math.
    public sealed class DrivingCareer
    {
        public const int Version=1;
        public int JobsDone{get;private set;}
        public int DeliveryDone{get;private set;}
        public int TaxiDone{get;private set;}
        public int ExpressDone{get;private set;}
        public int Streak{get;private set;}
        public int BestStreak{get;private set;}
        public int TotalEarned{get;private set;}
        public int CleanKm{get;private set;}

        public int RankIndex
        {
            get
            {
                int score=JobsDone+CleanKm/5;
                if(score>=50)return 4;
                if(score>=25)return 3;
                if(score>=10)return 2;
                if(score>=3)return 1;
                return 0;
            }
        }

        public double RankBonusRate=>RankIndex*0.05;

        public string RankTitle(bool korean)
        {
            switch(RankIndex)
            {
                case 4:return korean?"마스터 드라이버":"Master Driver";
                case 3:return korean?"서율 에이스":"Seoyul Ace";
                case 2:return korean?"베테랑 드라이버":"Veteran Driver";
                case 1:return korean?"시내 기사":"City Driver";
                default:return korean?"초보 드라이버":"Rookie Driver";
            }
        }

        public static int BasePayFor(DrivingJobKind kind,double legMetres)
        {
            double mult=kind==DrivingJobKind.Express?1.5:kind==DrivingJobKind.Taxi?1.15:1.0;
            double raw=(9000+Math.Max(0,legMetres)*34)*mult;
            return Math.Max(5000,(int)Math.Round(raw/500.0)*500);
        }

        public static double TimeBudgetFor(DrivingJobKind kind,double distToPickup,double distLeg)
        {
            if(kind==DrivingJobKind.Express)return Math.Max(42,distToPickup/11.5+distLeg/13.5+28);
            if(kind==DrivingJobKind.Taxi)return Math.Max(60,distToPickup/9.5+distLeg/10.0+46);
            return Math.Max(55,distToPickup/9.5+distLeg/10.5+42);
        }

        public DrivingJobPayout CompleteJob(DrivingJobKind kind,int basePay,bool clean,bool fast)
        {
            JobsDone++;
            if(kind==DrivingJobKind.Delivery)DeliveryDone++;
            else if(kind==DrivingJobKind.Taxi)TaxiDone++;
            else if(kind==DrivingJobKind.Express)ExpressDone++;

            Streak++;
            if(Streak>BestStreak)BestStreak=Streak;

            double safeRate=kind==DrivingJobKind.Taxi?0.35:0.30;
            double fastRate=kind==DrivingJobKind.Express?0.30:0.20;
            int safeBonus=clean?Round500(basePay*safeRate):0;
            int fastBonus=fast?Round500(basePay*fastRate):0;
            int streakBonus=Streak>=2?Streak*1000:0;
            int rankBonus=RankBonusRate>0?Round500(basePay*RankBonusRate):0;

            var payout=new DrivingJobPayout(basePay,safeBonus,fastBonus,streakBonus,rankBonus);
            TotalEarned+=payout.Total;
            return payout;
        }

        public void FailOrCancelJob(){Streak=0;}

        public int RecordCleanKm()
        {
            CleanKm++;
            const int reward=3000;
            TotalEarned+=reward;
            return reward;
        }

        private static int Round500(double v)=>(int)Math.Round(v/500.0)*500;

        public string Serialize(TownWallet wallet)
        {
            var sb=new StringBuilder(256);
            sb.Append("version=").Append(Version).Append('\n');
            sb.Append("jobs=").Append(JobsDone).Append('\n');
            sb.Append("delivery=").Append(DeliveryDone).Append('\n');
            sb.Append("taxi=").Append(TaxiDone).Append('\n');
            sb.Append("express=").Append(ExpressDone).Append('\n');
            sb.Append("streak=").Append(Streak).Append('\n');
            sb.Append("bestStreak=").Append(BestStreak).Append('\n');
            sb.Append("totalEarned=").Append(TotalEarned).Append('\n');
            sb.Append("cleanKm=").Append(CleanKm).Append('\n');
            if(wallet!=null)
            {
                sb.Append("account=").Append(wallet.Account).Append('\n');
                sb.Append("cash=").Append(wallet.Cash).Append('\n');
                sb.Append("loan=").Append(wallet.Loan).Append('\n');
            }
            return sb.ToString();
        }

        public bool LoadFrom(string text,TownWallet wallet)
        {
            if(string.IsNullOrWhiteSpace(text))return false;
            int jobs=0,del=0,taxi=0,exp=0,streak=0,best=0,earned=0,clean=0;
            int account=wallet?.Account??TownWallet.Start,cash=wallet?.Cash??60000,loan=wallet?.Loan??0;
            bool hasWallet=false,any=false;

            foreach(var raw in text.Split('\n'))
            {
                string line=raw.Trim();
                int eq=line.IndexOf('=');
                if(eq<=0)continue;
                string k=line.Substring(0,eq).Trim();
                string v=line.Substring(eq+1).Trim();
                if(!int.TryParse(v,NumberStyles.Integer,CultureInfo.InvariantCulture,out int n))continue;
                any=true;
                switch(k)
                {
                    case "jobs":jobs=Math.Max(0,n);break;
                    case "delivery":del=Math.Max(0,n);break;
                    case "taxi":taxi=Math.Max(0,n);break;
                    case "express":exp=Math.Max(0,n);break;
                    case "streak":streak=Math.Max(0,n);break;
                    case "bestStreak":best=Math.Max(0,n);break;
                    case "totalEarned":earned=Math.Max(0,n);break;
                    case "cleanKm":clean=Math.Max(0,n);break;
                    case "account":account=Math.Max(0,n);hasWallet=true;break;
                    case "cash":cash=Math.Max(0,n);hasWallet=true;break;
                    case "loan":loan=Math.Max(0,Math.Min(TownWallet.MostLoan,n));hasWallet=true;break;
                }
            }
            if(!any)return false;
            JobsDone=jobs;DeliveryDone=del;TaxiDone=taxi;ExpressDone=exp;
            Streak=streak;BestStreak=Math.Max(best,streak);TotalEarned=earned;CleanKm=clean;
            if(hasWallet&&wallet!=null)wallet.Restore(account,cash,loan);
            return true;
        }
    }
}

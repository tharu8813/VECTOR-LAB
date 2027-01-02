using System;
using System.Collections.Generic;
using System.IO;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    public enum DrivingJobStage { Pickup, Dropoff }

    public sealed class DrivingJobOffer
    {
        public DrivingJobKind Kind;
        public SpatialCityVenues.Site Pickup,Dropoff;
        public TrafficVector PickupAt,DropoffAt;
        public double LegMetres;
        public int BasePay;
        public float TimeBudget;
    }

    public struct DrivingJobStepResult
    {
        public int CleanKmReward;
        public bool HardHitLostBonus;
        public bool TimedOut;
        public bool PickedUp;
        public bool Completed;
        public bool RankedUp;
        public DrivingJobKind CompletedKind;
        public DrivingJobPayout Payout;
    }

    // Standalone driving job & career controller extracted from RefinedSkinPreview.
    // Owns the 3-offer job board, active job state machine, timer, clean-km tracker,
    // and career/wallet persistence without any UnityEngine dependency.
    public sealed class DrivingJobController
    {
        public readonly DrivingCareer Career=new DrivingCareer();
        private readonly List<DrivingJobOffer> offers=new List<DrivingJobOffer>();
        private readonly Random rng;
        private TrafficVector offersOrigin;
        private bool loaded;

        public IReadOnlyList<DrivingJobOffer> Offers=>offers;
        public DrivingJobKind Kind{get;private set;}
        public DrivingJobStage Stage{get;private set;}
        public SpatialCityVenues.Site Pickup{get;private set;}
        public SpatialCityVenues.Site Dropoff{get;private set;}
        public TrafficVector PickupAt{get;private set;}
        public TrafficVector DropoffAt{get;private set;}
        public float TimeLeft{get;private set;}
        public float TimeTotal{get;private set;}
        public int BasePay{get;private set;}
        public bool Clean{get;private set;}
        public bool Active=>Kind!=DrivingJobKind.None;

        private float lastSpeed;
        private float cleanMetres;

        public DrivingJobController(int? seed=null){rng=seed.HasValue?new Random(seed.Value):new Random();}

        public static TrafficVector VenueRoadPoint(SpatialCityVenues.Site s)
        {
            if(s.Lot)return new TrafficVector(s.Kerb+3,s.OnLot(0,SpatialCityVenues.LaneSide).z);
            var p=s.At(s.HallWide*.5f,-s.Design.Setback-2.5f);
            return new TrafficVector(p.x,p.z);
        }

        public void EnsureLoaded(string path,TownWallet wallet)
        {
            if(loaded||string.IsNullOrEmpty(path))return;
            loaded=true;
            try
            {
                if(File.Exists(path))Career.LoadFrom(File.ReadAllText(path),wallet);
            }
            catch(Exception){}
        }

        public void Save(string path,TownWallet wallet)
        {
            if(string.IsNullOrEmpty(path))return;
            try
            {
                string dir=Path.GetDirectoryName(path);
                if(!string.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
                File.WriteAllText(path,Career.Serialize(wallet));
            }
            catch(Exception){}
        }

        private DrivingJobOffer BuildOffer(DrivingJobKind kind,TrafficVector me)
        {
            var all=SpatialCityVenues.All;
            if(all==null||all.Length<2)return null;
            var picks=new List<SpatialCityVenues.Site>();
            var drops=new List<SpatialCityVenues.Site>();

            double maxPick=kind==DrivingJobKind.Express?600:450;
            foreach(var s in all)
            {
                var pt=VenueRoadPoint(s);
                double d=(pt-me).Length;
                if(d<35||d>maxPick)continue;
                bool isFoodOrShop=s.Sort==SpatialCityVenues.Sort.Burger||s.Sort==SpatialCityVenues.Sort.Cafe||s.Sort==SpatialCityVenues.Sort.Market||s.Sort==SpatialCityVenues.Sort.Hyper||s.Sort==SpatialCityVenues.Sort.Terrace||s.Sort==SpatialCityVenues.Sort.Korean||s.Sort==SpatialCityVenues.Sort.Hospital;
                if(kind!=DrivingJobKind.Delivery||isFoodOrShop)picks.Add(s);
            }
            if(picks.Count==0)picks.AddRange(Array.FindAll(all,s=>!s.Far));
            if(picks.Count==0)return null;
            var pickup=picks[rng.Next(picks.Count)];
            var pickAt=VenueRoadPoint(pickup);

            double minLeg=kind==DrivingJobKind.Express?420:kind==DrivingJobKind.Taxi?220:140;
            double maxLeg=kind==DrivingJobKind.Express?1200:kind==DrivingJobKind.Taxi?750:550;
            foreach(var s in all)
            {
                if(s==pickup)continue;
                double d=(VenueRoadPoint(s)-pickAt).Length;
                if(d>=minLeg&&d<=maxLeg)drops.Add(s);
            }
            if(drops.Count==0)foreach(var s in all)if(s!=pickup&&!s.Far)drops.Add(s);
            if(drops.Count==0)return null;
            var drop=drops[rng.Next(drops.Count)];
            var dropAt=VenueRoadPoint(drop);

            double distToPick=(pickAt-me).Length;
            double distLeg=(dropAt-pickAt).Length;
            return new DrivingJobOffer
            {
                Kind=kind,
                Pickup=pickup,
                Dropoff=drop,
                PickupAt=pickAt,
                DropoffAt=dropAt,
                LegMetres=distLeg,
                BasePay=DrivingCareer.BasePayFor(kind,distLeg),
                TimeBudget=(float)DrivingCareer.TimeBudgetFor(kind,distToPick,distLeg)
            };
        }

        public void RefreshOffers(TrafficVector me,bool force=false)
        {
            if(!force&&offers.Count==3&&(me-offersOrigin).Length<220)return;
            offers.Clear();
            offersOrigin=me;
            foreach(var kind in new[]{DrivingJobKind.Delivery,DrivingJobKind.Taxi,DrivingJobKind.Express})
            {
                var offer=BuildOffer(kind,me);
                if(offer!=null)offers.Add(offer);
            }
        }

        public DrivingJobOffer NextQuickOffer(TrafficVector me)
        {
            RefreshOffers(me);
            return offers.Count==0?null:offers[Career.JobsDone%offers.Count];
        }

        public bool StartOffer(DrivingJobOffer offer,TrafficVector me,float currentSpeed)
        {
            if(offer==null)return false;
            Kind=offer.Kind;
            Stage=DrivingJobStage.Pickup;
            Pickup=offer.Pickup;Dropoff=offer.Dropoff;
            PickupAt=offer.PickupAt;DropoffAt=offer.DropoffAt;
            TimeTotal=(float)DrivingCareer.TimeBudgetFor(offer.Kind,(offer.PickupAt-me).Length,offer.LegMetres);
            TimeLeft=TimeTotal;
            BasePay=offer.BasePay;
            Clean=true;
            lastSpeed=Math.Abs(currentSpeed);
            offers.Remove(offer);
            return true;
        }

        public void Cancel()
        {
            if(!Active)return;
            Kind=DrivingJobKind.None;
            Career.FailOrCancelJob();
        }

        public void ClearWithoutPenalty(){Kind=DrivingJobKind.None;}

        public TrafficVector CurrentTargetAt=>Stage==DrivingJobStage.Pickup?PickupAt:DropoffAt;
        public SpatialCityVenues.Site CurrentTargetSite=>Stage==DrivingJobStage.Pickup?Pickup:Dropoff;

        public DrivingJobStepResult Step(float dt,TrafficVector me,float forwardSpeed,bool onFoot,TownWallet wallet)
        {
            var res=default(DrivingJobStepResult);
            float speed=onFoot?0:Math.Abs(forwardSpeed);
            float decel=dt>1e-4f?(lastSpeed-speed)/dt:0;
            bool hardHit=!onFoot&&decel>22f&&lastSpeed>8f;
            lastSpeed=speed;

            if(hardHit)cleanMetres=0;
            if(!onFoot&&speed>3f&&!hardHit)
            {
                cleanMetres+=speed*dt;
                if(cleanMetres>=1000f)
                {
                    cleanMetres-=1000f;
                    int reward=Career.RecordCleanKm();
                    wallet?.Earn(reward);
                    res.CleanKmReward=reward;
                }
            }

            if(!Active)return res;
            if(hardHit&&Clean)
            {
                Clean=false;
                res.HardHitLostBonus=true;
            }

            TimeLeft-=dt;
            if(TimeLeft<=0)
            {
                Kind=DrivingJobKind.None;
                Career.FailOrCancelJob();
                res.TimedOut=true;
                return res;
            }

            double away=(CurrentTargetAt-me).Length;
            if(away<17&&speed<4.0f)
            {
                if(Stage==DrivingJobStage.Pickup)
                {
                    Stage=DrivingJobStage.Dropoff;
                    res.PickedUp=true;
                }
                else
                {
                    int rankBefore=Career.RankIndex;
                    bool fast=TimeLeft>TimeTotal*.30f;
                    var completedKind=Kind;
                    var payout=Career.CompleteJob(completedKind,BasePay,Clean,fast);
                    wallet?.Earn(payout.Total);
                    Kind=DrivingJobKind.None;
                    RefreshOffers(me,true);
                    res.Completed=true;
                    res.CompletedKind=completedKind;
                    res.Payout=payout;
                    res.RankedUp=Career.RankIndex>rankBefore;
                }
            }
            return res;
        }
    }
}

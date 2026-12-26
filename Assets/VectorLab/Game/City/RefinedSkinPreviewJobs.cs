#if UNITY_5_3_OR_NEWER
using System;
using System.Collections.Generic;
using UnityEngine;
using VectorLab.Game.Menu;
using VectorLab.Game.Traffic;

namespace VectorLab.Research
{
    // Open-world gameplay loop in Town and Seoul:
    // - Express Delivery & City Taxi jobs connecting real city venues with automatic GPS guidance,
    //   time limits, safe-driving (+30%) and speedy (+20%) bonuses, streak multipliers, and wallet payouts.
    // - Free-roam clean driving distance bonus (every 1 km without hard impacts).
    public sealed partial class RefinedSkinPreview
    {
        private enum JobKind { None, Delivery, Taxi }
        private enum JobStage { Pickup, Dropoff }

        private JobKind jobKind;
        private JobStage jobStage;
        private SpatialCityVenues.Site jobPickup,jobDropoff;
        private TrafficVector jobPickupAt,jobDropoffAt;
        private float jobTimeLeft,jobTimeTotal;
        private int jobBasePay,jobStreak,jobsDone;
        private bool jobClean;
        private float jobLastSpeed;
        private float cleanMetres;
        private readonly System.Random jobRng=new System.Random();

        private bool JobActive=>jobKind!=JobKind.None;

        private static TrafficVector VenueRoadPoint(SpatialCityVenues.Site s)
        {
            if(s.Lot)return new TrafficVector(s.Kerb+3,s.OnLot(0,SpatialCityVenues.LaneSide).z);
            var p=s.At(s.HallWide*.5f,-s.Design.Setback-2.5f);
            return new TrafficVector(p.x,p.z);
        }

        private string VenueLabel(SpatialCityVenues.Site s)
        {
            string key="Town."+s.Sort;
            if(MenuText.Has(key))return PlayerText(key);
            return s.Sort.ToString();
        }

        private void ToggleCityJob()
        {
            if(!CityMap||spatialSession==null){Toast(UiIcon.Mark,PlayerKorean?"도시 또는 서울 맵에서 의뢰를 받을 수 있습니다":"Jobs are available in Town or Seoul");return;}
            if(JobActive)
            {
                jobKind=JobKind.None;jobStreak=0;
                guide?.Stop();
                Toast(UiIcon.Warning,PlayerKorean?"진행 중인 의뢰를 취소했습니다":"Job cancelled");
                return;
            }
            StartNewCityJob();
        }

        private void StartNewCityJob()
        {
            var all=SpatialCityVenues.All;
            if(all==null||all.Length<2)return;
            var me=MapPlace;
            var picks=new List<SpatialCityVenues.Site>();
            var drops=new List<SpatialCityVenues.Site>();
            bool delivery=(jobsDone+jobRng.Next(2))%2==0;

            foreach(var s in all)
            {
                var pt=VenueRoadPoint(s);
                double d=(pt-me).Length;
                if(d<35||d>450)continue;
                bool isFoodOrShop=s.Sort==SpatialCityVenues.Sort.Burger||s.Sort==SpatialCityVenues.Sort.Cafe||s.Sort==SpatialCityVenues.Sort.Market||s.Sort==SpatialCityVenues.Sort.Hyper||s.Sort==SpatialCityVenues.Sort.Terrace||s.Sort==SpatialCityVenues.Sort.Korean||s.Sort==SpatialCityVenues.Sort.Hospital;
                if(delivery?isFoodOrShop:true)picks.Add(s);
            }
            if(picks.Count==0)picks.AddRange(all);
            var pickup=picks[jobRng.Next(picks.Count)];
            var pickAt=VenueRoadPoint(pickup);

            foreach(var s in all)
            {
                if(s==pickup)continue;
                double d=(VenueRoadPoint(s)-pickAt).Length;
                if(d>=140&&d<=620)drops.Add(s);
            }
            if(drops.Count==0)foreach(var s in all)if(s!=pickup)drops.Add(s);
            if(drops.Count==0)return;
            var drop=drops[jobRng.Next(drops.Count)];
            var dropAt=VenueRoadPoint(drop);

            double distToPick=(pickAt-me).Length;
            double distLeg=(dropAt-pickAt).Length;
            jobKind=delivery?JobKind.Delivery:JobKind.Taxi;
            jobStage=JobStage.Pickup;
            jobPickup=pickup;jobDropoff=drop;
            jobPickupAt=pickAt;jobDropoffAt=dropAt;
            jobTimeTotal=(float)Math.Max(55,distToPick/9.5+distLeg/10.5+42);
            jobTimeLeft=jobTimeTotal;
            jobBasePay=(int)Math.Round((9000+distLeg*34)/500.0)*500;
            jobClean=true;
            jobLastSpeed=Mathf.Abs(DrivingForwardSpeed);

            if(guide!=null)guide.Start(pickAt,me,MapHeading,OnFoot);
            FootNoise(FootSound.Kind.Bell,.35f);
            string kindName=delivery?(PlayerKorean?"배달 의뢰":"Delivery"):(PlayerKorean?"택시 운행":"Taxi fare");
            Toast(UiIcon.Mark,kindName+": "+VenueLabel(pickup)+" → "+VenueLabel(drop)+" ("+Won(jobBasePay)+")");
        }

        private void UpdateJobs()
        {
            if(menuCheck||!running||menu==null||menu.Open||InShop)return;
            if(CityMap&&!DevelopmentKeys&&Input.GetKeyDown(KeyCode.V))ToggleCityJob();
            if(!CityMap||spatialSession==null){if(JobActive)jobKind=JobKind.None;return;}

            float dt=Mathf.Min(Time.deltaTime,.1f);
            float speed=OnFoot?0:Mathf.Abs(DrivingForwardSpeed);
            float decel=dt>1e-4f?(jobLastSpeed-speed)/dt:0;
            bool hardHit=!OnFoot&&decel>22f&&jobLastSpeed>8f;
            jobLastSpeed=speed;

            // Free-roam clean driving bonus (every 1 km without hard crash).
            if(!OnFoot&&speed>3f)
            {
                if(hardHit)cleanMetres=0;
                else
                {
                    cleanMetres+=speed*dt;
                    if(cleanMetres>=1000f)
                    {
                        cleanMetres-=1000f;
                        wallet.Earn(3000);
                        Toast(UiIcon.Mark,PlayerKorean?"무사고 1km 안전 주행 보너스  +3,000 원":"Clean 1 km driving bonus  +3,000 KRW");
                    }
                }
            }

            if(!JobActive)return;
            if(hardHit&&jobClean)
            {
                jobClean=false;
                Toast(UiIcon.Warning,PlayerKorean?"강한 충격! 무사고 보너스가 사라졌습니다":"Hard impact! Safe-driving bonus lost");
            }

            jobTimeLeft-=dt;
            if(jobTimeLeft<=0)
            {
                jobKind=JobKind.None;jobStreak=0;guide?.Stop();
                Toast(UiIcon.Warning,PlayerKorean?"시간 초과로 의뢰가 실패했습니다":"Job failed: out of time");
                return;
            }

            var target=jobStage==JobStage.Pickup?jobPickupAt:jobDropoffAt;
            double away=(target-MapPlace).Length;
            if(away<17&&speed<4.0f)
            {
                if(jobStage==JobStage.Pickup)
                {
                    jobStage=JobStage.Dropoff;
                    if(guide!=null)guide.Start(jobDropoffAt,MapPlace,MapHeading,OnFoot);
                    FootNoise(FootSound.Kind.Bell,.45f);
                    string msg=jobKind==JobKind.Delivery
                        ?(PlayerKorean?"픽업 완료! 목적지: ":"Picked up! Deliver to: ")+VenueLabel(jobDropoff)
                        :(PlayerKorean?"승객 탑승! 목적지: ":"Passenger aboard! Drop off: ")+VenueLabel(jobDropoff);
                    Toast(UiIcon.Mark,msg);
                }
                else
                {
                    jobsDone++;jobStreak++;
                    int total=jobBasePay;
                    string bonuses="";
                    if(jobClean){int b=(int)Math.Round(jobBasePay*.3/500.0)*500;total+=b;bonuses+=PlayerKorean?" · 무사고+30%":" · Safe+30%";}
                    if(jobTimeLeft>jobTimeTotal*.30f){int b=(int)Math.Round(jobBasePay*.2/500.0)*500;total+=b;bonuses+=PlayerKorean?" · 신속+20%":" · Fast+20%";}
                    if(jobStreak>=2){int b=jobStreak*1000;total+=b;bonuses+=PlayerKorean?$" · {jobStreak}연속":$" · x{jobStreak}";}
                    wallet.Earn(total);
                    jobKind=JobKind.None;guide?.Stop();
                    FootNoise(FootSound.Kind.Bell,.55f);
                    Toast(UiIcon.Mark,(PlayerKorean?"의뢰 완료! +":"Job complete! +")+Won(total)+bonuses);
                }
            }
        }

        private void DrawJobHud(float w,float h)
        {
            if(!JobActive||!showDrivingHud||menuCheck||InShop||radialOpen)return;
            bool kr=PlayerKorean;
            var targetSite=jobStage==JobStage.Pickup?jobPickup:jobDropoff;
            var targetAt=jobStage==JobStage.Pickup?jobPickupAt:jobDropoffAt;
            double away=(targetAt-MapPlace).Length;

            string badge=jobKind==JobKind.Delivery
                ?(jobStage==JobStage.Pickup?(kr?"배달 · 픽업 이동":"Delivery · Pickup"):(kr?"배달 · 배송 중":"Delivery · Drop-off"))
                :(jobStage==JobStage.Pickup?(kr?"택시 · 승객 픽업":"Taxi · Pickup"):(kr?"택시 · 운행 중":"Taxi · Drop-off"));
            string dest=VenueLabel(targetSite)+"  ("+Far(away)+")";
            int secs=Mathf.CeilToInt(Mathf.Max(0,jobTimeLeft));
            string clock=(secs/60)+":"+(secs%60).ToString("00");
            string sub=(kr?"예상 보수 ":"Pay ")+Won(jobBasePay)+(jobClean?(kr?"  ·  무사고 +30%":"  ·  Safe +30%"):"");

            const float cw=292f,ch=84f;
            float x=24f,y=24f;
            UiBox(x,y,cw,ch,new Color(.045f,.055f,.072f,.82f),10);
            Color accent=jobTimeLeft<8f?UiSerious:jobTimeLeft<18f?UiCaution:UiMark;
            UiOutline(x,y,cw,ch,new Color(accent.r,accent.g,accent.b,.55f),10,1.2f);

            var alignState=stateStyle.alignment;var alignLabel=menuLabel.alignment;
            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+12,y+7,cw-82,20),badge,stateStyle,accent);
            stateStyle.alignment=TextAnchor.MiddleRight;
            UiLabel(Scaled(x+cw-74,y+7,62,20),clock,stateStyle,accent);
            menuLabel.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+12,y+29,cw-24,24),dest,menuLabel,UiText);
            stateStyle.alignment=TextAnchor.MiddleLeft;
            UiLabel(Scaled(x+12,y+56,cw-24,20),sub,stateStyle,jobClean?UiText:UiMuted);

            stateStyle.alignment=alignState;menuLabel.alignment=alignLabel;
        }
    }
}
#endif

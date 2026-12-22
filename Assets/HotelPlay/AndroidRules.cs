using System;
using System.Collections.Generic;
using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // Extracted from the bundled SayKit profile, first prestige. Keep the original
        // ScriptableObjects intact as a fallback for unknown ids.
        [Serializable] sealed class Quote {public string id,material; public int rank,cash,count;}
        [Serializable] sealed class Placement {public string place,type,status,group;}
        [Serializable] sealed class AdIntervals {
            public int skip_after_first_app_start, skip_after_start, skip_after_interstitial, skip_after_rewarded;
        }
        [Serializable] sealed class AndroidProfile {
            public Quote[] prices;
            public Stage[] steps;
            public Track[] pass,calendar;
            public Milestone[] offers;
            public int[] goals,money,tokens,gems,rent,tips,stars,wish;
            public int parking,bagDelay,bagStay,bagCooldown,vipDelay,idle;
            public AdIntervals smart;
            public Placement[] ads;
        }
        AndroidProfile apk;
        static readonly Dictionary<(string,int),Quote> quotes=new();
        readonly Dictionary<string,Placement> placements=new();
        void LoadAndroid() {
            apk=JsonUtility.FromJson<AndroidProfile>(Resources.Load<TextAsset>("AndroidHotel").text);
            quotes.Clear();
            foreach(var q in apk.prices) quotes.Add((q.id,q.rank),q);
            foreach(var a in apk.ads) placements.Add(a.place,a);
        }
        static Quote CostFor(string id,int rank) => quotes.GetValueOrDefault((id.ToLowerInvariant(),rank));
        static int Band(int tier,int style)=>tier>0 && style==2?tier+2:tier;

        // These are eligible requests only. The live mediation provider decides whether
        // an impression actually happened. A request never starts the next cooldown.
        public event Action<string> AdOpportunity;
        public string LastOpportunity {get;private set;}
        float interAt,idleFor,bagLeft;
        bool promptAfterStars;
        static long Now=>DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        void BeginAndroidSession() {
            interAt=Time.realtimeSinceStartup+(data.entered?apk.smart.skip_after_start:apk.smart.skip_after_first_app_start);
            bonusDelay=apk.bagDelay;
            rewards.stages=apk.steps;
            data.trackClaims??=new int[3];
            RefreshSale();
            if(!data.entered) ShowWelcome();
            else {
                UpdateIncome();
                if(offlineAmount>0) page=Page.Offline;
            }
        }
        bool InterstitialPoint(string name) {
            if(AdFree || Time.realtimeSinceStartup<interAt || page!=Page.Game) return false;
            string key="ad_interstitial_"+name;
            if(!placements.TryGetValue(key,out var entry) || entry.status=="off") return false;
            LastOpportunity=key;
            AdOpportunity?.Invoke(key);
            return true;
        }
        public void ConfirmInterstitial() {
            interAt=Time.realtimeSinceStartup+apk.smart.skip_after_interstitial;
        }
        void RecordReward(string name) {
            if(!placements.ContainsKey("ad_rewarded_"+name)) return;
            interAt=Mathf.Max(interAt,Time.realtimeSinceStartup+apk.smart.skip_after_rewarded);
        }
        void RefreshSale() {
            if(data.shopReset>Now && data.shopReset<=Now+10800)return;
            if(data.shopReset>0 && data.shopReset<=Now && ((Now-data.shopReset)/10800)%2==0)
                data.shopSale=!data.shopSale;
            data.shopReset=Now+10800;
        }
        void MobileTick(float dt) {
            if(Input.anyKey || dragging) idleFor=0;
            else if((idleFor+=dt)>=apk.idle) {idleFor=0; ObservedBreak("inactivity");}
            if(data.training==1 && zoneTour<=0 && !data.pendingLevel && page==Page.Game) {page=Page.LearnPlayer;return;}
            if(data.fundLesson==1 && zoneTour<=0 && !data.pendingLevel && page==Page.Game) {
                page=Page.LearnFund;return;
            }
            RefreshSale();
            if(!data.petGuide && data.stars>=236 && Level==7 && page==Page.Game && !data.pendingLevel && starTime<=0) {
                data.petGuide=true;page=Page.PetGuide;Save();return;
            }
            if(data.stars>=15 && (data.offerStart==0 || Now-data.offerStart>=432000) && opened<20 &&
                starTime<=0 && !promptAfterStars && !data.pendingLevel && page==Page.Game) {
                data.offerLesson=data.offerStart==0?1:0;
                data.offerAtStars=data.stars;
                page=Page.ElevatorOffer;
                data.offerStart=Now;data.extraMask=0;data.passMask&=3;Save();
            }
            if(promptAfterStars && starTime<=0 && !bonusOpen) {
                promptAfterStars=false;
                data.firstOfferSeen=true;
                if(!data.noAds && !data.premium) {page=Page.NoAds;backPage=Page.Game;}
                Save();
            }
            if(opened>=6 && data.guestWait>0) data.guestWait=Mathf.Max(0,data.guestWait-dt);
        }
        int Hourly {
            get {
                int units=data.parking?7:0;
                for(int i=1;i<Allowed;i++) if(IsBuilt(i))units+=data.rooms[i].tier switch {0=>2,1=>4,_=>7};
                foreach(var bath in data.baths) if(bath.open) units+=4;
                for(int i=0;i<data.campaign;i++) units+=20+i*5;
                return units*36;
            }
        }
        int offlineAmount,offlineElapsed;
        void UpdateIncome() {
            long now=Now;
            if(data.activeAt>0 && data.activeAt<now) {
                long elapsed=Math.Clamp(now-data.activeAt,0L,7200L);
                offlineElapsed=(int)elapsed;
                if(elapsed>=1800) offlineAmount=Mathf.FloorToInt(elapsed*.5f*Hourly/3600);
                data.passive=Math.Min(5000,data.passive+elapsed*Hourly/3600f);
            }
            data.activeAt=now;
        }
        void Accrue() {
            long now=Now;
            if(data.activeAt>0) data.passive=Math.Min(5000,data.passive+Math.Clamp(now-data.activeAt,0L,7200L)*Hourly/3600f);
            data.activeAt=now;
        }
        void Checkpoint() {
            if(loading || data==null || !data.entered || !player) return;
            Accrue();
            Save();Flush();
        }
        void ReceivePassive(bool gems) {
            Accrue();
            int amount=(int)data.passive;
            if(amount<5000 || (gems?data.gems<30:!Application.isEditor))return;
            if(gems)data.gems-=30;else RecordReward("map_income_collect");
            data.passive-=amount;
            Reward(amount,"Map",cast.coin);
        }
        void BuyCampaign() {
            Accrue();
            int price=9+3*data.campaign;
            if(data.campaign>=10 || data.tokens<price) return;
            data.tokens-=price;data.campaign++;Save();
        }
    }
}

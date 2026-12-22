using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // No ad provider is packaged with the local scene. Only simulate the reward in Editor.
        // Hotel 1 timings and per-note value from IngameOfferData.
        float VipDelay=>apk.vipDelay;
        const float VipStay=180, TipInterval=.2f;
        const int VipTip=10;
        static readonly Vector2 VipPoint=new(-13.2f,1.45f);
        CashPile vipTill;
        HotelActor vipGuest;
        GameObject vipRing;
        bool vipOffer,departing;
        float tipTimer;
        bool VipActive=>Application.isEditor && Level>=3;
        void TickVip(float dt)
        {
            if(!VipActive) return;
            if(departing) {
                // Local preview: the guest drops tips at the lobby pad while leaving.
                var p=vipGuest.Position;
                vipGuest.Move(Vector2.MoveTowards(p,Entrance,dt*4f),Entrance-p);
                tipTimer+=dt;
                while(tipTimer>=TipInterval) {
                    tipTimer-=TipInterval;
                    vipTill.Set(vipTill.value+VipTip);
                    Save();
                }
                if(Near(vipGuest.Position,Entrance,.08f)) {
                    Destroy(vipGuest.gameObject);
                    vipGuest=null;departing=false;
                }
                return;
            }
            data.vipClock+=dt;
            if(data.vipClock>=VipDelay+VipStay) {
                Destroy(vipRing);
                if(vipGuest) Destroy(vipGuest.gameObject);
                vipGuest=null;data.vipClock=0;Save();
            } else if(data.vipClock>=VipDelay && !vipGuest) {
                vipGuest=Spawn(cast.vip,VipPoint);
                vipGuest.Move(VipPoint,Vector2.up);
                vipRing=Mark(null,VipPoint,1.6f,Color.white);
            }
        }
        void DrawVip()
        {
            if(!VipActive || departing) return;
            int seconds=Mathf.CeilToInt(data.vipClock<VipDelay?VipDelay-data.vipClock:VipDelay+VipStay-data.vipClock);
            var center=new Vector2(32,H*.56f);
            GUI.DrawTextureWithTexCoords(Center(center,42),cast.hudAtlas,new Rect(782/1024f,494/1024f,78/1024f,78/1024f));
            var countdown=new Rect(10,center.y+20,44,14);
            Box(countdown,Color.white,7);
            Label(countdown,$"{seconds/60:00}:{seconds%60:00}",Ink,11);
        }
        bool bonusOpen,bonusNearby,transportOffer;
        float bonusHold,bonusDelay,rideTime;
        int offerSpot;
        GameObject ride;
        Vector2 SuitcasePoint=>offerSpot switch {
            1=>new Vector2(-1.9f,-3.3f),2=>new Vector2(Axis,-18.1f),_=>new Vector2(Axis,-5.7f)
        };
        Vector2 TransportPoint=>data.zones>=2?new Vector2(Axis+1.3f,-30.6f):new Vector2(-4.7f,-5.65f);
        bool Stash=>!vipOffer && !transportOffer && opened>=15;
        Rect StashGems=>new(W/2-126,H/2+129,118,44);
        Rect BonusButton=>Stash?new Rect(W/2+4,H/2+129,120,44):!vipOffer && !transportOffer && !HasBag ? new Rect(W/2-53,H/2+136,106,42):new(W/2-47,H/2+71,94,33);
        Rect BonusClose=>Stash?Center(new Vector2(W/2+109,H/2-224),40):!vipOffer && !transportOffer && !HasBag ? Center(new Vector2(W/2+108,H/2-224),38):new(W/2+60,H/2-205,37,37);
        bool HasBag=>opened>=6;
        int BonusAmount=>opened>=19?Mathf.CeilToInt(CashAmount(1)*.0006f)*100:opened>=15?2100:opened>=8?850:Level>=3?750:HasBag?500:!baths[0].info.open?100:opened>=4?400:Level>=2?350:rooms[0].data.tier>=2?300:rooms[1].data.tier>=1?250:150;
        bool BonusAvailable=>Application.isEditor && opened>=3 && bonusDelay<=0 && bagLeft>0;
        bool RideAvailable=>Application.isEditor && rooms[1].data.tier>=1 && rideTime<=0;
        void TickOffers(float dt)
        {
            TickVip(dt);
            if(bonusDelay>0) bonusDelay-=dt;
            if(opened>=3 && bonusDelay<=0 && bagLeft<=0) {bagLeft=apk.bagStay;RefreshProgress();}
            if(bagLeft>0 && (bagLeft-=dt)<=0) {bonusDelay=apk.bagCooldown;RefreshProgress();}
            if(rideTime>0 && (rideTime-=dt)<=0) {
                Destroy(ride);
                RefreshProgress();
            }
        }
        void CheckBonus(Vector2 p,bool stopped)
        {
            bool vehicle=RideAvailable && Near(p,TransportPoint,.85f);
            bool vip=vipGuest && !departing && Near(p,VipPoint,.94f);
            if(!vip && !vehicle && (!BonusAvailable || !Near(p,SuitcasePoint,.88f))) {bonusHold=0;bonusNearby=false;return;}
            bonusHold=stopped?bonusHold+Time.deltaTime:0;
            if(bonusHold>.32f && !bonusNearby && investing==Project.None) {
                vipOffer=vip;
                transportOffer=vehicle;
                bonusNearby=bonusOpen=true;
            }
        }
        GameObject Transport(Vector2 at)
        {
            var go=new GameObject("Transport");
            var mesh=Level>=4?cast.luggage:Level==3?cast.carpet:cast.transports[Level>=2?1:0];
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=Level==3?cast.carpetMaterial:cast.transportMaterial;
            float scale=(Level>=2?2.05f:1.52f)/Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
            go.transform.localScale=Vector3.one*scale;
            go.transform.position=World(at)+Vector3.up*(.15f+scale*mesh.bounds.extents.y)-scale*mesh.bounds.center;
            go.transform.RotateAround(World(at),Vector3.up,135);
            return go;
        }
        void ClaimBonus(bool gems=false)
        {
            if(!bonusOpen) return;
            bonusOpen=false;
            if(vipOffer) {
                if(!VipActive || !vipGuest || departing) return;
                RecordReward("vip_customer");
                departing=true;tipTimer=data.vipClock=0;
                Destroy(vipRing);
                Save();
            } else if(transportOffer && RideAvailable) {
                RecordReward("transport_offer");
                rideTime=180;Book.rides++;
                ride=Transport(Vector2.zero);
                ride.transform.RotateAround(Vector3.zero,Vector3.up,-135);
                ride.transform.SetParent(player.transform,false);
                ride.transform.localPosition+=new Vector3(0,-.08f,.35f);
            } else if(!transportOffer && BonusAvailable) {
                if(!gems)RecordReward("instant_reward");
                data.bonusTaken=true;
                offerSpot=(offerSpot+1)%3;
                bonusDelay=apk.bagCooldown;bagLeft=0;
                Reward(BonusAmount,"Bonus",cast.coin);
            }
            RefreshProgress();
        }
        void Suitcase(Vector2 center,float size) {
            if(HasBag) {
                GUI.DrawTextureWithTexCoords(Center(center+Vector2.up*size*.1f,size*.78f),cast.moneyBag,new Rect(0,0,.61f,.62f));
                for(int i=-1;i<=1;i++) for(int j=0;j<2;j++)
                    GUI.DrawTexture(Center(center+new Vector2(i*.18f+j*.04f,-.15f-j*.12f+.055f*i*i)*size,size*.39f),cast.bank);
                return;
            }
            var box=Center(center,size);
            GUI.DrawTextureWithTexCoords(box,cast.suitcase,new Rect(.001f,0,.49f,.81f));
            for(int j=0;j<3;j++) for(int i=0;i<3;i++) {
                var pt=center+new Vector2((i-1)*.19f+j*.087f-.077f,.12f+j*.072f-(i-1)*.047f)*size;
                GUI.DrawTexture(Center(pt,size*.28f),cast.bank);
            }
        }
        void DrawBonus()
        {
            if(rideTime>0) {
                int t=Mathf.CeilToInt(rideTime);
                Box(new Rect(6,56,88,23),Ink);
                Label(new Rect(6,56,88,23),$"+50%  {t/60}:{t%60:00}",Gold,13);
            }
            DrawVip();
            if(!BonusAvailable) return;
            var pt=ProjectPoint(SuitcasePoint,1.1f);
            if(Visible(pt)) Suitcase(pt,44);
        }
        void VipPortrait(Vector2 p)
        {
            // Hotel 1's popup texture is a packed set of separate head, suit and banknote sprites.
            void Piece(float x,float y,float width,float height,float u,float v,float w,float h) =>
                GUI.DrawTextureWithTexCoords(new Rect(p.x+x,p.y+y,width,height),cast.vipPopup,
                    new Rect(u/320,(320-v-h)/320,w/320,h/320));
            Piece(-8,22,12,9,154,16,40,22);
            Piece(8,22,12,9,154,16,40,22);
            Piece(-10,-4,30,38,154,238,68,81);
            Piece(-15,-29,41,53,154,153,61,82);
            Piece(-36,-29,34,36,1,51,76,81);
            Piece(13,-25,38,22,1,0,77,50);
            Piece(-51,-91,80,99,1,133,150,186);
            for(int i=0;i<6;i++) {
                float t=i*Mathf.PI/3+Time.time*.4f;
                Piece(63*Mathf.Cos(t)-11,55*Mathf.Sin(t)-35,23,18,154,105,63,47);
            }
        }
        void BonusPanel()
        {
            if(Stash) {
                TopBar();Backdrop("MoneyBag6",54,152,252,397);
                Button(BonusButton,"VIDEO · TEST",Gold,13);
                CloseAt(BonusClose.center);return;
            }
            if(!vipOffer && !transportOffer && !HasBag) {
                if(!caseArt) caseArt=Resources.Load<Texture2D>("Suitcase");
                TopBar();
                Art(new Rect(W/2-125,H/2-208,250,401),caseArt,55,152,250,401);
                Box(new Rect(W/2-87,H/2+67,174,43),Purple,9);
                Label(new Rect(W/2-73,H/2+67,112,42),"+"+ShortMoney(BonusAmount),Color.white,23);
                GUI.DrawTexture(new Rect(W/2+31,H/2+70,34,34),cast.bank);
                Button(BonusButton,"VIDEO · TEST",Gold,12);
                CloseAt(BonusClose.center);
                return;
            }
            var p=new Vector2(W/2,H/2-15);
            Box(new Rect(p.x-95,p.y-145,190,290),Gold,18);
            Box(new Rect(p.x-90,p.y-140,180,280),new Color(.52f,.18f,.92f),15);
            Dot(BonusClose.center,32,new Color(.97f,.32f,.19f));
            Stroke(BonusClose.center,45,19,6,Color.white); Stroke(BonusClose.center,-45,19,6,Color.white);
            Label(new Rect(p.x-88,p.y-131,176,28),vipOffer?"VIP":transportOffer?"SPEED UP":HasBag?"MONEY BAG":"SUITCASE OF MONEY",Color.white,16);
            if(vipOffer) {
                VipPortrait(p);
                Label(new Rect(p.x-86,p.y+39,172,26),"HUGE TIPS",Color.white,16);
            } else if(transportOffer) {
                GUI.DrawTexture(Center(p+Vector2.down*29,114),Level>=4?cast.luggagePopup:Level==3?cast.carpetPopup:Level>=2?cast.pony:cast.bike,ScaleMode.ScaleToFit);
                var duration=new Rect(p.x+30,p.y-90,70,25);
                Box(duration,new Color(.94f,.13f,.29f),6);
                Label(duration,"3 MIN",Color.white,14);
                Label(new Rect(p.x-86,p.y+36,172,24),"MOVEMENT SPEED",Color.white,15);
                Label(new Rect(p.x-80,p.y+56,160,25),"+50%",Gold,20);
            } else {
                Suitcase(p+Vector2.down*25,118);
                Label(new Rect(p.x-48,p.y+38,68,30),"+"+BonusAmount,Color.white,21);
                GUI.DrawTexture(new Rect(p.x+15,p.y+37,31,31),cast.bank);
            }
            Box(BonusButton,Gold);
            Label(BonusButton,"VIDEO · TEST",Ink,12);
            Label(new Rect(p.x-90,p.y+119,180,18),"EDITOR PREVIEW",Color.white,9);
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        [System.Serializable] sealed class Season {
            public long petUntil, end, spawn, recharge, cloudEnd;
            public bool trial, petSeen;
            public int energy=10,caught,loot,tickets,spins,purchases,cloudClaims;
        }
        Season Winter=>data.season;
        GameObject pet, snow;
        HotelActor trader;
        static readonly Vector2 Merchant=new(-4.05f,-4.74f);
        readonly System.Collections.Generic.List<Vector2> petSteps=new();
        CashPile petTarget;
        int petStep;
        float petAction,capture,trade,spinTimer;
        bool atMerchant;
        string lastPrize="";
        bool BigSnow=>Winter.caught%5==0;
        bool WinterOpen=>Winter.end>Now;
        Vector2 SnowPoint=>Winter.caught==0?new Vector2(Axis,1.25f):new Vector2(Axis,-9-5*(Winter.caught%6));
        bool ActivityPage=>page is Page.PetTrial or Page.Cloud or Page.WinterIntro or Page.WinterShop or Page.Lottery;
        void Companion(float dt,Vector2 pos) {
            if(Winter.petUntil<=Now){if(pet)Destroy(pet);return;}
            if(!pet)pet=Prop(cast.cat,null,World(pos));
            var at=Flat(pet.transform.position);
            if((petAction-=dt)<=0) {
                petAction=.4f;
                petTarget=null;
                float range=7;
                void Search(CashPile cash) {
                    if(cash==null || cash.value==0)return;
                    float d=Vector2.Distance(pos,cash.point);
                    if(d>=range)return;
                    petTarget=cash;range=d;
                }
                Search(till);Search(carTill);Search(vipTill);
                foreach(var bath in baths) if(bath.info.open) Search(bath.till);
                foreach(var room in rooms) if(room.state!=Status.Locked)Search(room.tips);
                var goal=petTarget!=null?petTarget.point:pos;
                petStep=0;
                if(!FindPath(at,goal,petSteps))petSteps.Clear();
            }
            if(petTarget!=null && Near(at,petTarget.point,2.5f)) {
                petTarget.Take(at,2.5f);petTarget=null;petAction=0;
            }
            if(petStep>=petSteps.Count || petTarget==null && Near(at,pos,2.7f))return;
            var target=petSteps[petStep];
            var next=Vector2.MoveTowards(at,target,dt*(Near(pos,at,3.7f)?2.5f:8));
            if(!Near(at,next,.001f))pet.transform.rotation=Quaternion.LookRotation(World(next-at));
            pet.transform.position=World(next);
            if(Near(next,target,.035f))petStep++;
        }
        void SeasonTick(float dt,Vector2 pos) {
            Companion(dt,pos);
            if(!WinterOpen) {
                if(trader)Destroy(trader.gameObject);
                if(snow)Destroy(snow);
                return;
            }
            if(Winter.energy<10 && Winter.recharge<=Now){
                Winter.energy=Mathf.Min(10,Winter.energy+1+(int)((Now-Winter.recharge)/120));Winter.recharge=Now+120;
            }
            if(!trader)trader=Spawn(cast.visitors[0],Merchant);
            if(!snow && Winter.spawn<=Now) {
                snow=Prop(BigSnow?cast.snowBoss:cast.snowball,null,World(SnowPoint));
                var renderer=snow.GetComponent<MeshRenderer>();
                renderer.sharedMaterials=new[]{cast.propPalette,cast.propPalette};
            }
            if(snow) {
                snow.transform.position=World(SnowPoint)+Vector3.up*(.12f+.1f*Mathf.Sin(Time.time*3));
                if(!Near(pos,SnowPoint,2.5f) || Winter.energy<2)capture=0;
                else if((capture+=dt)>=2) {
                    if(Winter.energy==10)Winter.recharge=Now+120;
                    Winter.energy-=2;Winter.loot=Mathf.Min(9999,Winter.loot+(BigSnow?5:1));
                    Winter.spawn=Now+8;Winter.caught++;
                    capture=0;Destroy(snow);sounds.PlayOneShot(cast.finish,.5f);Save();
                }
            }
            if(!Near(pos,Merchant,1.2f)){trade=0;atMerchant=false;}
            else if(!atMerchant && Winter.loot>0 && (trade+=dt)>=1.5f) {
                Winter.tickets+=Winter.loot;Winter.loot=0;
                atMerchant=true;trade=0;page=Page.Lottery;Save();
            }
        }
        void SeasonStart() {
            if(page!=Page.Game || data.pendingLevel || starTime>0 || designRoom!=null)return;
            if(data.stars>=104 && Winter.end==0) {Winter.end=Now+604800;page=Page.WinterIntro;Save();}
            else if(HasDiary && !Winter.petSeen){Winter.petSeen=true;page=Page.PetTrial;Save();}
            else if(data.stars>=166 && Winter.cloudEnd==0){Winter.cloudEnd=Now+432000;page=Page.Cloud;Save();}
        }
        void DrawSeason() {
            if(Winter.petSeen) {
                var r=new Rect(W-53,NavY-199,46,48);
                Art(r,ScreenArt("Pet"),134,242,89,93);
                if(Winter.petUntil>Now)Button(new Rect(r.x,r.y+34,47,16),Seconds(Winter.petUntil-Now),Ink,10);
            }
            if(Winter.cloudEnd>Now) Art(new Rect(W-50,167,45,42),ScreenArt("Pay7a"),311,166,46,43);
            if(!WinterOpen)return;
            Art(new Rect(W-51,218,46,48),ScreenArt("Zone6"),309,218,46,48);
            Button(new Rect(W-51,251,47,14),Winter.loot+"/30",Ink,10);
            var point=ProjectPoint(Merchant,2.45f);
            if(Visible(point))Button(Center(point,43),Winter.tickets+"\nTICKETS",Red,9);
            if(trade>0)ActionIcon(Merchant,1.82f,trade/1.5f);
            if(snow) {
                var pt=ProjectPoint(SnowPoint,2.4f);
                if(Visible(pt))Label(Center(pt,55),"⚡ "+Winter.energy,Gold,14);
                if(capture>0)ActionIcon(SnowPoint,2.8f,capture/2);
            }
            if(Winter.caught==0)Pointer(SnowPoint,2.7f);
            else if(Winter.loot>0 && Winter.spins==0)Pointer(Merchant,2.7f);
        }
        bool SeasonClick(Vector2 p) {
            if(p.x<W-55)return false;
            if(Winter.petSeen && Mathf.Abs(p.y-NavY+175)<24)page=Page.PetTrial;
            else if(Winter.cloudEnd>Now && Mathf.Abs(p.y-188)<22)page=Page.Cloud;
            else if(WinterOpen && Mathf.Abs(p.y-242)<24)page=Page.Lottery;
            else return false;
            return true;
        }
        void Spin(int count) {
            int price=count==1?5:40;
            if(Winter.tickets<price || spinTimer>Time.unscaledTime)return;
            Winter.tickets-=price;
            int gem=0,token=0,pop=0;
            // Local rewards for the offline event preview. Live server weights are unknown.
            for(int i=0;i<count;i++) {
                int slot=UnityEngine.Random.Range(0,6);
                if(slot==0)gem+=3;
                else if(slot<4)token+=slot==1?3:slot==2?6:12;
                else pop+=slot==4?12:15;
                Winter.spins++;
                if(Winter.spins==5)VIP.tokens++;
                if(Winter.spins==10)money+=Level>=6?520:260;
                if(Winter.spins==20)Winter.loot=Mathf.Min(9999,Winter.loot+10);
                if(Winter.spins==30)data.tokens+=3;
            }
            Winter.loot=Mathf.Min(9999,Winter.loot+pop);
            data.gems+=gem;data.tokens+=token;
            lastPrize=$"+{token} Tokens\n+{gem} Gems\n+{pop} Lollipops";
            spinTimer=Time.unscaledTime+1.5f;Save();
        }
        void SeasonInput(Vector2 point,bool esc) {
            var p=point-new Vector2(W/2-180,H/2-360);
            if(esc || p.x>281 && p.y<162 || page==Page.WinterIntro){page=Page.Game;return;}
            if(page==Page.PetTrial) {
                if(p.x<114 || p.x>243 || Mathf.Abs(p.y-524)>27 || Winter.petUntil>Now)return;
                void Adopt() {
                    if(Winter.trial)RecordReward("pet");
                    Winter.trial=true;Winter.petUntil=Now+300;page=Page.Game;Save();
                }
                if(Winter.trial)WatchReward(Adopt);else Adopt();
                return;
            }
            if(page==Page.Cloud){
                if(p.x<130 && p.y>310 && p.y<484) {
                    int i=p.y<399?0:1;
                    if((Winter.cloudClaims&1<<i)==0){Winter.cloudClaims|=1<<i;data.tokens+=i==0?4:6;Save();}
                }
                return;
            }
            if(p.y>581 && p.y<632){page=p.x<180?Page.Lottery:Page.WinterShop;return;}
            if(page==Page.Lottery && p.y>510 && p.y<572)Spin(p.x<180?1:10);
            if(page==Page.WinterShop && p.y>492 && p.y<570) {
                if(p.x>211 && Winter.purchases<10 && Winter.loot>=40){Winter.purchases++;Winter.loot-=40;money+=980;Save();}
                else if(p.x<129 && Winter.loot>=100){Winter.loot-=100;VIP.tokens++;Save();}
            }
        }
        void SeasonDraw(Color dim) {
            TopBar();Box(new Rect(0,0,W,H),dim,0);
            float x=W/2,y=H/2;
            if(page==Page.PetTrial) {
                Backdrop("Pet",67,163,226,402);
                CloseAt(new Vector2(x+108,y-215));
                var label=Winter.petUntil>Now?Seconds(Winter.petUntil-Now):!Winter.trial?"FREE":Application.isEditor?"VIDEO · TEST":"OFFLINE";
                Button(new Rect(x-62,y+143,124,44),label,MobileGreen,14);return;
            }
            if(page==Page.Cloud) {
                Backdrop("Cloud",25,123,310,526);CloseAt(new Vector2(x+129,y-256));
                for(int i=0;i<2;i++) Button(new Rect(x-118,y-29+102*i,77,25),(Winter.cloudClaims&1<<i)!=0?"OK":"CLAIM",MobileGreen,11);
                return;
            }
            if(page==Page.WinterIntro) {Backdrop("Snow",14,73,332,519);return;}
            bool lottery=page==Page.Lottery;
            Backdrop(lottery?"Spin":"Lolly",12,73,336,561);
            CloseAt(new Vector2(x+140,y-258));
            Button(new Rect(x-134,y-104,268,27),Winter.tickets+" TICKETS    "+Winter.loot+" LOLLIPOPS",Ink,12);
            if(lottery) {
                var r=new Rect(x-79,y-67,158,126);
                Box(r,new Color(.12f,.39f,.24f),10);
                Label(r,Time.unscaledTime<spinTimer?"• • •":lastPrize!=""?lastPrize:"SPINS   "+Winter.spins,Color.white,15);
            }
        }
    }
}

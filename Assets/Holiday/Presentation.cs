using UnityEngine;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    enum Shot { Player, Guest, Bath, Paper, Staff, Gate, Bar, Design }
    enum RewardKind { None, Style, Double, Rocket, Vip, Calendar, Ride, Crown, Treasure, Material, Income, Transfer }
    Shot shot,prior;
    RewardKind reward;
    HotelActor firstGuest;
    Vector2 focus,from,starOrigin;
    float tourLeft,blendAge,fromFov,designAge,revealAge,starLeft,flightLeft,adLeft;
    int preview,starsFlying,flightCash,flightTokens;
    const float Blend=.6f, Reveal=.85f, StarTime=1.10f, Flight=1.06f;
    bool Guided=>firstGuest||tourLeft>0;
    bool Modal=>prompt!=BeachPrompt.None||ridePanel||treasurePanel||vipPanel||crownPlot>=0||rocket||s.pendingDesign>0||s.pendingLevel>0||reward!=RewardKind.None||flightLeft>0;
    bool East=>Expanded&&player.Position.y>=Seam;
    void Tour(Shot type,Vector2 at,float time){
        shot=type;focus=at;tourLeft=time;held=false;
    }
    void Grant(int slot,int amount)=>GrantAt(Pad(slot),amount);
    void GrantAt(Vector2 origin,int amount){
        if(amount>0){
            starOrigin=origin;starsFlying=amount;starLeft=StarTime;
            s.stars+=amount;
            if(s.claimed<e.goals.Length&&s.stars>=Goal){
                s.pendingLevel=s.claimed+1;revealAge=0;
            }
        }
        Ping(cast.unlock);Flush();
    }
    void BeginDesign(int plot){
        s.pendingDesign=plot+1;preview=0;designAge=0;held=false;
        designError=0;ClosePacks();
        PrepareCards(Tier(plot)+1,Bar(plot));
        Refresh(Slot(plot));
    }
    void PreviewStyle(int style){
        if(reward!=RewardKind.None||s.pendingDesign==0||style==preview||style<0||style>2)return;
        designError=0;preview=style;Refresh(Slot(s.pendingDesign-1));
    }
    const int StyleGemPrice=30;
    bool GemOption=>s.pendingDesign>0&&e.goals.Length>=2&&s.stars>=e.goals[1];
    float designError;
    // A production host supplies a rewarded-video presenter. Invoke completion
    // on Unity's main thread, with true only on the earned-reward callback.
    public System.Action<string,System.Action<bool>> ShowRewardedVideo { get; set; }
    bool externalVideo;
    int videoRequest;
    void Unavailable(string reason){notice=reason;designError=2.2f;}
    void RequestStyleVideo(){
        if(gemShop||s.pendingDesign==0||preview!=2||reward!=RewardKind.None||designAge<Blend+.32f)return;
        int selection=s.pendingDesign;
        RequestMovie(RewardKind.Style,"ad_rewarded_room_upgrade",()=>{
            if(s.pendingDesign==selection&&preview==2)ApplyStyle();
        });
    }
    void RequestMovie(RewardKind kind,string placement,System.Action earnedReward){
        if(ShowRewardedVideo==null){
            if(Application.isEditor)Watch(kind);
            else Unavailable("Video şu anda kullanılamıyor");
            return;
        }
        int request=++videoRequest;
        reward=kind;externalVideo=true;held=false;
        void Complete(bool earned){
            if(!this||request!=videoRequest||!externalVideo)return;
            CloseReward();
            if(earned){nextBreak=Time.realtimeSinceStartup+e.smart.skip_after_rewarded;earnedReward();}
            else Unavailable("Video tamamlanmadı");
        }
        try{ShowRewardedVideo(placement,Complete);}
        catch(System.Exception ex){Debug.LogException(ex);Complete(false);}
    }
    void ConfirmStyle(bool gems=false){
        if(s.pendingDesign==0||designAge<Blend+.32f||externalVideo||gemShop)return;
        if(gems){
            if(preview!=2||!GemOption||reward!=RewardKind.None)return;
            if(s.gems<StyleGemPrice){
                if(Application.isEditor&&e.gems!=null&&e.gems.Length>0)gemShop=true;
                else Unavailable("Yeterli elmas yok");
                return;
            }
            s.gems-=StyleGemPrice;
        }else if(preview==2&&(!Application.isEditor||reward!=RewardKind.Style||adLeft>0))return;
        ApplyStyle();
    }
    void ApplyStyle(){
        int plot=s.pendingDesign-1,slot=Slot(plot);
        s.pendingDesign=0;s.styles[plot]=preview;
        AccrueIncome();s.rank[slot]++;
        CloseReward();
        DirtVisual(plot);
        Grant(slot,e.stars[Band(Tier(plot),preview)]);
    }
    void Claim(bool twice,bool gems=false,bool earned=false){
        if(s.pendingLevel!=s.claimed+1||revealAge<Reveal||starLeft>0)return;
        if(twice){
            if(e.money[s.claimed]<=0)return;
            if(gems){
                if(BeachLevel<4||s.gems<30||reward!=RewardKind.None)return;
                s.gems-=30;
            }else if(!earned&&(!Application.isEditor||reward!=RewardKind.Double||adLeft>0))return;
        }
        int mult=twice?2:1;
        flightCash=e.money[s.claimed]*mult;flightTokens=e.tokens[s.claimed]*mult;
        s.cash+=flightCash;s.tokens+=flightTokens;
        levelArt=null;s.claimed=s.pendingLevel;s.pendingLevel=0;s.award=true;
        flightLeft=Flight;CloseReward();Ping(cast.coin);Flush();
    }
    void Watch(RewardKind kind){
        if(!Application.isEditor||reward!=RewardKind.None)return;
        reward=kind;adLeft=15;held=false;
    }
    bool rocket,offerLive,insideOffer;
    float offerLife,offerDelay,offerStill;
    void OfferAtGate(Vector2 p,Vector2 movement,float dt){
        if(!Near(p,Pad(offerGate),.89f)){insideOffer=false;offerStill=0;return;}
        if(movement.sqrMagnitude>=.01f){offerStill=0;return;}
        if(!insideOffer&&(offerStill+=dt)>=.54f){rocket=insideOffer=true;offerDelay=0;}
    }
    void FinishPreview(){
        if(!Application.isEditor||adLeft>0)return;
        if(reward==RewardKind.Transfer){CloseReward();return;}
        if(reward!=RewardKind.None)nextBreak=Time.realtimeSinceStartup+e.smart.skip_after_rewarded;
        if(reward==RewardKind.Material){CloseReward();DeliverGate(false);}
        else if(reward==RewardKind.Income){CloseReward();TakeIncome(false);}
        else if(reward==RewardKind.Vip){CloseReward();AcceptVip();}
        else if(reward==RewardKind.Style)ConfirmStyle();
        else if(reward==RewardKind.Treasure){CloseReward();ClaimTreasure();}
        else if(reward==RewardKind.Crown){CloseReward();ApplyCrown(crownPlot);}
        else if(reward==RewardKind.Double)Claim(true);
        else if(reward==RewardKind.Calendar){CloseReward();TakeDay(videoDay,true);}
        else if(reward==RewardKind.Ride){CloseReward();StartRide();}
        else if(reward==RewardKind.Rocket&&rocket&&offerLive){
            s.cash+=offers[offerGate+1,0].cash*5;rocket=offerLive=false;CloseReward();Ping(cast.coin);Flush();
        }
    }
    void CloseReward(){externalVideo=false;reward=RewardKind.None;adLeft=0;held=false;}
    bool AdvancePresentation(float dt){
        designError-=dt;
        if(externalVideo)return true;
        if(reward!=RewardKind.None){adLeft-=Time.unscaledDeltaTime;return true;}
        if(prompt!=BeachPrompt.None||ridePanel||treasurePanel||vipPanel||crownPlot>=0)return true;
        if(rocket){offerDelay-=dt;return true;}
        if(offerLive&&(offerLife-=dt)<=0)offerLive=false;
        starLeft=Mathf.Max(0,starLeft-dt);
        if(s.pendingDesign!=0){designAge+=dt;return true;}
        if(s.pendingLevel!=0){
            if(starLeft==0)revealAge+=dt;
            return true;
        }
        if(flightLeft>0){
            flightLeft-=dt;
            if(flightLeft<=0&&!Expanded)Tour(Shot.Gate,Pad(Gate),1.85f);
            else if(flightLeft<=0&&PriceOf(NextGate)>0)Tour(Shot.Gate,Pad(NextGate),1.85f);
            return true;
        }
        if(tourLeft>0){
            RevealCoral(dt);
            tourLeft-=dt;
            if(tourLeft<=0)shot=Shot.Player;
            else if(shot!=Shot.Guest)return true;
        }
        if(!Guided&&coralIntro){coralIntro=false;ShowPrompt(BeachPrompt.Welcome);return true;}
        if(!Guided&&loaderIntro){loaderIntro=false;ShowPrompt(BeachPrompt.Loader);return true;}
        return false;
    }
    void Frame(float dt){
        if(OnTour){TravelCamera();return;}
        AdvancePickups(dt);
        AnimateDiscard(dt);
        DrawVipCash(dt);
        AnimateTreasure(dt);
        // Use the scene camera's pitch and keep the original follow distance.
        lens.orthographic=false;
        float distance=Mathf.Sqrt(16f*16f+11f*11f);
        var target=player.Position;
        if(pierIntro>0&&shot==Shot.Player&&!firstGuest&&!Modal){
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(pierIntro/2.2f));
            target=Vector2.Lerp(target,new Vector2(-2.46f,PierZ+1.68f),t);
            distance+=t*Mathf.Max(0,18.8f/(1.02f*lens.aspect)-distance);
        }
        var view=rocket?Shot.Gate:firstGuest?Shot.Guest:shot;
        if(view==Shot.Bath&&tourLeft<=2.35f)view=Shot.Paper;
        if(s.pendingDesign>0)view=Shot.Design;
        if(view!=Shot.Player){
            target=rocket?Pad(offerGate):focus;
            if(view==Shot.Design){
                target=sites[s.pendingDesign-1]+Vector2.down*(Bar(s.pendingDesign-1)?.47f:1.29f);

            }else if(view==Shot.Paper)target=depot;
            else if(firstGuest){
                var at=firstGuest.Position;
                float t=Mathf.InverseLerp(desk.y,sites[0].y-1.32f,at.y);
                target=Vector2.Lerp(Vector2.Lerp(desk,at,Mathf.SmoothStep(0,1,t*2)),sites[0],Mathf.SmoothStep(0,1,(t-.45f)/.55f));
            }
        }
        if(view==Shot.Player&&VipInFocus)target=VipFocus();
        if(prior!=view){
            from=camCenter;fromFov=lens.fieldOfView;blendAge=0;prior=view;
        }
        blendAge+=dt;
        float fit=Mathf.Clamp(.5f/lens.aspect,.83f,1.09f);
        float degrees=view==Shot.Design?53:60;
        float fov=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(.5f*degrees*Mathf.Deg2Rad)*fit);
        if(view==Shot.Design){
            float height=Mathf.Max(Bar(s.pendingDesign-1)?13.05f:12.27f,5.58f/lens.aspect);
            fov=2*Mathf.Rad2Deg*Mathf.Atan(.5f*height/distance);
        }
        float tBlend=Mathf.SmoothStep(0,1,blendAge/Blend);
        if(blendAge<Blend){
            camCenter=Vector2.Lerp(from,target,tBlend);
            lens.fieldOfView=Mathf.Lerp(fromFov,fov,tBlend);
        }else{
            camCenter=Vector2.Lerp(camCenter,target,1-Mathf.Exp(-(view==Shot.Player?22:7)*dt));
            lens.fieldOfView=fov;
        }
        lens.transform.position=V(camCenter,1)-lens.transform.forward*distance;
        for(int i=0;i<Count;i++){
            piles[TipPile(i)].Tick(s.tips[i],dt);
            DirtVisual(i);
            if(doors[i]){
                stallLamps[i].localRotation=s.bathing[i]==2?Quaternion.Euler(0,180,0):Quaternion.identity;
                bool open=trips.Exists(t=>t.stall==i&&(t.stage==12||t.stage==13));
                doors[i].localRotation=Quaternion.RotateTowards(doors[i].localRotation,Quaternion.Euler(0,open?-95:0,0),540*dt);
            }
        }
        piles[DeskPile].Tick(s.desk,dt);
        piles[WestWcPile].Tick(s.wc,dt);
        if(Expanded)piles[EastWcPile].Tick(s.palmCash,dt);
        if(CoralOpen){piles[CoralWcPile].Tick(s.coralCash,dt);piles[RecyclePile].Tick(Waste.cash,dt);}
        for(int z=3;z<OpenZones;z++)piles[WingCash(z)].Tick(s.outerCash[z-3],dt);
        tide.position=new Vector3(0,Mathf.Sin(Time.time*1.6f)*.035f,0);
    }
}
}

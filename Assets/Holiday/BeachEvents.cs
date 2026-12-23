using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    float captureTime,exchangeTime,spinUntil;
    bool Festival=>Book.festivalEnd>RewardNow;
    bool Clouds=>Book.cloudEnd>RewardNow;
    Vector2 ShellPoint=>new(0,Book.caught==0?-1.25f:9+5*(Book.caught%6));
    static readonly Vector2 ExchangePoint=Hotel(-4.05f,-4.74f);
    bool TickRewards(float dt){
        RefreshBook();
        if(HasJournal)Book.minutes+=dt/60;
        TickRide(dt);
        if(Guided||VipInFocus||Modal)return false;
        if(BeachLevel>=2&&!Book.fundSeen){
            Book.fundSeen=true;OpenRewards(PrizeTab.Fund);Flush();return true;
        }
        if(s.stars>=104&&Book.festivalEnd==0){
            Book.festivalEnd=RewardNow+7*Day;Book.energy=10;OpenRewards(PrizeTab.Event);Flush();return true;
        }
        if(HasJournal&&!Book.journalSeen){
            Book.journalSeen=true;OpenRewards(PrizeTab.Daily);Flush();return true;
        }
        if(BeachLevel>=5&&!Book.shopSeen){
            Book.shopSeen=true;OpenRewards(PrizeTab.Shop);Flush();return true;
        }
        if(s.stars>=166&&Book.cloudEnd==0){
            Book.cloudEnd=RewardNow+5*Day;OpenRewards(PrizeTab.Event);Flush();return true;
        }
        return false;
    }
    void CollectShells(Vector2 p,float dt){
        if(!Festival)return;
        long now=RewardNow;
        if(Book.energy<10&&Book.recharge<=now){
            Book.energy=Min(10,Book.energy+1+(int)((now-Book.recharge)/120));
            Book.recharge=now+120;Store();
        }
        if(Book.spawn>now||Book.energy<2||!Near(p,ShellPoint,2.5f))captureTime=0;
        else if((captureTime+=dt)>=2){
            if(Book.energy==10)Book.recharge=now+120;
            Book.energy-=2;
            Book.loot=Min(9999,Book.loot+(Book.caught%5==0?5:1));
            Book.caught++;Book.spawn=now+8;captureTime=0;Ping(cast.finish);Flush();
        }
        if(Book.loot==0||!Near(p,ExchangePoint,1.2f))exchangeTime=0;
        else if((exchangeTime+=dt)>=1.5f){
            Book.eventTickets+=Book.loot;Book.loot=0;exchangeTime=0;
            OpenRewards(PrizeTab.Event);Flush();
        }
    }
    void EventMarks(){
        if(!Festival)return;
        void Mark(Vector2 at,string name,float progress){
            var p=Project(at,.45f);
            if(!OnBeach(p,60))return;
            Pill(Box(p.x,p.y,116,32),Milk,15);
            Caption(Box(p.x,p.y,103,27),name,17,HudNavy);
            if(progress>0)Pill(new Rect(p.x-50,p.y+16,100*Clamp01(progress),6),Ocean,3);
        }
        if(Book.spawn<=RewardNow&&Book.energy>=2)Mark(ShellPoint,Book.caught%5==0?"+5 kabuk":"+1 kabuk",captureTime/2);
        if(Book.loot>0)Mark(ExchangePoint,"Bilete çevir",exchangeTime/1.5f);
    }
    void CloudGift(int row){
        if(!Clouds||(Book.cloud&(1<<row))!=0)return;
        Book.cloud|=1<<row;
        int amount=row==0?4:6;s.tokens+=amount;RewardSaved("+"+amount+" jeton");
    }
    // Hotel 1's local preview uses six equally likely outcomes. No server odds are assumed.
    void DrawTickets(int count){
        int price=count==1?5:40;
        if(!Festival||(count!=1&&count!=10)||Book.eventTickets<price||Time.unscaledTime<spinUntil)return;
        Book.eventTickets-=price;
        int before=s.tokens,gems=s.gems,extra=0;
        for(int i=0;i<count;i++){
            int slot=Random.Range(0,6);
            if(slot==0)s.gems+=3;
            else if(slot<4)s.tokens+=slot==1?3:slot==2?6:12;
            else extra+=slot==4?12:15;
            Book.spins++;
            if(Book.spins==5)Book.guestPacks++;
            if(Book.spins==10)s.cash+=BeachLevel>=6?520:260;
            if(Book.spins==20)extra+=10;
            if(Book.spins==30)s.tokens+=3;
        }
        Book.loot=Min(9999,Book.loot+extra);
        spinUntil=Time.unscaledTime+1.5f;
        RewardSaved($"+{s.tokens-before} jeton • +{s.gems-gems} elmas • +{extra} kabuk");
    }
}
}

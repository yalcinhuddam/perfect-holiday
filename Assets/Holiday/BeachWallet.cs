using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    public Texture2D tokenIcon,walletGemIcon,festivalEnergyIcon,festivalTicketIcon;

    // The special guest introduction follows the first purchase in the fourth cove.
    // Valentina's earlier VIP offer does not unlock the empty candy counter.
    bool ShowCandy=>s.candy>0||Tier(9)>0;
    bool ShowTokens=>BeachLevel>=3;
    bool EventWallet=>BeachLevel>=7&&Festival;
    int ShownTokens=>PayoutBalance(s.tokens,flightTokens);
    int PayoutBalance(int total,int delta)=>Max(0,total-RoundToInt(delta*Clamp01(flightLeft/.57f)));

    // Right to left, starting at the safe edge. Allow candy without tokens in an imported save.
    enum Currency { Gem, Cash, Token, Candy, Ticket, Energy }
    int WalletCount=>EventWallet?6:2+(ShowTokens?1:0)+(ShowCandy?1:0);
    float CellWidth(int count)=>Min(56,(coast.width-282)/count);
    Vector2 WalletPoint(int index,int count)=>new(coast.xMax-9-(index+.5f)*CellWidth(count),coast.y+33);
    Vector2 CashPoint=>WalletCount==2?new(coast.xMax-165,coast.y+50):WalletPoint(1,WalletCount);
    Vector2 TokenPoint=>ShowTokens?WalletPoint(2,WalletCount):StarPoint;
    static string WalletText(int value,bool festival){
        if(value<(festival?10000:1000))return value.ToString();
        return (value/1000f).ToString("0.#",System.Globalization.CultureInfo.InvariantCulture)+"K";
    }
    Texture2D WalletIcon(Currency id)=>id switch {
        Currency.Gem=>walletGemIcon,Currency.Cash=>cast.bank,Currency.Token=>tokenIcon,
        Currency.Candy=>cast.candy,Currency.Ticket=>festivalTicketIcon,_=>festivalEnergyIcon
    };
    int WalletBalance(Currency id)=>id switch {
        Currency.Gem=>s.gems,Currency.Cash=>s.trip.away?s.trip.islandCash:ShownCash,
        Currency.Token=>ShownTokens,Currency.Candy=>s.candy,Currency.Ticket=>Book.eventTickets,_=>Book.energy
    };
    void DrawWallet(){
        if(Event.current.type!=EventType.Repaint)return;
        int count=WalletCount;
        float right=coast.xMax,y=coast.y;
        if(count==2){
            Pill(new(right-216,y+33,101,41),HudShadow,21);
            Pill(new(right-104,y+33,95,41),HudShadow,21);
            SpriteRegion(new(right-231,y+23,225,54),279,74,225,54);
            NumberLine(Box(right-151.5f,y+48.5f,56,39),Digits(ShownCash),Face.Balance);
            NumberLine(Box(right-41,y+48.5f,43,39),Digits(s.gems),Face.Balance,true);
            return;
        }
        float cell=CellWidth(count),width=count*cell+6;
        var panel=new Rect(right-width-6,y+9,width,70);
        Pill(Drop(panel,4),HudShadow,22);
        Pill(panel,Color.white,22);
        HudGloss(Grow(panel,-3),HudNavy,19);
        for(int i=0;i<count;i++){
            var id=i==2&&!ShowTokens?Currency.Candy:(Currency)i;
            var point=WalletPoint(i,count);
            float size=Min(37,cell-4);
            if(i>0)Pill(Box(point.x+cell*.5f,y+46,1.4f,34),new Color(1,1,1,.17f),.7f);
            GUI.DrawTexture(Box(point.x,point.y,size,size),WalletIcon(id),ScaleMode.ScaleToFit);
            Caption(Box(point.x,y+62,cell-3,23),WalletText(WalletBalance(id),count==6),count==6?15:17,Color.white);
        }
    }
    void DrawPayout(){
        if(flightLeft<=0||Event.current.type!=EventType.Repaint)return;
        float age=Flight-flightLeft;
        Vector2 cashGoal=CashPoint,tokenGoal=TokenPoint;
        for(int i=0;i<18;i++){
            bool cash=i%2==0;
            if((cash?flightCash:flightTokens)<=0)continue;
            float t=(age-.021f*i)/.69f;
            if(t<=0||t>=1)continue;
            float side=cash?1:-1;
            Vector2 start=coast.center+new Vector2(50*side,106);
            Vector2 bend=new Vector2(side*(64+i*2.8f),-55+i*4.2f)*Sin(PI*t);
            var at=Vector2.Lerp(start,cash?cashGoal:tokenGoal,t*t)+bend;
            float size=cash?45-14*t:38-9*t;
            GUI.DrawTexture(Box(at.x,at.y,size,size),cash?cast.bank:tokenIcon,ScaleMode.ScaleToFit);
        }
    }
}
}

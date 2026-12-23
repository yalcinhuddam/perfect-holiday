using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    // Keep the pickup on dry sand between the VIP walkway and the eastern palm.
    static readonly Vector2 TowelRack=new(7.34f,6.06f);
    static readonly Vector2 TowelPickup=TowelRack+Vector2.down*1.48f;
    const int WaitForTowel=17, TowelStars=136;
    Transform towelRack,foldedTowel,carriedTowel;
    Texture2D towelIcon;
    Trip towelGuest;
    bool returningRolls,atDepot;
    float towelThanks;
    Vector2 towelServedAt;
    bool TowelsOpen=>Expanded&&Tier(4)>0;
    static Vector2 TowelDrop(int plot)=>sites[plot]+Vector2.down*2.09f;
    Vector2 TowelGoal=>s.holdingTowel?TowelDrop(towelGuest.plot):s.rolls>0?depot:TowelPickup;

    void OpenTowels(){
        if(!TowelsOpen||towelRack)return;
        var kit=Resources.Load<GameObject>("TowelStation");
        towelRack=Instantiate(kit.transform.Find("Rack"),transform,false);
        towelRack.name="Plaj havluları";
        towelRack.position=V(TowelRack);
        foldedTowel=towelRack.Find("Towel");
        carriedTowel=Instantiate(foldedTowel,player.transform,false);
        carriedTowel.localScale=Vector3.one*.7f;
        carriedTowel.localRotation=Quaternion.identity;
        carriedTowel.localPosition=P(0,.735f,.46f);
        towelIcon=Resources.Load<Texture2D>("TowelIcon");
        Shadow(towelRack,P(.12f,0,-.06f),3.3f,1.91f);
        var contacts=new Contacts();
        contacts.Add(P(0,.017f,0),2.78f,1.52f);
        contacts.Build(this,towelRack);
        ShowTowel();
    }
    void ShowTowel(){
        if(!towelRack)return;
        foldedTowel.gameObject.SetActive(!s.holdingTowel);
        carriedTowel.gameObject.SetActive(s.holdingTowel&&!playerAtDesk);
        player.Carry((s.holdingTowel||s.rolls>0)&&!playerAtDesk);
    }
    void RestoreTowels(){
        OpenTowels();
        int i=s.towelBooking-1;
        if(TowelsOpen&&i>=0&&i<Count&&!Bar(i)&&s.bookings[i]>0){
            var trip=trips.Find(t=>t.plot==i);
            if(trip!=null){WaitAtLounger(trip);return;}
        }
        s.towelBooking=0;s.holdingTowel=false;
        ShowTowel();
    }
    void WaitAtLounger(Trip t){
        towelGuest=t;
        s.towelBooking=t.plot+1;
        t.stage=WaitForTowel;
        t.guest.Move(TowelDrop(t.plot),Vector2.down);
    }
    bool RequestTowel(Trip t){
        if(!TowelsOpen||s.stars<TowelStars||towelGuest!=null||s.towelDelay>0||Bar(t.plot))return false;
        if(s.towelServed&&Random.value>=cast.economy.guestWishProbability)return false;
        WaitAtLounger(t);
        Store();
        return true;
    }
    void ServeTowel(Vector2 p){
        bool wasAtDepot=atDepot;
        atDepot=Near(p,depot,1.55f);
        if(!atDepot)returningRolls=false;
        if(towelGuest==null)return;
        if(!s.holdingTowel){
            // A full WC can leave the player with spare rolls. Let them return
            // those to the unlimited supply rack without having to wait for a guest.
            if(s.rolls>0){
                if(!atDepot||wasAtDepot)return;
                returningRolls=true;s.rolls=0;Ping(cast.finish);Store();return;
            }
            if(!Near(p,TowelPickup,.97f)||p.y>TowelRack.y-.85f)return;
            s.holdingTowel=true;ShowTowel();Ping(cast.finish);Flush();
            return;
        }
        if(!Near(p,TowelDrop(towelGuest.plot),1.18f))return;
        var t=towelGuest;
        towelGuest=null;s.holdingTowel=false;s.towelBooking=0;
        s.towelServed=true;s.towelDelay=e.wish[3];
        ShowTowel();
        BeginStay(t);
        Book.errands++;Book.requests++;
        s.cash+=e.wish[0];s.tokens+=e.wish[1];
        towelServedAt=TowelDrop(t.plot);towelThanks=2.1f;
        GrantAt(towelServedAt,e.wish[2]);
    }
    void TowelBadge(Vector2 p){
        if(!OnBeach(p,25))return;
        Pill(Box(p.x,p.y+3,53,53),HudShadow,27);
        Pill(Box(p.x,p.y,53,53),Milk,27);
        HudGloss(Box(p.x,p.y,48,48),Tint("197ebf"),24);
        GUI.DrawTexture(Box(p.x,p.y,48,48),towelIcon);
    }
    void TowelMarks(){
        if(!towelRack)return;
        if(!s.holdingTowel)TowelBadge(Project(TowelRack,2.79f));
        if(towelGuest!=null){
            TowelBadge(Project(TowelDrop(towelGuest.plot),2.92f));
            if(!s.holdingTowel&&s.rolls>0){
                var at=Project(player.Position,2.96f);
                Caption(Box(at.x,at.y,236,28),"Ruloları depoya bırak",18,Milk,2,HudNavy);
            }
        }
        if(!s.holdingTowel){
            var p=Project(TowelPickup,.06f);
            if(OnBeach(p,43)){
                float k=Abs(Project(TowelPickup+Vector2.right,.06f).x-p.x);
                var old=GUI.matrix;
                GUIUtility.ScaleAroundPivot(Vector2.one*(k/59f),p);
                SpriteRegion(Box(p.x-43,p.y-22,40,33),877,714,40,33);
                SpriteRegion(Box(p.x+42,p.y-22,40,33),959,714,40,33);
                SpriteRegion(Box(p.x-43,p.y+22,41,32),877,774,41,32);
                SpriteRegion(Box(p.x+42,p.y+22,42,32),958,774,42,32);
                GUI.matrix=old;
                if(towelGuest==null&&Near(player.Position,TowelPickup,1.55f)){
                    string hint=s.stars<TowelStars?"Havlu talepleri • "+TowelStars+" yıldız":"Havlu isteyen misafir yok";
                    Caption(Box(p.x,p.y+k*.92f,251,28),hint,17,Milk,2,HudNavy);
                }
            }
        }
        if(towelThanks>0){
            var p=Project(towelServedAt,2.55f);
            Caption(Box(p.x,p.y,260,30),"+"+e.wish[0]+" $   +"+e.wish[1]+" jeton   +"+e.wish[2]+" yıldız",19,Milk,2,HudNavy);
        }
    }
}
}

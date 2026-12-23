using UnityEngine;
using static UnityEngine.Mathf;

namespace HotelPlay {
public sealed partial class SunnyBeach {
    const int DeskPile=3, WestWcPile=4, EastWcPile=8;
    static int CoralTips=>VipPile+VipSpots.Length;
    static int CoralWcPile=>CoralTips+3;
    static int RecyclePile=>CoralTips+4;
    static int WingCash(int z)=>RecyclePile+4*(z-2);
    static int TipPile(int plot)=>plot>=9?WingCash(plot/3)-3+plot%3:plot<3?plot:plot<6?plot+2:CoralTips+plot-6;
    readonly CashDisplay[] piles=new CashDisplay[WingCash(6)+1];
    Transform cashKit;

    // Keep the desk pile on its pickup target. Offset tips and WC revenue clear of the decks.
    void Revenue(Transform root,int index,Vector2 point){
        if(!cashKit)cashKit=Resources.Load<GameObject>("BeachCash").transform.Find("Level1");
        bool wc=index==WestWcPile||index==EastWcPile||index==CoralWcPile||index==RecyclePile||index>RecyclePile&&(index-RecyclePile)%4==0;
        bool tip=index!=DeskPile&&!wc;
        var anchor=Node(root,tip?"Gratuity":"Takings",V(point));
        // Keep the collection trigger at the room tip anchor. Draw bills
        // just beyond the cushion or stool so they remain visible on all tiers.
        if(tip){
            int plot=index>RecyclePile?9+(index-RecyclePile-1)/4*3+(index-RecyclePile-1)%4:index<3?index:index<CoralTips?index-2:6+index-CoralTips;
            anchor.localPosition+=V(DisplayTip(plot)-Tip(plot));
        }
        piles[index]=new CashDisplay(this,anchor,cashKit,tip,index);
    }

    // Each collected pile emits a fan of individual bills. The balance is saved once
    // on contact. Only the HUD waits for each part of the fan to reach the player.
    sealed class FlyingBill {
        public Transform model;
        public Vector3 scale, start, peak;
        public float time, rise, pull, roll, yaw, tilt, size;
        public int share;
    }
    readonly System.Collections.Generic.List<FlyingBill> billPool=new();
    int airborne, burstIndex, unsettledCash, lastBalance;
    int ShownCash=>PayoutBalance(s.cash-unsettledCash-(treasureFlight>.32f?treasureQuote:0),flightCash);

    FlyingBill GetBill(){
        if(airborne==billPool.Count){
            Transform t=Instantiate(cast.banknote,transform).transform;
            billPool.Add(new FlyingBill{model=t,scale=t.localScale});
        }
        return billPool[airborne++];
    }

    void ScatterMoney(CashDisplay source,int amount,Vector2 playerAtPickup){
        int slots=source.SlotCount(amount);
        int count=Min(24,slots+4);
        float phase=Repeat(++burstIndex*2.39996f,2*PI);
        // The outer bills rise higher as the pile grows. Stratified angles keep
        // even small pickups readable without advancing Unity's gameplay RNG.
        float spread=Lerp(1.34f,2.37f,InverseLerp(4,20,count));
        Vector3 centre=Vector3.Lerp(source.Origin,V(playerAtPickup),.39f);
        for(int i=0;i<count;i++){
            var bill=GetBill();
            float order=i/(float)(count-1);
            float angle=phase+i*2.39996f;
            float ring=Sqrt((i+.65f)/count);
            float side=Sin(angle), vertical=Cos(angle);
            float jitter=Repeat(i*.618034f+phase*.27f,1);
            bill.start=source.LaunchPoint(i%slots);
            bill.peak=centre+new Vector3(spread*ring*side,
                3.32f+vertical*ring*1.08f+.5f*order,vertical*ring*.76f);
            bill.time=-.076f*Repeat(i*.37f,1);
            bill.rise=.175f+.10f*order+.042f*jitter;
            bill.pull=.19f+.13f*order+.04f*jitter;
            bill.roll=side*25;
            bill.tilt=24+vertical*15;
            bill.yaw=(side>=0?1:-1)*(128+110*jitter);
            bill.size=.86f+.23f*jitter;
            bill.share=amount/count+(i<amount%count?1:0);
            PoseBill(bill,V(playerAtPickup,1.64f));
            bill.model.gameObject.SetActive(true);
        }
        unsettledCash+=amount;
        lastBalance=s.cash;
    }

    static void PoseBill(FlyingBill bill,Vector3 target){
        float up=Clamp01(bill.time/bill.rise);
        float down=Clamp01((bill.time-bill.rise)/bill.pull);
        // Fast launch, a short weightless apex, then accelerate into the moving player.
        float lift=1-(1-up)*(1-up)*(1-up);
        float pull=down*down;
        Vector3 p=Vector3.Lerp(bill.start,bill.peak,lift);
        p=Vector3.Lerp(p,target,pull);
        float turn=up*(2-up);
        var rotation=Quaternion.Euler(bill.tilt*turn+down*60,
            bill.yaw*(.56f*turn+.44f*down),bill.roll*turn);
        bill.model.SetPositionAndRotation(p,rotation);
        float size=Lerp(.64f,bill.size,lift)*(1-SmoothStep(0,1,InverseLerp(.57f,1,down)));
        bill.model.localScale=bill.scale*size;
    }

    void AdvancePickups(float dt){
        if(airborne==0)return;
        // Never show less than the spendable total at a purchase or a modal.
        if(s.cash<lastBalance||invest>=0||Modal||pause){
            unsettledCash=0;
            for(int i=0;i<airborne;i++)billPool[i].share=0;
        }
        lastBalance=s.cash;
        Vector3 target=V(player.Position,1.64f);
        for(int i=airborne-1;i>=0;i--){
            var bill=billPool[i];
            bill.time+=dt;
            if(bill.time<bill.rise+bill.pull){
                PoseBill(bill,target);
                continue;
            }
            unsettledCash-=bill.share;
            bill.model.gameObject.SetActive(false);
            billPool[i]=billPool[--airborne];
            billPool[airborne]=bill;
        }
    }

    sealed class CashDisplay {
        // Visual units only. Payouts and collection radii are independent of display capacity.
        const int Columns=3, Rows=2, Levels=4;
        const int PerLevel=Columns*Rows, Capacity=PerLevel*Levels;
        const float StepDelay=.052f, Settle=.19f;
        readonly Transform anchor,body,shadow,spark;
        readonly Transform[] pieces;
        readonly int amountPerBundle;
        readonly float phase,pitch,depth,rise;
        readonly Transform source;
        readonly Vector3 baseSize;
        Vector3 shadeSize;
        float clock,elapsed;
        int value,count,settled;
        public Vector3 Origin=>anchor.position;
        public int SlotCount(int amount)=>Min(1+(amount-1)/amountPerBundle,Capacity);
        public Vector3 LaunchPoint(int slot)=>anchor.TransformPoint(Position(slot)+Vector3.up*.15f);

        public CashDisplay(SunnyBeach owner,Transform root,Transform kit,bool isTip,int index){
            anchor=root;phase=index*1.71f;
            // Tips keep their own denomination and use the same banknotes as desk revenue.
            amountPerBundle=isTip?2:10;
            bool wc=index==WestWcPile||index==EastWcPile||index==CoralWcPile||index==RecyclePile||index>RecyclePile&&(index-RecyclePile)%4==0;
            float size=isTip?.66f:wc?.63f:.8f;
            pitch=.56f*size+.035f;
            depth=.954f*size+.059f;
            rise=.168f*size;
            baseSize=Vector3.one*size;
            body=Node(anchor,"Pickup",new Vector3(0,.061f,0));
            shadow=owner.Shadow(anchor,Vector3.zero,1,1);
            source=kit.Find("Bundle");
            pieces=new Transform[Capacity];
            spark=Object.Instantiate(kit.Find("Spark"),body,false);
            spark.localRotation=Quaternion.Euler(-50,0,0);
            anchor.gameObject.SetActive(false);
        }

        // Fill the far row left to right, the near row, then the next level.
        Vector3 Position(int slot){
            int cell=slot%PerLevel;
            return new Vector3((cell%Columns-(Columns-1)*.5f)*pitch,
                (slot/PerLevel)*rise,((Rows-1)*.5f-cell/Columns)*depth);
        }

        // Create additional layers only as needed. Keep them for later deposits.
        Transform Piece(int slot){
            if(pieces[slot])return pieces[slot];
            var piece=pieces[slot]=Object.Instantiate(source,body,false);
            piece.localRotation=Quaternion.Euler(0,90,0);
            piece.localScale=baseSize;
            return piece;
        }

        void SetAmount(int amount){
            int next=SlotCount(amount);
            if(value==0||next<count){
                foreach(var piece in pieces)if(piece)piece.gameObject.SetActive(false);
                settled=count=0;
            }
            if(next>count){
                // A further deposit can arrive while earlier pieces are still landing.
                if(settled==count)elapsed=0;
                count=next;
            }
            value=amount;
            anchor.gameObject.SetActive(true);
        }

        void Arrange(float dt){
            elapsed+=dt;
            int visible=settled;
            int landed=0;
            for(int i=settled;i<count;i++){
                float age=elapsed-(i-settled)*StepDelay;
                if(age<0)break;
                float t=Clamp01(age/Settle);
                float lift=.2f*(1-t)*(1-t);
                var piece=Piece(i);
                piece.localPosition=Position(i)+Vector3.up*lift;
                piece.gameObject.SetActive(true);
                if(t>=1)landed++;
                visible=i+1;
            }
            settled+=landed;
            elapsed-=landed*StepDelay;
            int width=Min(Columns,visible);
            int rows=Min(Rows,1+(visible-1)/Columns);
            float centerX=(width-Columns)*pitch*.5f;
            float centerZ=(Rows-rows)*depth*.5f;
            shadeSize=new Vector3(width*pitch*1.29f+.19f,rows*depth*1.28f+.18f,1);
            shadow.localPosition=new Vector3(centerX+.033f,.049f,centerZ-.03f);
            spark.localPosition=Position(visible-1)+new Vector3(pitch*.28f,rise+.048f,-depth*.22f);
        }
        public void Hide(){
            value=0;
            anchor.gameObject.SetActive(false);
        }
        public void Tick(int amount,float dt){
            if(amount==0){
                if(anchor.gameObject.activeSelf)Hide();
                return;
            }
            if(value!=amount)SetAmount(amount);
            clock+=dt;
            float t=clock+phase;
            if(settled!=count)Arrange(dt);
            body.localPosition=Vector3.up*.061f;
            body.localRotation=Quaternion.identity;
            body.localScale=Vector3.one;
            shadow.localScale=shadeSize;
            float flash=Clamp01(1-Abs(Repeat(t,2.38f)-.29f)/.29f);
            spark.localScale=Vector3.one*(.113f*Max(.001f,flash));
        }

    }
}
}

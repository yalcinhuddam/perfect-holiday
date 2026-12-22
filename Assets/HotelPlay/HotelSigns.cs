using UnityEngine;
using System.Collections.Generic;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        class FloorSign
        {
            public Vector2 at;
            public Texture2D icon;
            public string label;
            public System.Func<int> due;
            public int level;
            public System.Func<int> count;
            public Texture2D material;
        }
        readonly List<FloorSign> signs=new();
        void Shape(GameObject mark,int shape)
        {
            var props=new MaterialPropertyBlock();
            props.SetFloat("_Shape",shape);
            mark.GetComponent<Renderer>().SetPropertyBlock(props);
        }

        void Sign(Vector2 at,Texture2D icon,string label,System.Func<int> due,int level=0)
        {
            var frame=Mark(null,at,2.42f,level>0 ? new Color(.05f,.12f,.17f,.22f):Color.white);
            Shape(frame,level>0?3:1);
            pads.Add(frame);
            signs.Add(new FloorSign {at=at,icon=icon,label=label,due=due,level=level});
        }

        void RefreshSigns()
        {
            signs.Clear();
            if(RideAvailable) {
                pads.Add(Mark(null,TransportPoint,1.72f,Color.white));
                pads.Add(Transport(TransportPoint));
            }
            if(BonusAvailable) pads.Add(Mark(null,SuitcasePoint,1.65f,Color.white));
            foreach(var r in rooms) if(Buildable(r)) {
                Sign(r.pad,cast.roomIcon,"ROOM",()=>r.Cost-r.data.paid);
            }
            foreach(var r in rooms) if(Renovate(r))
                Sign(r.upgrade,cast.upgradeIcon,"LEVEL "+(r.data.tier+2),()=>Price(r)-r.data.paid);
            foreach(var p in posts) if(Offered(p)) {
                string role=p==reception?"RECEPTIONIST":p==parker?"VALET":p==supplier?"LOADER":"CLEANER";
                Sign(p.pad,p==parker?cast.parkingIcon:p.hired && p!=reception?cast.speedIcon:cast.staffIcon,p.hired && p!=reception?"SPEED":role,()=>p.due);
                if(p.sweets>0) {signs[^1].count=()=>p.sweets;signs[^1].material=cast.candy;}
            }
            foreach(var b in baths) if(b.available && !b.info.open)
                Sign(b.pad,cast.wcIcon,"WC",()=>b.price-b.info.paid);
            if(!data.parking) Sign(CarPoint,cast.parkingIcon,"PARKING",()=>CarCost-data.parkingPaid,ParkingAvailable?0:5);
            for(int i=data.zones;i<zonePads.Length;i++) {
                int parent=i<=3?i:i-1;
                if(parent>data.zones) continue;
                bool ready=i==data.zones && CanExpand;
                Sign(zonePads[i],cast.expand,ready?"NEW ZONE":"",ready?()=>ZonePrice-data.zonePaid:null,ready?0:i+1);
                if(ready && RollsDue>0) {signs[^1].count=()=>RollsDue;signs[^1].material=cast.rollIcon;}
            }
            if(Recycling && !data.gatePaid && Level<8) Sign(liftPad,null,"",null,8);
            if(CanFinish) Sign(liftPad,null,"NEXT HOTEL",()=>LiftDue);
        }

        // Keep the artwork and the actual payment trigger on the same floor anchor.
        void DrawSigns()
        {
            var saved=GUI.matrix;
            foreach(var sign in signs) {
                var pt=ProjectPoint(sign.at,.1f);
                if(!Visible(pt)) continue;
                var x=(ProjectPoint(sign.at+Vector2.left,.1f)-pt)/34;
                var y=(ProjectPoint(sign.at+Vector2.up,.1f)-pt)/34;
                var m=Matrix4x4.identity;
                m.SetColumn(0,new Vector4(x.x,x.y,0,0));
                m.SetColumn(1,new Vector4(y.x,y.y,0,0));
                m.SetColumn(3,new Vector4(pt.x,pt.y,0,1));
                GUI.matrix=saved*m;
                bool standing=Near(sign.at,player.Position,.95f);
                if(sign.level>0) {
                    Box(new Rect(-7,-25,14,17),Color.white,7);
                    Box(new Rect(-4,-22,8,12),Ink,4);
                    Box(new Rect(-11,-18,22,14),Color.white,3);
                    Box(new Rect(-2,-14,4,6),Ink,2);
                    Label(new Rect(-46,-6,92,18),sign.label,Color.white,12);
                    Label(new Rect(-32,9,46,19),"LEVEL",Color.white,13);
                    GUI.DrawTexture(new Rect(12,6,24,26),cast.star);
                    Label(new Rect(12,6,24,24),sign.level.ToString(),Ink,13);
                } else {
                    if(!standing) {
                        if(sign.icon) GUI.DrawTexture(new Rect(-23,-29,46,21),sign.icon,ScaleMode.ScaleToFit);
                        Label(new Rect(-46,-10,92,19),sign.label,Color.white,sign.label.Length>8?11:13);
                    }
                    int left=Mathf.Max(0,sign.due());
                    float row=standing?24:16;
                    if(sign.count!=null && sign.count()>0) {
                        GUI.DrawTexture(new Rect(16,row-10,21,20),sign.material,ScaleMode.ScaleToFit);
                        Label(new Rect(33,row-11,23,22),sign.count().ToString(),Color.white,15);
                        pt-=x*18; m.m03=pt.x;m.m13=pt.y;GUI.matrix=saved*m;
                    }
                    float width=left>999?51:left>99?41:30;
                    GUI.DrawTexture(new Rect(-width/2-9,row-9,19,19),cast.bank);
                    Label(new Rect(-width/2+10,row-11,width,22),ShortMoney(left),Color.white,16);
                }
                GUI.matrix=saved;
            }
        }
    }
}

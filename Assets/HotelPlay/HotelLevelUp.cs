using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        int LevelReward=>Level>1?apk.money[Level-2]:0;
        int ThemeIndex=>Mathf.Clamp(Level-1,0,cast.hotelIcons.Length-1);
        bool NewVehicle=>Level>=2 && Level<=4;
        float zoneTour;
        bool themed;
        bool LevelPanelVisible=>data.pendingLevel && starTime<=0;
        Rect DoubleButton=>new(W/2+(Level>=4?5:-63),H/2+149,126,48);
        Rect GemDouble=>new(W/2-131,H/2+149,126,48);
        Rect LevelAccept=>new(W/2-68,H/2+208,136,45);

        void ThemeSurface(Renderer renderer,Material[] slots)
        {
            // Override only the matching material slot, including shared corridor-facing room walls.
            for(int i=0;i<slots.Length;i++) {
                int slot=System.Array.IndexOf(cast.hotelSurfaces,slots[i]);
                if(slot<0) continue;
                var props=new MaterialPropertyBlock();
                renderer.GetPropertyBlock(props,i);
                props.SetTexture("_MainTex",cast.hotelTextures[ThemeIndex*cast.hotelSurfaces.Length+slot]);
                renderer.SetPropertyBlock(props,i);
            }
        }
        // The lobby sofas use palette UVs. Keep wood and trim on their original swatches.
        void TintSeats()
        {
            Color upholstery=Level switch {
                3=>new Color32(141,213,111,255),
                4=>new Color32(88,160,231,255),
                5=>new Color32(206,71,244,255),
                6=>new Color32(71,202,229,255),
                7=>new Color32(239,74,153,255),
                _=>Color.clear
            };
            var lobby=levelRoot.Find("Lobby/Decor");
            if(!lobby) return;
            foreach(var r in lobby.GetComponentsInChildren<MeshRenderer>(true)) {
                if(!r.name.StartsWith("Sofa",System.StringComparison.Ordinal)) continue;
                var props=new MaterialPropertyBlock();
                r.GetPropertyBlock(props);
                props.SetColor("_HotelSeat",upholstery);
                r.SetPropertyBlock(props);
            }
        }
        void ApplyHotelDesign()
        {
            themed=true;
            TintSeats();
            foreach(var surface in levelRoot.GetComponentsInChildren<MeshRenderer>(true))
                ThemeSurface(surface,surface.sharedMaterials);
        }
        void ClaimLevel(bool doubled,bool gems=false)
        {
            if(!data.pendingLevel || doubled && (!Application.isEditor && !gems || LevelReward==0)) return;
            data.pendingLevel=false;
            levelSpot=false;revealAge=0;
            if(doubled && !gems) RecordReward("stars_popup");
            flightTokens=Level>1?apk.tokens[Level-2]*(doubled?2:1):0;
            flightCash=LevelReward*(doubled?2:1);
            flightLeft=flightCash>0?FlightDuration:0;
            data.tokens+=flightTokens;
            if(LevelReward>0) Reward(flightCash,"Level "+Level,cast.coin);
            else Save();
            ApplyHotelDesign();
            if(Level==8 && (data.wardrobe&8)==0) {
                data.wardrobe|=8;
                data.skinStep=1;
                if(flightLeft<=0)ShowSkin();
                Save();
            }
            if(CanExpand) zoneTour=1.85f;
            if(Level==3 && data.training==0) {data.training=1;Save();}
            if(Level==2 && data.fundLesson==0) {data.fundLesson=1;Save();}
        }

        const float FlightDuration=1.06f;
        int flightCash,flightTokens;
        float flightLeft;
        int DisplayTotal(int balance,int delta) {
            float left=Mathf.Clamp01(flightLeft/.57f);
            return balance-Mathf.RoundToInt(delta*left);
        }
        bool TickPayout() {
            if(flightLeft<=0 || page!=Page.Game)return false;
            flightLeft=Mathf.Max(0,flightLeft-Time.unscaledDeltaTime);
            if(flightLeft==0 && data.skinStep==1)ShowSkin();
            return true;
        }
        void DrawPayout() {
            float age=FlightDuration-flightLeft;
            if(!levelArt)levelArt=Resources.Load<Texture2D>("Ding2");
            bool winter=WinterOpen && Level>=7 && W>=348;
            for(int i=0;i<18;i++) {
                bool cash=i%2==0;
                float t=Mathf.Clamp01((age-i*.021f)/.69f);
                if(t<=0 || t>=1)continue;
                Vector2 start=new(W/2+(cash?36:-36),H/2+76);
                Vector2 goal=new(W-(cash?(winter?48:54):(winter?80:89)),28);
                var bend=new Vector2((cash?1:-1)*(46+i*2),-39+i*3)*Mathf.Sin(Mathf.PI*t);
                var at=Vector2.Lerp(start,goal,t*t)+bend;
                if(cash)GUI.DrawTexture(Center(at,31-10*t),cast.bank,ScaleMode.ScaleToFit);
                else Art(Center(at,26-6*t),levelArt,119,418,45,37);
            }
        }
        void Confetti(Vector2 origin,float age) {
            if(age>1.45f)return;
            for(int i=0;i<48;i++) {
                float t=age-(i%5)*.035f;
                if(t<=0)continue;
                var v=new Vector2(Mathf.Sin(i*2.4f)*163,-146-i%7*23);
                var at=origin+v*t+Vector2.up*(t*t*218);
                var hue=Color.HSVToRGB(Mathf.Repeat(.618f*i,1),.78f,1);
                hue.a=Mathf.Clamp01((1.45f-t)*2);
                Stroke(at,i*59+t*310,6,2.3f,hue);
            }
        }
        float revealAge;
        bool levelSpot;
        bool AdvanceLevelPanel() {
            revealAge+=Time.unscaledDeltaTime;
            if(!levelSpot && revealAge>=.85f) {
                levelSpot=true;
                if(Level==7)ObservedBreak("stars_popup");
            }
            return page==Page.Game && revealAge>=.85f;
        }
        void DrawLevelPanel()
        {
            float x=W/2,y=H/2;
            Box(new Rect(0,0,W,H),new Color(.035f,.08f,.16f,.75f),0);
            Confetti(new Vector2(x,y-154),revealAge);
            if(!levelArt)levelArt=Resources.Load<Texture2D>("Ding2");
            float enter=Mathf.Clamp01(revealAge/.34f);
            float zoom=Mathf.SmoothStep(.52f,1,enter)+.12f*Mathf.Sin(Mathf.PI*enter);
            var matrix=GUI.matrix;
            GUIUtility.ScaleAroundPivot(Vector2.one*zoom,new Vector2(x,y-142));
            if(Level==8) {
                Backdrop("Reached240",28,86,304,271);
                GUI.matrix=matrix;
                if(revealAge<.36f)return;
                float pulse=Mathf.Clamp01((revealAge-.36f)/.23f);
                GUIUtility.ScaleAroundPivot(Vector2.one*(.68f+.32f*pulse+.1f*Mathf.Sin(Mathf.PI*pulse)),new Vector2(x,y+68));
                Backdrop("Reached240",106,382,148,89);
                GUI.matrix=matrix;
                if(revealAge<.68f)return;
                if(Application.isEditor) Backdrop("Reached240",183,483,132,77);
                Backdrop("Reached240",47,483,130,77);
                Label(LevelAccept,Application.isEditor?"NO THANKS":"COLLECT",Color.white,15);
                return;
            }
            else if(Level>=2 && Level<=7)Art(new Rect(x-151,y-273,302,268),Level==2?levelArt:ScreenArt("Ding"+Level),29,87,302,268);
            else {
            for(int i=-1;i<=1;i++) {
                var pt=new Vector2(x+i*34,y-(i==0?159:145));
                GUI.DrawTexture(Center(pt,i==0?58:27),cast.star);
            }
            void Title(float offset,string caption,int size,Color color) =>
                Label(new Rect(x-136,y+offset-16,272,32),caption,color,size);
            Title(-159,Level.ToString(),20,Ink);
            Title(-114,"LEVEL UP",23,Color.white);
            Box(new Rect(x-86,y-91,172,2),Gold);
            GUI.DrawTexture(Center(new Vector2(x+25,y-90),20),cast.star);
            var silver=new Color(.78f,.85f,1);
            Title(-68,"NOW AVAILABLE",11,silver);
            void Feature(float dx,Texture2D icon,string line1,string line2) {
                GUI.DrawTexture(Center(new Vector2(x+dx,y-28),42),icon,ScaleMode.ScaleToFit);
                Label(new Rect(x+dx-32,y-4,64,17),line1,Color.white,10);
                Label(new Rect(x+dx-32,y+9,64,17),line2,Color.white,10);
            }
            if(NewVehicle) Feature(-56,Level==4?cast.luggageIcon:Level==3?cast.carpetIcon:cast.vehicle,"NEW","VEHICLE");
            Feature(NewVehicle?0:-32,cast.hotelIcons[ThemeIndex],"UPDATED","DESIGN");
            Feature(NewVehicle?56:32,cast.space,"MORE","SPACE");
            }
            GUI.matrix=matrix;
            if(revealAge<.36f)return;
            if(LevelReward==0) {
                Box(LevelAccept,Lime);
                Label(LevelAccept,"CONTINUE",Ink,14);
                return;
            }
            Label(new Rect(x-100,y+24,200,28),"REWARD",Gold,21);
            Art(new Rect(x-61,y+58,45,37),levelArt,119,418,45,37);
            GUI.DrawTexture(Center(new Vector2(x+36,y+77),41),cast.bank);
            Label(new Rect(x-66,y+84,56,24),apk.tokens[Level-2].ToString(),Color.white,19);
            Label(new Rect(x+1,y+84,74,24),ShortMoney(LevelReward),Color.white,19);
            if(revealAge<.68f)return;
            if(Level>=4) {
                Label(new Rect(x-135,y+122,130,23),"REWARD X2",Color.white,14);
                Button(GemDouble,"30",Sky,16);
                GUI.DrawTexture(Center(GemDouble.center-Vector2.right*29,26),cast.gem);
            }
            if(Application.isEditor) {
                Label(new Rect(DoubleButton.x,y+122,126,23),"REWARD X2",Color.white,16);
                Art(DoubleButton,levelArt,117,509,126,48);
            }
            Label(LevelAccept,Application.isEditor?"NO THANKS":"COLLECT",Color.white,15);
        }
    }
}

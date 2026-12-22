using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // The first prompt was between 189 and 192 stars, before the last bus delivery.
        bool CompassReady=>data.compassSeen || data.stars>=192 || data.routeStep>=5;
        Rect Compass=>Center(new Vector2(W-27,NavY-244),38);
        bool CompassIntro=>CompassReady && !data.compassSeen && !data.pendingLevel &&
            designRoom==null && page==Page.Game && starTime<=0;
        bool tracking;
        float magnetTime,magnetFlight;
        void PreviewUpgrade() {
            float best=float.PositiveInfinity;
            foreach(var sign in signs) {
                if(sign.level!=0 || sign.due==null || Near(player.Position,sign.at,1.2f))continue;
                float score=Vector2.Distance(player.Position,sign.at)+(sign.due()>money?100:0);
                if(score>=best)continue;
                best=score;
                hireTarget=sign.at;
            }
            if(float.IsPositiveInfinity(best)){breakAfterTour=false;return;}
            hireTour=1.85f;
        }
        void DrawCompass() {
            if(!CompassReady || data.pendingLevel || designRoom!=null || page!=Page.Game)return;
            if(CompassIntro) {
                Box(new Rect(0,0,W,H),new Color(.04f,.02f,.12f,.72f),0);
                Backdrop("Compass192",26,89,308,253);
            }
            Art(Center(Compass.center,33),ScreenArt("Gate8"),316,416,33,33);
            if(CompassIntro) {
                var p=Compass.center+new Vector2(-32,29);
                p+=new Vector2(-4,4)*Mathf.Sin(5*Time.unscaledTime);
                Art(Center(p,78),ScreenArt("Compass192"),262,467,78,78);
            }
        }
        void DrawOffline() {
            Backdrop("Resume182",28,161,304,405);
            var c=new Vector2(W/2,H/2);
            var violet=new Color32(95,42,190,255);
            string elapsed=offlineElapsed>=3600?offlineElapsed/3600+"h "+offlineElapsed%3600/60+"m":
                offlineElapsed/60+"m "+offlineElapsed%60+"s";
            void Replace(float dx,float dy,float w,float h,Color bg,string s,int font) {
                var r=new Rect(c.x+dx,c.y+dy,w,h);
                Box(r,bg,0);
                Label(r,s,Color.white,font);
            }
            Replace(-132,-150,264,38,violet,"Your hotel kept operating for "+elapsed+" and\nearned revenue while you were offline!",12);
            Replace(-8,-57,56,27,new Color32(45,49,39,255),ShortMoney(offlineAmount),19);
            var bar=new Rect(c.x-100,c.y-25,192,15);
            Box(bar,Ink,6);
            Box(new Rect(bar.x,bar.y,bar.width*offlineElapsed/7200f,15),Lime,6);
            Label(bar,elapsed,Color.white,11);
            Button(new Rect(c.x+6,c.y+85,126,32),"UNAVAILABLE",Ink,11);
        }
        void DrawMagnet() {
            float age=Time.unscaledTime-magnetTime;
            var c=new Vector2(W/2,H/2);
            var image=ScreenArt("Magnet");
            float t=magnetFlight>0?Mathf.Clamp01((Time.unscaledTime-magnetFlight)/1.25f):0;
            if(magnetFlight==0) {
                Box(new Rect(0,0,W,H),new Color(.08f,.01f,.17f,.83f),0);
                Art(new Rect(c.x-150,c.y-271,300,73),image,30,89,300,73);
                if(Perk("Magnet")>.79f) {
                    var desc=new Rect(c.x-159,c.y-228,318,29);
                    Box(desc,Ink);
                    Label(desc,"Increases the cash collection radius by "+Mathf.RoundToInt(100*Perk("Magnet"))+"%",Color.white,12);
                }
                for(int i=0;i<64;i++){
                    float f=Mathf.Repeat(i*.723f+age*(.18f+.04f*(i%6)),1);
                    Stroke(new Vector2(W*Mathf.Repeat(i*.618f,1)+11*Mathf.Sin(i+age*3),H*f),i+age*142,7,3,
                        Color.HSVToRGB(Mathf.Repeat(i*.37f,1),.68f,1));
                }
                if(age>.55f)Label(new Rect(0,c.y+203,W,45),"TAP TO CLAIM",Color.white,21);
            } else {
                c=Vector2.Lerp(c,ProjectPoint(player.Position,2.25f),Mathf.SmoothStep(0,1,t*2));
                var at=ProjectPoint(player.Position,0);
                Dot(at,154*t,new Color(1,1,1,1-t));
            }
            float size=(magnetFlight>0?74-42*t:100+7*Mathf.Sin(4*age))*Mathf.Clamp01(age*3);
            if(magnetFlight>0)Art(Center(c,size),ScreenArt("MagnetClaim"),150,267,61,62);
            else Art(Center(c,size),image,131,289,98,98);
        }
    }
}

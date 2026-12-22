using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        // PlayerData and the achievement configs use managed references in the recovered DLL.
        // Recovery/ExtractHotelRewards.py exports the relevant fields without invoking those methods.
        [System.Serializable] sealed class Stage { public string stat; public int price,gain; }
        [System.Serializable] sealed class Quest { public string source,counter; public int goal,tokens; }
        [System.Serializable] sealed class Rewards { public Stage[] stages; public Quest[] quests; }
        Rewards rewards;
        Stage UpgradeStage => data.stage<rewards.stages.Length ? rewards.stages[data.stage]:null;

        void AwardQuests()
        {
            int renovations=0;
            foreach(var r in rooms) renovations+=r.data.tier;
            int earned=0;
            foreach(var q in rewards.quests) {
                int count=q.counter switch {
                    "guests"=>served, "clean"=>data.cleaned, "rooms"=>opened-1,
                    "renovate"=>renovations, "cleaner"=>first.hired?1:0,
                    "training"=>first.save.rank-1, "supplier"=>supplier.save.rank-1,
                    "finish"=>data.finished?1:0, _=>0
                };
                if(count<q.goal || data.claimed.Contains(q.source)) continue;
                data.claimed.Add(q.source);
                earned+=q.tokens;
            }
            if(earned==0) return;
            data.tokens+=earned;
            toast=(toastTime>0?toast+"  ":"")+"+"+earned+" jeton";
            toastTime=1.75f;
        }

        void UpgradePlayer()
        {
            if(!data.bronze) {
                data.bronze=true;data.training=3;page=Page.Bronze;Save();return;
            }
            var step=UpgradeStage;
            if(step==null) return;
            if(data.tokens<step.price) {toast="Yeterli jeton yok";toastTime=1.3f;return;}
            data.tokens-=step.price;
            data.stage++;
            if(step.stat=="Speed") speedLevel+=step.gain;
            else if(step.stat=="Income") data.income+=step.gain;
            if(step.stat=="Magnet") {
                magnetTime=Time.unscaledTime;
                page=Page.Magnet;
            }
            toast=step.stat+" +"+step.gain;
            toastTime=1.5f;
            sounds.PlayOneShot(cast.unlock,.55f);
            Save();
        }
    }
}
namespace HotelPlay {
    public sealed partial class HotelOne {
        Texture2D skillArt,statArt,skinsArt,firstArt,learnArt,stepArt;
        bool previewFemale;
        int inspectStep;
        bool CharacterPanel=>page==Page.Abilities || page==Page.Stats || page==Page.Skins ||
            page==Page.Bronze || page==Page.LearnPlayer;
        void CharacterInput(Vector2 p,bool clicked,bool esc) {
            if(esc) {if(data.training==1)data.training=2;page=Page.Game;Save();return;}
            if(page==Page.LearnPlayer) {
                if(clicked){data.training=2;page=Page.Abilities;}
                return;
            }
            if(page==Page.Bronze) {if(clicked)page=Page.Game;return;}
            if(page==Page.Stats) {if(clicked) page=Page.Abilities;return;}
            if(clicked && p.y>=H-69) {
                int tab=Mathf.Clamp((int)(p.x*5/W),0,4);
                if(tab==2)page=Page.Game;
                else if(tab==1)page=Page.Map;
                else if(tab==3)page=Page.Abilities;
                else if(TabLocked(tab))ExplainLock(tab);
                else if(tab==4)page=Page.Weekly;
                else if(tab==0)page=Page.Guests;
                return;
            }
            p.x-=W/2-180;
            p.y=p.y*720/H;
            if(clicked && p.y>=563) {
                page=p.x<180?Page.Skins:Page.Abilities;
                previewFemale=data.female;return;
            }
            if(page==Page.Skins) {
                if(!clicked)return;
                if((data.wardrobe&8)!=0 && new Rect(183,241,158,82).Contains(p)) {
                    Wear(true);return;
                }
                if(p.y<80 && p.x<65)page=Page.Stats;
                if(p.y>=236 && p.y<335 && p.x<176)previewFemale=p.x>97;
                if(p.x>180 && Mathf.Abs(p.y-181)<30 && (previewFemale!=data.female || data.sleepy)) {
                    data.female=previewFemale;
                    Wear(false);
                }
                return;
            }
            if(!clicked)return;
            if(Center(new Vector2(37,480),44).Contains(p))page=Page.Stats;
            else if(new Rect(188,493,148,63).Contains(p))UpgradePlayer();
        }
        void DrawCharacter(Color dim) {
            if(page==Page.LearnPlayer || page==Page.Bronze) {
                Box(new Rect(0,0,W,H),dim,0);
                if(page==Page.Bronze) {
                    if(!firstArt)firstArt=Resources.Load<Texture2D>("Player2");
                    Art(CardArea(330,515),firstArt,15,88,330,515);
                } else {
                    if(!learnArt)learnArt=Resources.Load<Texture2D>("Lv3");
                    Art(new Rect(W/2-156,H/2-160,312,255),learnArt,24,201,312,255);
                    Art(new Rect(W*.7f-23,H-124,77,116),learnArt,230,556,77,116);
                }
                return;
            }
            if(!skillArt)skillArt=Resources.Load<Texture2D>("Skills");
            if(!stepArt)stepArt=Resources.Load<Texture2D>("Skill3");
            var old=GUI.matrix;
            GUI.matrix=old*Matrix4x4.TRS(new Vector3(W/2-180,0,0),Quaternion.identity,new Vector3(1,H/720,1));
            Box(new Rect(180-W/2,0,W,720),new Color(.06f,.45f,.87f),0);
            if(page==Page.Skins) {
                if(!skinsArt) skinsArt=Resources.Load<Texture2D>("Skin2");
                Art(new Rect(0,0,360,620),skinsArt,0,0,360,620);
                if(!previewFemale) {
                    var male=Resources.Load<Texture2D>("Skins");
                    Art(new Rect(46,24,132,187),male,46,24,132,187);
                    Art(new Rect(19,238,162,93),male,19,238,162,93);
                }
                Button(new Rect(184,158,135,47),!data.sleepy && previewFemale==data.female?"SELECTED":"SELECT",MobileGreen);
                if((data.wardrobe&8)!=0) {
                    Button(new Rect(183,241,158,82),data.sleepy?"SLEEPY GUY\nSELECTED":"SLEEPY GUY\nTRY ON",data.sleepy?Ink:Purple,12);
                    Art(new Rect(186,261,38,38),ScreenArt("Reached240"),158,262,46,46);
                }
            } else {
                var blue=new Color(.08f,.38f,.8f);
                var cyan=new Color(.24f,.9f,1f);
                Box(new Rect(0,0,360,460),blue,0);
                Box(new Rect(172,0,16,454),Ink,0);
                int current=data.stage+(data.bronze?2:1);
                for(int offset=-1;offset<=6;offset++) {
                    int lv=current+offset;
                    if(lv<1 || lv>apk.steps.Length+2)continue;
                    float y=367-66*offset;
                    bool active=lv==current;
                    Color color=active?Gold:cyan;
                    Label(new Rect(64,y-16,78,32),"lvl "+lv,color,active?22:18);
                    string stat=lv==1?"Start":lv==2?"ItemsInHands":apk.steps[lv-3].stat;
                    bool big=stat=="ItemsInHands" || stat=="Magnet";
                    if(big) {
                        Art(Center(new Vector2(180,y),74),stat=="Magnet"?stepArt:skillArt,
                            stat=="Magnet"?141:142,stat=="Magnet"?54:340,77,77);
                    } else {
                        Dot(new Vector2(180,y),48,active?Gold:Ink);
                        if(stat=="Speed" || stat=="Income")
                            Art(Center(new Vector2(180,y),36),skillArt,162,stat=="Speed"?218:281,36,36);
                        else GUI.DrawTexture(Center(new Vector2(180,y),27),cast.star);
                    }
                    int count=0;
                    for(int i=0;i<lv-2;i++)if(apk.steps[i].stat==stat)count+=apk.steps[i].gain;
                    string desc=stat switch {
                        "Start"=>"", "Speed"=>"+"+count+"%\nMovement speed","Income"=>"+"+count+"%\nHotel income",
                        "TipsIncome"=>"+"+(count==1?23:count==2?50:100)+"%\nTips income","ItemsInHands"=>(4+count)+"\nCarrying capacity","Magnet"=>"+"+(count==1?78:count==3?250:count*75)+"%\nCash collection radius",_=>stat+" +"+count
                    };
                    Label(new Rect(219,y-29,136,58),desc,color,12);
                }
                Art(new Rect(0,454,360,167),skillArt,0,454,360,167);
                Color card=new Color(.72f,1,.96f);
                Box(new Rect(75,461,225,38),card,0);
                Label(new Rect(75,461,225,38),"LEVEL "+current,Ink,22);
                int price=data.bronze?UpgradeStage?.price??0:0;
                Box(new Rect(76,504,102,45),card,0);
                Label(new Rect(76,504,102,45),!data.bronze?"FREE":UpgradeStage==null?"MAX":data.tokens+"/"+price,
                    data.tokens>=price?Ink:Red,18);
                if(data.bronze && UpgradeStage==null)Button(new Rect(193,503,138,50),"MAX",Ink);
            }
            GUI.matrix=old;
            Bottom(false);
            if(page==Page.Stats) {
                if(!statArt)statArt=Resources.Load<Texture2D>("Stats");
                Box(new Rect(0,0,W,H),dim,0);
                Art(CardArea(302,492),statArt,29,115,302,492);
                int[] values={data.income,0,speedLevel,(int)(100*Perk("TipsIncome")),0,0,0,(int)Perk("CleaningRadius"),(int)(100*Perk("CleaningSpeed"))};
                for(int i=0;i<values.Length;i++) {
                    var r=new Rect(W/2+57,H/2-158+38*i,47,23);
                    Box(r,Purple,1);Label(r,values[i]+(i==7?"":"%"),Lime,13);
                }
            }
        }
    }
}

using UnityEngine;

namespace HotelPlay
{
    public sealed partial class HotelOne
    {
        static readonly string[] Jobs={"Yatak","Perde","Komodin"};

        void ConfigureInterior(Room room)
        {
            var chosen=ApplyStyle(room,room.data.tier,room.data.style);
            // Each style owns the anchors and the reversible IsDirty clips.
            foreach(var zone in chosen.GetComponentsInChildren<CleaningZone>(true)) {
                var motion=(Animator)RoomField(zone,"animator");
                int job=zone.name=="BedCleaningZone"?0:zone.transform.parent.name.StartsWith("Curtain")?1:2;
                var trigger=(CapsuleCollider)RoomField(zone,"triggerZone");
                room.points[job]=Flat(trigger.transform.TransformPoint(trigger.center));
                room.radius[job]=trigger.radius*Mathf.Abs(trigger.transform.lossyScale.x)+actorRadius;
                room.facing[job]=Flat(((Transform)RoomField(zone,"targetPoint")).position);
                room.indicators[job]=((Transform)RoomField(zone,"clearIndicatorRoot")).position;
                room.duration[job]=(float)RoomField(zone,"timeToActivate");
                room.delay[job]=(float)RoomField(zone,"delay");
                room.fixtures[job]=motion;
                motion.enabled=true;
            }
            var along=room.inward==Vector2.down?Vector2.right:Vector2.up;
            room.sleepSpot=room.shade.transform.Find("SleepVfxRoot").position;
            room.tipPoint=room.center+along*1.05f;
        }

        void SetState(Room room,Status state)
        {
            room.state=state;
            bool live=state!=Status.Locked;
            room.root.gameObject.SetActive(live);
            room.locked.SetActive(!live);
            room.shade.SetActive(state==Status.Sleeping);
            room.sign.SetActive(state==Status.Dirty);
            if(state==Status.Arriving) room.data.dirt=7;
            if(state==Status.Ready) room.data.dirt=0;
            ShowDirt(room);
        }

        void ShowDirt(Room r)
        {
            int mask=r.state==Status.Dirty?r.data.dirt:0;
            for(int i=0;i<3;i++) {
                var motion=r.fixtures[i];
                if(motion && motion.isActiveAndEnabled)
                    motion.SetBool("IsDirty",(mask&(1<<i))!=0);
            }
        }

        void Checkout(Room r)
        {
            r.data.dirt=7;

            r.tips.Set(r.tips.value+Mathf.RoundToInt(apk.tips[r.tierAtCheckIn]*(1+Perk("TipsIncome"))*HallTips(r)));
            SetState(r,Status.Dirty);
            if(!data.tutorial) {tour=r;intro=1.15f;}
            Save();
        }

        void Clean(Room r,int job)
        {
            if (r.state!=Status.Dirty || (r.data.dirt & (1<<job))==0) return;
            r.data.dirt &= ~(1<<job);
            ShowDirt(r);
            sounds.PlayOneShot(cast.finish,.43f);
            if(r.data.dirt==0) {
                data.cleaned++;
                OnTidyHall(r);
                SetState(r,Status.Ready);
                if(!data.tutorial) {
                    data.tutorial=true;
                    // The APK unlock prompt stays in the room until the player walks out.
                    tour=null;intro=0;
                    while(line.Count<3) Enqueue(Entrance+Vector2.up*line.Count*queueSpacing);
                    RefreshProgress();
                }
            }
            Save();
        }
    }
}

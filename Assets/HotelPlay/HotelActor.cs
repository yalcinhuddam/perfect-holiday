using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HotelPlay
{
    sealed class HotelActor : MonoBehaviour
    {
        internal enum Role { Guest, Supplier, Cleaner, Clerk, Player }
        internal Renderer contact;
        Role role;
        PlayableGraph graph;
        AnimatorControllerPlayable body;
        AnimationMixerPlayable mixer;
        Transform rig;
        static readonly int Speed=Animator.StringToHash("Speed"), Boxes=Animator.StringToHash("HasBoxes");
        float pace;
        bool hasBoxes, urgent;
        BeachStride stride;
        public Vector2 Position { get; private set; }
        public void ChangeUniform(HotelCast cast,GameObject skin)
        {
            if(graph.IsValid())graph.Destroy();
            if(rig) {rig.gameObject.SetActive(false);Destroy(rig.gameObject);}
            Setup(cast,skin,true,Position,matchStride:stride!=null);
        }
        public void Setup(HotelCast cast, GameObject model, bool manager, Vector2 point,Role job=Role.Guest, bool matchStride=false)
        {
            Position = point;
            transform.position = HotelOne.World(point);
            rig = Instantiate(model, transform).transform;
            rig.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            var animator = rig.GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            role=manager?Role.Player:job;
            var controller=role switch {
                Role.Player=>cast.playerMotion,Role.Supplier=>cast.supplierMotion,
                Role.Cleaner=>cast.cleanerMotion,Role.Clerk=>cast.deskMotion,_=>cast.guestMotion
            };
            graph=PlayableGraph.Create(name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            body=AnimatorControllerPlayable.Create(graph,controller);
            if(role!=Role.Clerk)body.SetFloat(Speed,0);
            var output=AnimationPlayableOutput.Create(graph,"Body",animator);
            if(manager) {
                // The player controller owns locomotion and carrying. Borrow only the
                // task clips from the room cleaner and the concierge.
                mixer=AnimationMixerPlayable.Create(graph,3);
                graph.Connect(body,0,mixer,0);
                var clean=AnimationClipPlayable.Create(graph,cast.clean);
                clean.SetSpeed(4);
                graph.Connect(clean,0,mixer,1);
                graph.Connect(AnimationClipPlayable.Create(graph,cast.typing),0,mixer,2);
                mixer.SetInputWeight(0,1);
                body.SetBool(Boxes,hasBoxes);
                output.SetSourcePlayable(mixer);
            } else output.SetSourcePlayable(body);
            stride=matchStride && role!=Role.Clerk ? new BeachStride(graph,output,cast,role) : null;
            graph.Play();
        }
        public void Carry(bool value) {
            if(hasBoxes==value)return;
            hasBoxes=value;
            body.SetBool(Boxes,value);
        }
        public void Toilet(bool need,bool seated) {
            urgent=need&&!seated;
            if(seated)stride?.Stop();
            contact.enabled=!seated;
            body.SetBool("WantToilet",need);
            body.SetBool("SittingInToilet",seated);
        }
        public void NextGuest(bool next)=>body.SetBool("IsNext",next);

        public void Move(Vector2 p, Vector2 look, bool cleaning=false,bool desk=false)
        {
            float dt=Time.deltaTime;
            float travel=Vector2.Distance(p,Position);
            Position=p;
            transform.position=HotelOne.World(p);
            if(look.sqrMagnitude>.001f)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(HotelOne.World(look)),
                    1-Mathf.Exp(-(role==Role.Player?10:16)*dt));
            if(role==Role.Clerk)return;
            float blend=1-Mathf.Exp(-19*dt);
            if(stride!=null) {
                stride.Move(travel,dt,hasBoxes||urgent);
                if(travel>.001f)cleaning=desk=false;
            } else {
                float normalized=dt>0 && travel<1.5f?Mathf.Clamp01(travel/(dt*(role==Role.Player?6.5f:5.3f))):0;
                pace=Mathf.Lerp(pace,normalized,blend);
                body.SetFloat(Speed,pace<.012f?0:pace);
            }
            if(role==Role.Cleaner)body.SetBool("IsCleaning",cleaning);
            if(role!=Role.Player)return;
            int slot=cleaning?1:desk?2:0;
            for(int i=0;i<3;i++)
                mixer.SetInputWeight(i,Mathf.Lerp(mixer.GetInputWeight(i),slot==i?1:0,blend));
        }

        public void Place(Vector2 point,Vector2 look)
        {
            Position=point;
            stride?.Stop();
            Move(point,look);
        }

        public void Sleep(Transform point)
        {
            stride?.Stop();
            contact.enabled=false;
            // SleepingClip already translates and tilts the hips into bed. Its
            // reference frame is CustomerToBedPoint, not the cleaning trigger.
            Position=new Vector2(point.position.x,point.position.z);
            transform.SetPositionAndRotation(point.position,point.rotation);
            pace=0;
            body.SetFloat(Speed,0);
            body.SetBool("IsSleeping",true);
        }

        public void Wake(Vector2 point)
        {
            contact.enabled=true;
            body.SetBool("IsSleeping",false);
            Position=point;
            transform.position=HotelOne.World(point);
        }
        void LateUpdate()=>stride?.EndFrame();
        void OnDestroy() { if(graph.IsValid()) graph.Destroy(); }
    }
}

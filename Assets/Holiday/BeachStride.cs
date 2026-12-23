using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace HotelPlay
{
    // Sunny Beach moves actors in world space. Advance clip phase by the
    // distance the actor actually travelled after movement and collision limits.
    sealed class BeachStride
    {
        // Forward travel per two steps, measured from planted feet at PlayerScale.
        const float WalkCycle = 1.88f, BriskCycle = 2.46f, CleanerCycle = 1.68f;
        readonly AnimationMixerPlayable output, feet;
        readonly AnimationLayerMixerPlayable layers;
        readonly AnimationClipPlayable walk, brisk, pose;
        readonly double walkDuration, briskDuration, poseDuration;
        readonly bool cleaner;
        double phase;
        float weight, briskWeight, poseWeight;
        int lastMove;

        static AnimationClip Find(RuntimeAnimatorController controller, string name)
        {
            foreach (var clip in controller.animationClips)
                if (clip.name == name) return clip;
            throw new System.InvalidOperationException("Missing motion " + name);
        }

        static AnimationClipPlayable Motion(PlayableGraph graph, AnimationClip clip)
        {
            var motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetSpeed(0);
            return motion;
        }

        // Our imported locomotion clips include one extra sample after the
        // loop boundary. Playing it twice makes the planted foot jump back.
        static double CycleDuration(AnimationClipPlayable motion)
        {
            var clip = motion.GetAnimationClip();
            return clip.length - 1.0 / clip.frameRate;
        }

        internal BeachStride(PlayableGraph graph, AnimationPlayableOutput target, HotelCast cast, HotelActor.Role role)
        {
            cleaner = role == HotelActor.Role.Cleaner;
            walk = Motion(graph, cleaner ? Find(cast.cleanerMotion, "CatWalk") :
                Find(cast.guestMotion, "MainCharacterMaleWalking"));
            walkDuration = CycleDuration(walk);
            feet = AnimationMixerPlayable.Create(graph, cleaner ? 1 : 2);
            feet.ConnectInput(0, walk, 0, 1);
            output = AnimationMixerPlayable.Create(graph, 2);
            var controller = target.GetSourcePlayable();
            target.SetSourcePlayable(Playable.Null);
            output.ConnectInput(0, controller, 0, 1);
            if (cleaner) output.ConnectInput(1, feet, 0, 0);
            else {
                // The brisk clip extends the same walking steps, so their contact
                // phases align and the feet stay in sync through speed changes.
                brisk = Motion(graph, Resources.Load<AnimationClip>("BeachWalk"));
                feet.ConnectInput(1, brisk, 0, 0);
                // Keep the hands on the load and retain the guest's urgent pose,
                // without letting either clip's short steps drive the legs.
                pose = Motion(graph, role == HotelActor.Role.Player || role == HotelActor.Role.Supplier ?
                    Find(cast.playerMotion, "WalkingWithBox") : Find(cast.guestMotion, "WalkingPee"));
                briskDuration = CycleDuration(brisk);
                poseDuration = CycleDuration(pose);
                layers = AnimationLayerMixerPlayable.Create(graph, 2);
                layers.ConnectInput(0, feet, 0, 1);
                layers.ConnectInput(1, pose, 0, 0);
                var upper = new AvatarMask();
                upper.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
                upper.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
                upper.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
                upper.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
                upper.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);
                layers.SetLayerMaskFromAvatarMask(1, upper);
                Object.Destroy(upper);
                output.ConnectInput(1, layers, 0, 0);
            }
            target.SetSourcePlayable(output);
        }

        internal void Move(float distance, float dt, bool specialPose)
        {
            lastMove = Time.frameCount;
            float speed = dt > 0 ? distance / dt : 0;
            // Ignore discontinuous placement changes.
            if (speed < .02f || distance > 1.5f) { Fade(dt); return; }
            float mix = cleaner ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.2f, 3.5f, speed));
            if (weight == 0) { briskWeight = mix; poseWeight = specialPose ? 1 : 0; }
            briskWeight = Mathf.MoveTowards(briskWeight, mix, dt * 8);
            float length = cleaner ? CleanerCycle : Mathf.Lerp(WalkCycle, BriskCycle, briskWeight);
            float amplitude = Mathf.Min(1, speed / .85f);
            phase = (phase + distance / (double)(length * amplitude)) % 2;
            // Imported loops can have slightly different first and last keys.
            if (System.Math.Abs(phase - System.Math.Round(phase)) < .00001)
                phase = System.Math.Round(phase) % 2;
            walk.SetTime((phase % 1) * walkDuration);
            if (!cleaner) {
                brisk.SetTime((phase % 1) * briskDuration);
                feet.SetInputWeight(0, 1 - briskWeight);
                feet.SetInputWeight(1, briskWeight);
                poseWeight = Mathf.MoveTowards(poseWeight, specialPose ? 1 : 0, dt * 9);
                layers.SetInputWeight(1, poseWeight);
                if (poseWeight > 0) pose.SetTime(phase * .5 * poseDuration);
            }
            Blend(Mathf.MoveTowards(weight, amplitude, dt * 14));
        }

        void Blend(float value)
        {
            weight = value;
            output.SetInputWeight(0, 1 - value);
            output.SetInputWeight(1, value);
        }

        // Camera tours and modal screens can omit Move entirely.
        internal void EndFrame()
        {
            if (lastMove != Time.frameCount && weight > 0) Fade(Time.deltaTime);
        }

        void Fade(float dt) => Blend(Mathf.MoveTowards(weight, 0, dt * 14));
        internal void Stop()
        {
            phase = 0;
            Blend(0);
        }
    }
}

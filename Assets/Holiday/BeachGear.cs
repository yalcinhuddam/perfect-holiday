using UnityEngine;

namespace HotelPlay
{
    // Keep the guest controller in charge. Layer a grip on the carrying
    // arm or both arms while the prop is present. Release the arm for sleep and bathroom clips.
    [DisallowMultipleComponent]
    public sealed class BeachGear : MonoBehaviour
    {
        public Renderer carried;
        public Transform[] arm;
        public Quaternion[] grip;
        Quaternion[] animated;
        void Awake() => animated = new Quaternion[arm.Length];
        float weight = 1;
        bool posed, holding = true;

        public void Show(bool visible)
        {
            holding=visible;
            if (!holding) carried.enabled=false;
        }

        void Update() => Restore();
        void OnDisable() => Restore();

        void Restore()
        {
            if (!posed) return;
            for (int i=0; i<arm.Length; i++) arm[i].localRotation=animated[i];
            posed=false;
        }

        void LateUpdate()
        {
            weight=Mathf.MoveTowards(weight,holding ? 1 : 0,Time.deltaTime*7);
            if (holding && weight>=.9f) carried.enabled=true;
            if (weight==0) return;
            for (int i=0; i<arm.Length; i++) {
                animated[i]=arm[i].localRotation;
                arm[i].localRotation=Quaternion.Slerp(animated[i],grip[i],weight*(i%4<2 ? .89f : .97f));
            }
            posed=true;
        }
    }
}

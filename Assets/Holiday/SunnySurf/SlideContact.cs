using UnityEngine;

namespace HotelPlay
{
    // The resort slides are longer than the shoes used to author the shared run cycle.
    // Only correct penetration. The animator still controls the stride and heel lift.
    [DisallowMultipleComponent]
    public sealed class SlideContact : MonoBehaviour
    {
        [System.Serializable]
        public struct Sole
        {
            public Transform ankle;
            public Vector3[] edge;
            Vector3 original;
            bool adjusted;

            public void Restore()
            {
                if (!adjusted) return;
                ankle.localPosition = original;
                adjusted = false;
            }

            public void Place(float floor)
            {
                if (!ankle || edge == null) return;
                Matrix4x4 m = ankle.localToWorldMatrix;
                float low = floor;
                foreach (var p in edge)
                    low = Mathf.Min(low, m.m10*p.x + m.m11*p.y + m.m12*p.z + m.m13);
                if (low >= floor) return;
                original = ankle.localPosition;
                adjusted = true;
                ankle.position += Vector3.up * (floor - low);
            }
        }

        public Sole left, right;
        [System.NonSerialized] internal System.Func<Vector3,float> surfaceHeight;

        void Update() { left.Restore(); right.Restore(); }
        void OnDisable() { left.Restore(); right.Restore(); }
        void LateUpdate()
        {
            // Allow for the small gap between samples on the rounded sole.
            float floor = transform.position.y + 0.00025f * transform.lossyScale.y;
            if (surfaceHeight == null) {
                left.Place(floor);
                right.Place(floor);
                return;
            }
            left.Place(floor + surfaceHeight(left.ankle.position));
            right.Place(floor + surfaceHeight(right.ankle.position));
        }
    }
}

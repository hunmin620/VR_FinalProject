using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>책상 아래 대피 공간. 머리 위치가 이 박스 안에 있으면 대피한 것으로 판정.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ShelterZone : MonoBehaviour
    {
        BoxCollider box;

        void Awake()
        {
            box = GetComponent<BoxCollider>();
            box.isTrigger = true;
        }

        public bool Contains(Vector3 worldPoint)
        {
            if (box == null) box = GetComponent<BoxCollider>();
            Vector3 local = transform.InverseTransformPoint(worldPoint) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        void OnDrawGizmos()
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.25f);
            Gizmos.DrawCube(b.center, b.size);
            Gizmos.color = new Color(0.2f, 0.9f, 0.3f, 0.9f);
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}

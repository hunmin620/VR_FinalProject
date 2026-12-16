using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>
    /// 지진 중 넘어지거나 떨어지는 물체(책장, 천장 조명 등).
    /// 진동 시작 후 releaseDelay초가 지나면 물리가 켜지고, 바닥에 부딪힐 때 충격음과 먼지를 낸다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FallingHazard : MonoBehaviour
    {
        [Tooltip("진동 시작 후 몇 초 뒤에 떨어질지")] public float releaseDelay = 1.5f;
        [Tooltip("떨어질 때 가하는 힘(월드 방향, 충격량)")] public Vector3 pushImpulse = Vector3.zero;
        [Tooltip("떨어질 때 가하는 회전력(월드 축, 충격량)")] public Vector3 torqueImpulse = Vector3.zero;

        [Header("충돌 연출")]
        public AudioClip impactClip;
        [Range(0f, 1f)] public float impactVolume = 1f;
        public GameObject dustPrefab;
        public float minImpactSpeed = 1.2f;
        public int maxImpacts = 2;

        Rigidbody rb;
        bool isReleased;
        int impacts;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
        }

        public void Release()
        {
            if (isReleased) return;
            isReleased = true;
            // 흔들리는 부모 아래에 있으면 물리가 어긋나므로 떨어지는 순간 분리
            transform.SetParent(null, true);
            rb.isKinematic = false;
            rb.WakeUp();
            if (pushImpulse != Vector3.zero) rb.AddForce(pushImpulse, ForceMode.Impulse);
            if (torqueImpulse != Vector3.zero) rb.AddTorque(torqueImpulse, ForceMode.Impulse);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (!isReleased || impacts >= maxImpacts) return;
            if (collision.relativeVelocity.magnitude < minImpactSpeed) return;
            impacts++;

            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            if (impactClip != null) AudioSource.PlayClipAtPoint(impactClip, point, impactVolume);
            if (dustPrefab != null)
            {
                var dust = Instantiate(dustPrefab, point, Quaternion.identity);
                Destroy(dust, 6f);
            }
        }
    }
}

using System.Collections;
using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>
    /// 지진 뒤 뒤틀려 열리지 않는 출입문. 진동이 끝난 뒤(Arm 이후) 플레이어가 문 앞에 오면
    /// 손잡이를 덜컹거리는 연출을 하고 시나리오에 실패를 알린다.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class JammedDoor : MonoBehaviour
    {
        [Tooltip("플레이어 머리(CenterEyeAnchor). 태그가 Player인 콜라이더도 인식")]
        public Transform head;
        [Tooltip("덜컹거릴 문 모델 (비워두면 연출 없이 소리만)")]
        public Transform doorVisual;
        public AudioSource rattleAudio;
        [Tooltip("문을 열려고 시도하는 연출 시간(초)")]
        public float rattleDuration = 1.4f;
        [Tooltip("덜컹거림 최대 각도(도)")]
        public float rattleAngle = 1.2f;

        EarthquakeScenario scenario;
        bool triggered;

        void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        public void Arm(EarthquakeScenario owner) => scenario = owner;

        void OnTriggerEnter(Collider other) => TryTrigger(other);
        void OnTriggerStay(Collider other) => TryTrigger(other);

        void TryTrigger(Collider other)
        {
            if (scenario == null || triggered) return;
            bool isPlayer = other.CompareTag("Player") || (head != null && other.transform == head);
            if (!isPlayer) return;
            triggered = true;
            StartCoroutine(RattleThenFail());
        }

        IEnumerator RattleThenFail()
        {
            if (rattleAudio != null) rattleAudio.Play();
            if (doorVisual != null)
            {
                Quaternion baseRot = doorVisual.localRotation;
                for (float t = 0f; t < rattleDuration; t += Time.deltaTime)
                {
                    float a = Mathf.Sin(t * 45f) * rattleAngle * (1f - t / rattleDuration);
                    doorVisual.localRotation = baseRot * Quaternion.Euler(0f, a, 0f);
                    yield return null;
                }
                doorVisual.localRotation = baseRot;
            }
            else
            {
                yield return new WaitForSeconds(rattleDuration);
            }
            scenario.OnDoorJammed();
        }
    }
}

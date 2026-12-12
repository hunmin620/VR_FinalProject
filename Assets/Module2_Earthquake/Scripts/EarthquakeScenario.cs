using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>
    /// 모듈 2: 실내 지진 발생 시 낙하물 방호 및 2차 피해 차단.
    /// 경보 → 진동(기본 5초)과 낙하물 → 책상 아래 웅크림 판정 → 진동 종료 후 출입문이 뒤틀려 열리지 않아 실패.
    /// </summary>
    public class EarthquakeScenario : MonoBehaviour
    {
        public enum Phase { Waiting, Shaking, Aftermath, Finished }

        [Header("플레이어")]
        [Tooltip("플레이어 머리(CenterEyeAnchor)")]
        public Transform head;
        [Tooltip("바닥 높이 기준. 비워두면 월드 y=0을 바닥으로 사용")]
        public Transform floorReference;
        [Tooltip("머리 높이가 이 값(m)보다 낮으면 웅크린 것으로 판정")]
        public float crouchHeight = 1.0f;

        [Header("대피 판정")]
        public ShelterZone shelter;
        [Tooltip("진동 시간 중 '책상 아래 + 웅크림'을 유지해야 하는 비율")]
        [Range(0f, 1f)] public float requiredShelterRatio = 0.5f;

        [Header("진행 시간(초)")]
        public float startDelay = 3f;
        public float shakeDuration = 5f;
        [Tooltip("진동이 멈춘 뒤 출입문으로 가지 않아도 이 시간이 지나면 결과창 표시 (0이면 사용 안 함)")]
        public float aftermathTimeout = 60f;

        [Header("연출")]
        public EnvironmentShaker shaker;
        public AudioSource alarmAudio;
        public AudioSource rumbleAudio;
        public FallingHazard[] hazards;
        public JammedDoor door;

        [Header("UI")]
        public ScenarioResultPanel resultPanel;
        public ScenarioTimer timer;

        public Phase CurrentPhase { get; private set; } = Phase.Waiting;
        public float HeadHeight => head == null ? float.MaxValue
            : head.position.y - (floorReference != null ? floorReference.position.y : 0f);
        public bool IsCrouched => HeadHeight < crouchHeight;
        public bool IsUnderShelter => shelter != null && head != null && shelter.Contains(head.position);

        float shakeElapsed;
        float aftermathElapsed;
        float shelteredTime;   // 책상 아래 + 웅크림
        float crouchedTime;
        bool everSheltered;
        readonly HashSet<FallingHazard> released = new HashSet<FallingHazard>();

        IEnumerator Start()
        {
            yield return new WaitForSeconds(startDelay);
            BeginShake();
        }

        void BeginShake()
        {
            CurrentPhase = Phase.Shaking;
            shakeElapsed = 0f;
            if (timer != null) timer.Begin();
            if (alarmAudio != null) alarmAudio.Play();
            if (rumbleAudio != null) rumbleAudio.Play();
            if (shaker != null) shaker.Shake(shakeDuration);
        }

        void Update()
        {
            switch (CurrentPhase)
            {
                case Phase.Shaking: UpdateShaking(); break;
                case Phase.Aftermath: UpdateAftermath(); break;
            }
        }

        void UpdateShaking()
        {
            float dt = Time.deltaTime;
            shakeElapsed += dt;

            bool crouched = IsCrouched;
            bool under = IsUnderShelter;
            if (crouched) crouchedTime += dt;
            if (under) everSheltered = true;
            if (crouched && under) shelteredTime += dt;

            if (hazards != null)
            {
                foreach (var h in hazards)
                {
                    if (h == null || released.Contains(h)) continue;
                    if (shakeElapsed >= h.releaseDelay)
                    {
                        released.Add(h);
                        h.Release();
                    }
                }
            }

            if (shakeElapsed >= shakeDuration) EndShake();
        }

        void EndShake()
        {
            if (rumbleAudio != null) StartCoroutine(FadeOut(rumbleAudio, 1.5f));
            if (alarmAudio != null) StartCoroutine(FadeOut(alarmAudio, 3f));

            if (!WasProtected)
            {
                Finish("진동 중 책상 아래에서 몸을 낮춰 머리를 보호하지 않아 낙하물에 부상을 입음",
                       "진동이 느껴지면 튼튼한 책상 아래로 들어가 몸을 낮추고 머리를 보호하세요.",
                       "대피 실패");
                return;
            }

            CurrentPhase = Phase.Aftermath;
            aftermathElapsed = 0f;
            if (door != null) door.Arm(this);
        }

        void UpdateAftermath()
        {
            aftermathElapsed += Time.deltaTime;
            if (aftermathTimeout > 0f && aftermathElapsed >= aftermathTimeout)
                Finish("흔들림이 멈춘 뒤 출구를 확보하지 못해 실내에 고립됨", DoorTip);
        }

        /// <summary>JammedDoor가 문 열기 시도 연출을 마친 뒤 호출.</summary>
        public void OnDoorJammed()
        {
            if (CurrentPhase != Phase.Aftermath) return;
            Finish("지진 충격으로 문틀이 뒤틀려 출입문이 열리지 않아 실내에 갇힘", DoorTip);
        }

        bool WasProtected => shakeDuration <= 0f || shelteredTime / shakeDuration >= requiredShelterRatio;

        const string DoorTip = "흔들림이 잠시 멈췄을 때 바로 문을 열어 출구를 확보하세요.";

        void Finish(string reason, string tip, string failTitle = "탈출 실패")
        {
            if (CurrentPhase == Phase.Finished) return;
            CurrentPhase = Phase.Finished;
            if (timer != null) timer.Stop();

            float ratio = shakeDuration > 0f ? requiredShelterRatio * shakeDuration : 0f;
            var items = new List<ScenarioResultPanel.ChecklistItem>
            {
                new ScenarioResultPanel.ChecklistItem("책상 아래로 대피", everSheltered),
                new ScenarioResultPanel.ChecklistItem("몸을 낮춰 머리 보호", crouchedTime >= ratio),
                new ScenarioResultPanel.ChecklistItem("진동이 멈출 때까지 대피 자세 유지", WasProtected),
                new ScenarioResultPanel.ChecklistItem("진동 후 출구 확보", false),
            };

            if (resultPanel != null)
                resultPanel.Show(false, items, reason, tip, timer != null ? timer.Elapsed : 0f, failTitle);
        }

        static IEnumerator FadeOut(AudioSource src, float seconds)
        {
            float start = src.volume;
            for (float t = 0f; t < seconds && src != null; t += Time.deltaTime)
            {
                src.volume = Mathf.Lerp(start, 0f, t / seconds);
                yield return null;
            }
            if (src != null) { src.Stop(); src.volume = start; }
        }
    }
}

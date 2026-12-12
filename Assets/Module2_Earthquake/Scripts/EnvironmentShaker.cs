using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>
    /// 지정한 오브젝트(벽·가구 등 정적인 환경)를 흔든다. 플레이어 카메라는 흔들지 않아 멀미를 줄인다.
    /// </summary>
    public class EnvironmentShaker : MonoBehaviour
    {
        public Transform[] targets;
        [Tooltip("최대 위치 흔들림(m)")] public float positionAmplitude = 0.035f;
        [Tooltip("최대 회전 흔들림(도)")] public float rotationAmplitude = 0.8f;
        [Tooltip("흔들림 속도(Hz)")] public float frequency = 7f;
        [Tooltip("시작/끝에서 세기가 변하는 시간(초)")] public float ramp = 0.6f;

        Vector3[] basePos;
        Quaternion[] baseRot;
        float duration;
        float elapsed = -1f;
        float seed;

        public bool IsShaking => elapsed >= 0f;

        public void Shake(float seconds)
        {
            if (targets == null) return;
            basePos = new Vector3[targets.Length];
            baseRot = new Quaternion[targets.Length];
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                basePos[i] = targets[i].localPosition;
                baseRot[i] = targets[i].localRotation;
            }
            duration = Mathf.Max(0.01f, seconds);
            elapsed = 0f;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (elapsed < 0f) return;
            elapsed += Time.deltaTime;
            if (elapsed >= duration)
            {
                Restore();
                elapsed = -1f;
                return;
            }

            float strength = Mathf.Clamp01(elapsed / ramp) * Mathf.Clamp01((duration - elapsed) / ramp);
            float t = elapsed * frequency;
            for (int i = 0; i < targets.Length; i++)
            {
                var tr = targets[i];
                if (tr == null) continue;
                float s = seed + i * 13.7f;
                Vector3 offset = new Vector3(Noise(t, s), Noise(t, s + 3f) * 0.4f, Noise(t, s + 7f)) * positionAmplitude * strength;
                Vector3 euler = new Vector3(Noise(t, s + 11f), Noise(t, s + 17f) * 0.5f, Noise(t, s + 23f)) * rotationAmplitude * strength;
                tr.localPosition = basePos[i] + offset;
                tr.localRotation = baseRot[i] * Quaternion.Euler(euler);
            }
        }

        static float Noise(float t, float s) => Mathf.PerlinNoise(t, s) * 2f - 1f;

        void Restore()
        {
            if (targets == null || basePos == null) return;
            for (int i = 0; i < targets.Length; i++)
            {
                if (targets[i] == null) continue;
                targets[i].localPosition = basePos[i];
                targets[i].localRotation = baseRot[i];
            }
        }

        void OnDisable() { if (elapsed >= 0f) Restore(); elapsed = -1f; }
    }
}

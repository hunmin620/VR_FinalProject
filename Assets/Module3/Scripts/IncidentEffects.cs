using UnityEngine;

namespace VRTraining.Module3
{
    public sealed class IncidentEffects : MonoBehaviour
    {
        [Header("전력 및 전선")]
        public Transform lever, worker, cableEnd;
        public Transform[] wirePoints;
        public Transform[] wireSegments;
        public Transform separatedTarget;
        public GameObject liveLamp, offLamp;
        public ParticleSystem sparks;
        public Light arcLight;
        [Header("음향")]
        public AudioSource current, feedback;
        public AudioClip trip, shock, call;
        [SerializeField, Range(0.25f, 1.5f)] float separationSeconds = .6f;

        Vector3 rest, contact;
        Quaternion on;
        bool live;
        float separation, leverTravel;
        public bool Clear => separation >= 1;
        public bool Moving { get; private set; }

        public void Initialize()
        {
            rest = worker.localPosition;
            on = lever.localRotation;
            contact = cableEnd.position;
        }

        public void ResetIncident()
        {
            feedback.Stop();
            worker.localPosition = rest;
            lever.localRotation = on;
            cableEnd.position = contact;
            separation = leverTravel = 0;
            Moving = false;
            RefreshCable();
            live = true;
            liveLamp.SetActive(true);
            offLamp.SetActive(false);
            sparks.Clear();
            sparks.Play();
            arcLight.enabled = true;
            if (current.clip) current.Play();
        }

        public void PreviewLever(float amount)
        {
            if (!live && offLamp.activeSelf) return;
            leverTravel = Mathf.Clamp01(amount);
            lever.localRotation = Quaternion.Slerp(on, Quaternion.Euler(-44,0,0),leverTravel);
        }

        public void StopCurrent(bool fault)
        {
            live = false;
            worker.localPosition = rest;
            current.Stop();
            arcLight.enabled = false;
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            Play(fault ? shock : trip);
            if (fault) return;
            liveLamp.SetActive(false);
            offLamp.SetActive(true);
        }

        public void Play(AudioClip clip) { if (clip) feedback.PlayOneShot(clip); }
        public void Separate() => Moving = true;

        void Update()
        {
            if (live)
            {
                float t = Time.time * 48;
                worker.localPosition = rest + new Vector3(.009f * Mathf.Sin(t), .006f * Mathf.Abs(Mathf.Cos(t)), .008f * Mathf.Sin(1.3f * t));
                arcLight.intensity = 1.25f + .9f * Mathf.Sin(t);
            }
            if (offLamp.activeSelf && leverTravel < 1)
            {
                leverTravel = Mathf.Min(1, leverTravel + Time.deltaTime * 5);
                lever.localRotation = Quaternion.Slerp(on, Quaternion.Euler(-44, 0, 0), leverTravel);
            }
            if (!Moving) return;
            separation = Mathf.Min(1, separation + Time.deltaTime / separationSeconds);
            cableEnd.position = Vector3.Lerp(contact, separatedTarget.position, Mathf.SmoothStep(0,1,separation))
                              + Vector3.up * (.08f * Mathf.Sin(separation * Mathf.PI));
            RefreshCable();
            if (Clear) Moving = false;
        }

        // 끝점의 위치를 따라 피복과 노출된 심선을 함께 갱신한다.
        public void RefreshCable()
        {
            for (int i = 0; i < wireSegments.Length; i++)
            {
                Vector3 a = wirePoints[i].position, b = wirePoints[i+1].position;
                Transform part = wireSegments[i];
                part.position = (a + b) * .5f;
                part.up = (b - a).normalized;
                float radius = i == wireSegments.Length - 1 ? .018f : .026f;
                part.localScale = new Vector3(2*radius, (b-a).magnitude*.5f + .008f, 2*radius);
            }
        }

        public bool TouchesWire(Vector3 point, float radius, int first = 1)
        {
            for (int i = first; i < wirePoints.Length; i++)
            {
                Vector3 a = wirePoints[i-1].position, d = wirePoints[i].position - a;
                float k = Mathf.Clamp01(Vector3.Dot(point - a, d) / Mathf.Max(.0001f,d.sqrMagnitude));
                if ((point - a - k*d).sqrMagnitude <= (radius+.025f)*(radius+.025f)) return true;
            }
            return false;
        }

        // 막대의 축과 실제 전선 구간 사이의 접촉만 인정한다. 중간 지점도 검사한다.
        public bool ToolContact(Vector3 grip, Vector3 tip)
        {
            for (int i=1; i<=36; ++i)
                if (TouchesWire(Vector3.Lerp(grip,tip,i/36f), .039f, wirePoints.Length-2)) return true;
            return false;
        }
    }
}

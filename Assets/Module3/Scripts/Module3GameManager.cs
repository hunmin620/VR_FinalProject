using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace VRTraining.Module3
{
    public enum Stage { PowerOn, PowerOff, ToolAcquired, WireSeparated, Calling, Success, Failed }
    public enum Target { None, Breaker, Stick, Phone }

    public sealed class Module3GameManager : MonoBehaviour
    {
        [Header("훈련 장치")]
        public IncidentEffects incident;
        public TrainingPanel ui;
        public TrainingPlayer player;
        public Transform stick, tip, receiver;
        public Collider[] handles, workerParts;
        public GameObject[] markers;
        [Header("손이 닿는 범위 (m)")]
        [SerializeField] float handRadius = .058f;
        [SerializeField] float reach = 2.8f;
        [Header("팀 연동 • 이벤트를 지정하면 씬 이름보다 우선")]
        public string nextScene = "Module2_Earthquake";
        public string lobbyScene = "Lobby";
        public UnityEvent nextOverride = new UnityEvent(), exitOverride = new UnityEvent();

        public Stage State { get; private set; }
        public bool Done => State == Stage.Success || State == Stage.Failed;
        public float Elapsed { get; private set; }
        public int Holder { get; private set; } = -1;
        public bool Switching { get; private set; }
        Pose toolHome, phoneHome;
        float callTime, pickupTime;
        bool touchedWire;
        static Pose Home(Transform t) => new Pose(t.position,t.rotation);
        static void Restore(Transform t, Pose pose) => t.SetPositionAndRotation(pose.position,pose.rotation);

        void Start()
        {
            incident.Initialize();
            player.Initialize();
            toolHome = Home(stick);
            phoneHome = Home(receiver);
            Restart();
        }

        // 씬을 다시 로드하지 않아 빌드 목록에 추가하기 전에도 재시도가 가능하다.
        public void Restart()
        {
            if (Switching) return;
            State = Stage.PowerOn;
            Holder = -1;
            touchedWire = false;
            Elapsed = callTime = 0;
            Restore(stick,toolHome);
            Restore(receiver,phoneHome);
            incident.ResetIncident();
            player.Recenter();
            ui.Begin();
            Change(Stage.PowerOn);
        }

        void Change(Stage next)
        {
            State = next;
            int index = next == Stage.Calling || Done ? -1 : (int)next;
            for (int i=0;i<markers.Length;i++) markers[i].SetActive(i == index);
            ui.SetStep(next);
        }

        void Update()
        {
            if (Done || Switching) return;
            Elapsed += Time.deltaTime;
            ui.SetTime(Elapsed);
            if (State == Stage.ToolAcquired && incident.Clear)
            {
                Release(Holder);
                Change(Stage.WireSeparated);
            }
            if (State == Stage.Calling && (callTime += Time.deltaTime) >= 1.62f)
                Finish(true);
        }

        // 머리, 플레이어 루트, 환경 오브젝트는 검사하지 않는다.
        public bool HandContact(Vector3 palm)
        {
            if (State != Stage.PowerOn) return false;
            touchedWire = incident.TouchesWire(palm,handRadius);
            if (!touchedWire)
            {
                bool hit = false;
                foreach (Collider part in workerParts)
                    if ((part.ClosestPoint(palm) - palm).sqrMagnitude <= handRadius*handRadius) { hit=true; break; }
                if (!hit) return false;
            }
            incident.StopCurrent(true);
            Finish(false);
            return true;
        }

        public Target Aim(Ray ray, out float distance)
        {
            distance = reach;
            Target target = Target.None;
            if (Done || State == Stage.Calling) return target;
            for (int i=0;i<handles.Length;i++)
            {
                Collider c = handles[i];
                if (i==1 && Holder>=0) continue;
                float near = Vector3.Distance(c.ClosestPoint(ray.origin),ray.origin);
                if (near < .115f && near < distance)
                {
                    target = (Target)(i+1);
                    distance = near;
                }
                else if (c.Raycast(ray,out RaycastHit h,distance))
                {
                    distance = h.distance;
                    target = (Target)(i+1);
                }
            }
            return target;
        }

        public void Use(Target obj, int hand)
        {
            if (Done || State == Stage.Calling || Switching) return;
            if (obj == Target.Breaker && State == Stage.PowerOn)
            {
                incident.StopCurrent(false);
                Change(Stage.PowerOff);
            }
            else if (obj == Target.Stick && State == Stage.PowerOff)
            {
                Holder = hand;
                pickupTime = Time.time;
                Change(Stage.ToolAcquired);
            }
            else if (obj == Target.Phone && State == Stage.WireSeparated)
            {
                Holder = hand;
                callTime = 0;
                incident.Play(incident.call);
                Change(Stage.Calling);
            }
            else ui.Remind();
        }

        public void MoveHeld(int hand, Pose pose)
        {
            if (Holder != hand || hand < 0 || Done) return;
            if (State == Stage.Calling)
            {
                float u = Mathf.SmoothStep(0,1,callTime/.26f);
                receiver.SetPositionAndRotation(Vector3.Lerp(phoneHome.position,pose.position,u),
                    Quaternion.Slerp(phoneHome.rotation,pose.rotation,u));
            }
            else if (State == Stage.ToolAcquired)
            {
                stick.SetPositionAndRotation(pose.position,pose.rotation);
                if (!incident.Moving && Time.time-pickupTime>.12f &&
                    incident.ToolContact(stick.position,tip.position))
                {
                    incident.Separate();
                    markers[2].SetActive(false);
                }
            }
        }

        public void Release(int hand)
        {
            if (hand!=Holder || hand<0 || State!=Stage.ToolAcquired) return;
            Holder = -1;
            Restore(stick,toolHome);
            if (!incident.Moving && !incident.Clear) Change(Stage.PowerOff);
        }

        void Finish(bool success)
        {
            if (Done) return;
            Holder = -1;
            if (success) Restore(receiver,phoneHome);
            else incident.PreviewLever(0);
            Change(success ? Stage.Success : Stage.Failed);
            ui.ShowResult(success,touchedWire,Elapsed);
        }

        public void Next() => Navigate(nextScene,nextOverride);
        public void Exit() => Navigate(lobbyScene,exitOverride);
        void Navigate(string sceneName, UnityEvent callback)
        {
            if (!Done || Switching) return;
            if (callback.GetPersistentEventCount()>0) { callback.Invoke(); return; }
            if (string.IsNullOrWhiteSpace(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                ui.MissingScene();
                return;
            }
            Switching = true;
            SceneManager.LoadSceneAsync(sceneName);
        }
    }
}

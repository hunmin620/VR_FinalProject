using UnityEngine;
using UnityEngine.XR;
#if UNITY_EDITOR
using Keyboard = UnityEngine.InputSystem.Keyboard;
using Mouse = UnityEngine.InputSystem.Mouse;
#endif

namespace VRTraining.Module3
{
    [DefaultExecutionOrder(-1500)]
    public sealed class TrainingPlayer : MonoBehaviour
    {
        public Module3GameManager game;
        public Transform rig, space, eye;
        public Transform[] palms;
        public LineRenderer[] beams;
        [SerializeField] float speed = 1.65f;
        [SerializeField] float turn = 35;
        [SerializeField] Vector2 xLimits = new Vector2(-2.22f,2.22f);
        [SerializeField] Vector2 zLimits = new Vector2(-3.55f,.82f);
        [SerializeField] bool keyboardInEditor;
        public bool Desktop { get; private set; }
        const float PreviewHeight = 1.62f;
        readonly bool[] held = new bool[2], gripHold = new bool[2];
        readonly bool[] tracking = new bool[2];
        Vector3 spawn;
        bool turnReady = true, align, low, lowKey;
        int pointer = 1;
        int pulling = -1;
        float startHeight;
        static readonly InputFeatureUsage<Quaternion> AimRotation = new InputFeatureUsage<Quaternion>("PointerRotation");
        Vector3 flat => Vector3.ProjectOnPlane(eye.forward,Vector3.up).normalized;
        TrainingPanel UI => game.ui;

#if UNITY_EDITOR
        Vector3 headsetHud;
        float headsetFov;
        static bool DisplayReady => XRSettings.isDeviceActive || OVRManager.GetCurrentDisplaySubsystem()?.running == true;
#endif

        public void Initialize()
        {
            spawn = rig.position;
#if UNITY_EDITOR
            // XR 초기화가 늦어져도 리그와 카메라의 XR 출력을 유지한다.
            Desktop = keyboardInEditor || !DisplayReady;
            if (Desktop)
            {
                headsetHud = UI.hud.localPosition;
                UI.hud.localPosition = new Vector3(0,.478f,.83f);
                var camera = eye.GetComponent<Camera>();
                headsetFov = camera.fieldOfView;
                camera.fieldOfView = 68;
            }
#endif
        }

        void ShowControls()
        {
            UI.guidance.text = Desktop ? "PC   F 접촉    1 차단    2 잡기    3 밀기    4 신고    G 놓기" :
                align ? "헤드셋 위치 추적 대기 중   ·   바닥 높이를 확인하세요" :
                "가상 훈련   /   트리거 선택   ·   그립 잡기   ·   B 낮추기";
        }

        public void Recenter()
        {
            rig.SetPositionAndRotation(spawn,Quaternion.identity);
            low = false;
            align = !Desktop;
            ShowControls();
            turnReady = true;
            pulling = -1;
            pointer = 1;
            for (int i=0;i<2;i++)
            {
                held[i] = true;
                gripHold[i] = tracking[i] = false;
                palms[i].gameObject.SetActive(false);
                beams[i].enabled = false;
            }
#if UNITY_EDITOR
            if (Desktop)
            {
                pitch = 13;
                // CenterEyeAnchor의 포즈는 Meta SDK가 매 프레임 갱신한다.
                space.SetLocalPositionAndRotation(Vector3.up * PreviewHeight, Quaternion.Euler(pitch,0,0));
                manual = false;
            }
#endif
        }

        void Walk(Vector2 axis)
        {
            Vector3 dir = flat * axis.y + Vector3.Cross(Vector3.up,flat)*axis.x;
            Vector3 p = eye.position + Vector3.ClampMagnitude(dir,1) * (speed*Time.deltaTime);
            rig.position += new Vector3(Mathf.Clamp(p.x,xLimits.x,xLimits.y)-eye.position.x,0,
                                        Mathf.Clamp(p.z,zLimits.x,zLimits.y)-eye.position.z);
        }

        static bool Button(InputDevice d, InputFeatureUsage<bool> key) =>
            d.TryGetFeatureValue(key,out bool on) && on;

        void LateUpdate()
        {
            if (game.Switching) return;
#if UNITY_EDITOR
            if (Desktop)
            {
                if (keyboardInEditor || !DisplayReady) { EditorInput(); return; }
                Desktop = false;
                space.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                eye.GetComponent<Camera>().fieldOfView = headsetFov;
                UI.hud.localPosition = headsetHud;
                Recenter();
            }
#endif
            if (align)
            {
                // Floor Level 포즈가 오기 전에는 바닥 안에서 시작하지 않도록 한다.
                // 임시 높이를 실제 추적으로 오인하지 않게 앵커의 로컬 좌표로 검사한다.
                bool hasHeight = eye.localPosition.y >= .35f;
                space.localPosition = hasHeight ? Vector3.zero : Vector3.up * PreviewHeight;
                if (!hasHeight || !InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid) return;
                rig.RotateAround(eye.position,Vector3.up,Vector3.SignedAngle(flat,Vector3.forward,Vector3.up));
                rig.position += Vector3.ProjectOnPlane(spawn-eye.position,Vector3.up);
                align = false;
                ShowControls();
            }
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            if (!game.Done && game.State != Stage.Calling)
            {
                if (left.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 move) && move.magnitude>.17f) Walk(move);
                if (right.TryGetFeatureValue(CommonUsages.primary2DAxis,out Vector2 look))
                {
                    if (Mathf.Abs(look.x)<.35f) turnReady=true;
                    if (turnReady && Mathf.Abs(look.x)>.72f)
                    {
                        turnReady=false;
                        rig.RotateAround(eye.position,Vector3.up,turn*Mathf.Sign(look.x));
                    }
                }
                bool down = Button(right,CommonUsages.secondaryButton);
                if (down && !lowKey) low = !low;
                lowKey=down;
                float height = eye.position.y-rig.position.y;
                Vector3 pos = rig.position;
                pos.y = Mathf.MoveTowards(pos.y,low ? Mathf.Min(0,.77f-height) : 0,Time.deltaTime*2);
                rig.position = pos;
            }

            // 접촉 검사: 양손 중 어느 쪽이든 통전 중 닿으면 같은 프레임의 조작보다 우선한다.
            ReadHand(0,left);
            ReadHand(1,right);
            if (!tracking[pointer]) pointer=1-pointer;
            bool result = game.Done;
            Act(0,left);
            if (result==game.Done) Act(1,right);
        }

        void ReadHand(int i, InputDevice d)
        {
            tracking[i]=false;
            if (d.isValid && Button(d,CommonUsages.isTracked) &&
                d.TryGetFeatureValue(CommonUsages.devicePosition,out Vector3 pos) &&
                d.TryGetFeatureValue(CommonUsages.deviceRotation,out Quaternion rot))
            {
                tracking[i]=true;
                // 손 위치는 그립, 조준 방향은 OpenXR의 포인터 포즈를 우선한다.
                if (d.TryGetFeatureValue(AimRotation,out Quaternion aim) && Quaternion.Dot(aim,aim)>.9f) rot=aim;
                palms[i].SetPositionAndRotation(space.TransformPoint(pos),space.rotation*rot);
                game.HandContact(palms[i].position);
            }
            else
            {
                held[i]=true;
                if (i==pulling) CancelLever();
                game.Release(i);
            }
            palms[i].gameObject.SetActive(tracking[i] && !game.Done && game.Holder!=i);
            beams[i].enabled = false;
        }

        void CancelLever()
        {
            pulling=-1;
            game.incident.PreviewLever(0);
        }

        void Act(int i, InputDevice d)
        {
            if (!tracking[i]) return;
            Transform palm=palms[i];
            bool trigger=Button(d,CommonUsages.triggerButton);
            bool grip=Button(d,CommonUsages.gripButton);
            bool press=(trigger || grip) && !held[i];
            held[i]=trigger || grip;
            Ray ray = new Ray(palm.position,palm.forward);
            if (game.Done)
            {
                int button = UI.Hit(ray,out Vector2 local);
                if (press || button>=0) pointer=i;
                if (i==pointer) UI.Point(button,local);
                if (press) UI.Select(button);
                return;
            }
            if (pulling==i)
            {
                if (!grip || game.State!=Stage.PowerOn) { CancelLever(); return; }
                float travel=Mathf.Clamp01((startHeight-palm.position.y)/.14f);
                game.incident.PreviewLever(travel);
                if (travel>=1)
                {
                    pulling=-1;
                    game.Use(Target.Breaker,i);
                }
                return;
            }
            if (game.Holder==i)
            {
                if (game.State==Stage.ToolAcquired && !game.incident.Moving &&
                    (gripHold[i] ? !grip : press)) game.Release(i);
                else game.MoveHeld(i,new Pose(palm.position,palm.rotation));
                return;
            }
            Target target = game.Aim(ray,out float length);
            if (game.State!=Stage.Calling)
            {
                LineRenderer beam = beams[i];
                beam.enabled=true;
                beam.SetPosition(0,ray.GetPoint(.06f));
                beam.SetPosition(1,ray.GetPoint(target==Target.None ? .32f : length));
            }
            if (press)
            {
                if (target==Target.Breaker && game.State==Stage.PowerOn && grip && !trigger)
                {
                    if (pulling<0) { pulling=i; startHeight=palm.position.y; }
                    return;
                }
                gripHold[i]=grip;
                game.Use(target,i);
                if (game.Holder==i) game.MoveHeld(i,new Pose(palm.position,palm.rotation));
            }
        }

#if UNITY_EDITOR
        float pitch, moveStart;
        bool manual;
        Pose approach, destination;
        int action;

        // 키보드 시연도 손을 이동시켜 실제 접촉/막대 판정을 통과하도록 한다.
        public void Guide(int key)
        {
            if (!Desktop || game.Done || game.State==Stage.Calling) return;
            if (key==1 || key==2 || key==4)
            {
                Target t = key==1 ? Target.Breaker : key==2 ? Target.Stick : Target.Phone;
                game.Use(t,1);
                return;
            }
            if ((key==3 && game.State!=Stage.ToolAcquired) || (key!=3 && game.State!=Stage.PowerOn))
            {
                UI.Remind();
                return;
            }
            action=key;
            moveStart=Time.time;
            manual=true;
            Vector3 start = eye.TransformPoint(.24f,-.28f,.46f);
            Vector3 end = key==0 ? game.workerParts[1].bounds.center : game.incident.cableEnd.position;
            if (key==3)
            {
                Vector3 dir = new Vector3(-.26f,-.76f,.65f).normalized;
                approach = new Pose(start,Quaternion.LookRotation(dir));
                destination = new Pose(end-dir*game.tip.localPosition.z,Quaternion.LookRotation(dir));
            }
            else
            {
                approach = new Pose(start,Quaternion.identity);
                destination = new Pose(end,Quaternion.identity);
            }
        }

        void EditorInput()
        {
            var k = Keyboard.current;
            var m = Mouse.current;
            if (game.Done)
            {
                if (k!=null && k.rKey.wasPressedThisFrame) { UI.Select(0); return; }
                if (k!=null && k.nKey.wasPressedThisFrame) { UI.Select(1); return; }
                if (k!=null && k.lKey.wasPressedThisFrame) { UI.Select(2); return; }
                if (m!=null)
                {
                    int index = UI.Hit(eye.GetComponent<Camera>().ScreenPointToRay(m.position.ReadValue()),out Vector2 at);
                    UI.Point(index,at);
                    if (m.leftButton.wasPressedThisFrame) UI.Select(index);
                }
                return;
            }
            if (k!=null && game.State!=Stage.Calling)
            {
                Walk(new Vector2(k.dKey.ReadValue()-k.aKey.ReadValue(),k.wKey.ReadValue()-k.sKey.ReadValue()));
                if (k.fKey.wasPressedThisFrame) Guide(0);
                if (k.digit1Key.wasPressedThisFrame) Guide(1);
                if (k.digit2Key.wasPressedThisFrame) Guide(2);
                if (k.digit3Key.wasPressedThisFrame) Guide(3);
                if (k.digit4Key.wasPressedThisFrame) Guide(4);
                if (k.gKey.wasPressedThisFrame) { manual=false; game.Release(1); }
            }
            if (m!=null && m.rightButton.isPressed)
            {
                Vector2 delta = m.delta.ReadValue()*.13f;
                rig.Rotate(Vector3.up,delta.x);
                pitch = Mathf.Clamp(pitch-delta.y,-75,80);
                space.localRotation=Quaternion.Euler(pitch,0,0);
            }
            if (m!=null && m.leftButton.wasPressedThisFrame && !manual)
            {
                Ray ray = eye.GetComponent<Camera>().ScreenPointToRay(m.position.ReadValue());
                if (game.State==Stage.ToolAcquired) Guide(3);
                else game.Use(game.Aim(ray,out _),1);
            }
            Pose hand = new Pose(eye.TransformPoint(.23f,-.30f,.42f),eye.rotation*Quaternion.Euler(15,-12,0));
            palms[1].gameObject.SetActive(manual && action!=3);
            if (manual)
            {
                float u = Mathf.SmoothStep(0,1,(Time.time-moveStart)/.65f);
                hand = new Pose(Vector3.Lerp(approach.position,destination.position,u),
                                Quaternion.Slerp(approach.rotation,destination.rotation,u));
                palms[1].SetPositionAndRotation(hand.position,hand.rotation);
                if (game.HandContact(hand.position)) palms[1].gameObject.SetActive(false);
                if (Time.time-moveStart>1.15f || game.Done) manual=false;
            }
            game.MoveHeld(1,hand);
        }
#endif
    }
}

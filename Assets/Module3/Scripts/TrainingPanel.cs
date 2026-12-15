using UnityEngine;
using UnityEngine.UI;

namespace VRTraining.Module3
{
    public sealed class TrainingPanel : MonoBehaviour
    {
        public Transform eye, hud, report;
        public Text clock, step, prompt, heading, reason, elapsed, message, guidance;
        public Image flash, accent;
        public Image[] progress;
        public Button[] choices;
        public RectTransform dot;
        public Color mint, amber, red, ink, steel;
        public bool IsOpen => report.gameObject.activeSelf;
        public int Hover { get; private set; } = -1;

        int seconds;
        float pulse, warning, openAt;
        string instruction;
        static readonly string[] Steps = {
            "벽면의 메인 차단기를 내리세요", "거치대에서 나무 막대를 잡으세요",
            "막대로 작업자 위의 전선을 밀어내세요", "비상 전화 수화기를 들어 119에 신고하세요",
            "119 모의 신고 연결 중" };
        static string Format(float value) => $"{(int)value/60:00}:{(int)value%60:00}";
        public void Begin()
        {
            report.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            flash.gameObject.SetActive(false);
            pulse = warning = 0;
            seconds = -1;
            SetTime(0);
            Point(-1,Vector2.zero);
        }
        public void SetTime(float t)
        {
            if (seconds == (int)t) return;
            seconds = (int)t;
            clock.text = Format(t);
        }
        public void SetStep(Stage stage)
        {
            if ((int)stage >= Steps.Length) return;
            warning = 0;
            int n = Mathf.Min((int)stage,3);
            step.text = $"0{n+1} / 04";
            prompt.text = instruction = Steps[(int)stage];
            prompt.color = Color.white;
            for (int i=0;i<4;i++) progress[i].color = i<n ? mint : i==n ? amber : steel;
        }
        public void Remind()
        {
            warning = 1.5f;
            prompt.color = amber;
            prompt.text = "먼저 " + instruction;
        }
        public void ShowResult(bool ok, bool wire, float t)
        {
            hud.gameObject.SetActive(false);
            report.gameObject.SetActive(true);
            heading.text = ok ? "구조 성공" : "구조 실패";
            heading.color = accent.color = ok ? mint : red;
            reason.text = ok ? "올바른 순서로 감전 사고에 대응했습니다." :
                "전원을 차단하기 전에 " + (wire ? "전선에" : "감전된 작업자에게") + " 접촉하여\n2차 감전 사고가 발생했습니다.";
            elapsed.text = Format(t);
            message.text = "실제 고압 사고 시 접근 금지  ·  즉시 119 신고\n나무 막대로 전선을 옮기지 마세요.";
            openAt = Time.unscaledTime;
            flash.color = ok ? mint : red;
            flash.gameObject.SetActive(true);
            pulse = .32f;
            Point(-1,Vector2.zero);
        }
        public void MissingScene()
        {
            message.text = "대상 씬이 아직 연결되지 않았습니다.\n실제 고압 사고 시 접근 금지  ·  즉시 119 신고";
        }
        // 월드 캔버스의 실제 버튼 영역과 컨트롤러 광선의 교차를 계산한다.
        public int Hit(Ray ray, out Vector2 local)
        {
            local = Vector2.zero;
            if (!IsOpen || !new Plane(report.forward,report.position).Raycast(ray,out float d)) return -1;
            Vector3 p = ray.GetPoint(d);
            local = report.InverseTransformPoint(p);
            for (int i=0;i<choices.Length;i++)
            {
                RectTransform rect = (RectTransform)choices[i].transform;
                if (rect.rect.Contains(rect.InverseTransformPoint(p))) return i;
            }
            return -1;
        }
        public void Point(int i, Vector2 local)
        {
            dot.gameObject.SetActive(IsOpen && Mathf.Abs(local.x)<590 && Mathf.Abs(local.y)<340 && local.sqrMagnitude>.01f);
            dot.anchoredPosition = local;
            Hover = i;
            for(int j=0;j<choices.Length;j++)
                choices[j].targetGraphic.color = i==j ? (j==0 ? amber : new Color(.04f,.43f,.48f)) : j==0 ? mint : steel;
        }
        public void Select(int i)
        {
            if (IsOpen && Time.unscaledTime-openAt>.4f && i>=0 && i<choices.Length)
                choices[i].onClick.Invoke();
        }
        void LateUpdate()
        {
            if (warning>0 && (warning-=Time.deltaTime)<=0)
            {
                prompt.text = instruction;
                prompt.color = Color.white;
            }
            if (pulse>0)
            {
                pulse -= Time.unscaledDeltaTime;
                Color c = flash.color;
                c.a = Mathf.Clamp01(pulse/.32f)*.54f;
                flash.color = c;
                if (pulse<=0) flash.gameObject.SetActive(false);
            }
        }
    }
}

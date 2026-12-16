using TMPro;
using UnityEngine;

namespace DisasterSim.Module2
{
    /// <summary>재난 시작부터 종료까지 경과 시간을 재고 상단 HUD에 표시.</summary>
    public class ScenarioTimer : MonoBehaviour
    {
        public TMP_Text label;
        public string prefix = "경과 시간  ";

        float startTime;
        bool running;

        public float Elapsed { get; private set; }

        public void Begin()
        {
            startTime = Time.time;
            Elapsed = 0f;
            running = true;
            Refresh();
        }

        public void Stop()
        {
            if (!running) return;
            Elapsed = Time.time - startTime;
            running = false;
            Refresh();
        }

        void Update()
        {
            if (!running) return;
            Elapsed = Time.time - startTime;
            Refresh();
        }

        void Refresh()
        {
            if (label != null) label.text = prefix + Format(Elapsed);
        }

        public static string Format(float seconds)
        {
            int minutes = (int)(seconds / 60f);
            return $"{minutes:00}:{seconds % 60f:00.0}";
        }
    }
}

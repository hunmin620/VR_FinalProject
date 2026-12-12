using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DisasterSim.Module2
{
    /// <summary>
    /// 결과창: 성공/실패, 행동 체크리스트(실제 판정 결과), 실패 원인, 소요 시간과
    /// [다시하기] [다음 재난으로] [그만하기] 버튼.
    /// </summary>
    public class ScenarioResultPanel : MonoBehaviour
    {
        public struct ChecklistItem
        {
            public string label;
            public bool passed;
            public ChecklistItem(string label, bool passed) { this.label = label; this.passed = passed; }
        }

        [Header("배치")]
        [Tooltip("결과창 루트(World Space Canvas)")]
        public GameObject panelRoot;
        public Transform head;
        public float spawnDistance = 1.2f;
        [Tooltip("결과창이 뜰 때 숨길 오브젝트 (시야를 가리는 문 등)")]
        public GameObject[] hideOnShow;

        [Header("텍스트")]
        public TMP_Text titleText;
        public TMP_Text checklistText;
        public TMP_Text reasonText;
        public TMP_Text timeText;

        [Header("이동할 씬")]
        [Tooltip("[다음 재난으로] 버튼이 불러올 씬 이름")]
        public string nextSceneName = "Lobby";

        const string PassColor = "#86E4AE";
        const string FailColor = "#FFA494";

        void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void Show(bool success, IList<ChecklistItem> items, string reason, string tip, float elapsedSeconds)
        {
            if (hideOnShow != null)
                foreach (var go in hideOnShow) if (go != null) go.SetActive(false);

            if (titleText != null)
            {
                titleText.text = success ? "대피 성공" : "탈출 실패";
                titleText.color = success ? new Color32(0x86, 0xE4, 0xAE, 0xFF) : new Color32(0xFF, 0xA4, 0x94, 0xFF);
            }

            if (checklistText != null)
            {
                var sb = new StringBuilder();
                foreach (var item in items)
                {
                    sb.Append(item.passed ? $"<color={PassColor}><b>완료</b></color>  " : $"<color={FailColor}><b>미완료</b></color>  ");
                    sb.AppendLine(item.label);
                }
                checklistText.text = sb.ToString().TrimEnd();
            }

            if (reasonText != null)
            {
                string label = success ? "결과" : "실패 원인";
                reasonText.text = string.IsNullOrEmpty(tip)
                    ? $"<b>{label}:</b> {reason}"
                    : $"<b>{label}:</b> {reason}\n<size=90%>다음 시도: {tip}</size>";
            }

            if (timeText != null) timeText.text = "소요 시간 " + ScenarioTimer.Format(elapsedSeconds);

            PlaceInFrontOfHead();
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        void PlaceInFrontOfHead()
        {
            if (panelRoot == null || head == null) return;
            if (baseScale == Vector3.zero) baseScale = panelRoot.transform.localScale;

            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up).normalized;
            if (forward == Vector3.zero) forward = Vector3.forward;

            // 문·벽이 가까이 있으면 그 앞쪽에 띄우고, 보이는 크기가 같도록 축소
            float distance = spawnDistance;
            if (Physics.Raycast(head.position, forward, out RaycastHit hit, spawnDistance, ~0, QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0.4f, hit.distance - 0.1f);

            panelRoot.transform.SetPositionAndRotation(head.position + forward * distance, Quaternion.LookRotation(forward));
            panelRoot.transform.localScale = baseScale * (distance / spawnDistance);
        }

        Vector3 baseScale;

        public void OnClickRetry() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        public void OnClickNext()
        {
            if (!string.IsNullOrEmpty(nextSceneName)) SceneManager.LoadScene(nextSceneName);
        }

        public void OnClickQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

using UnityEngine;
using TMPro;

public class EscapeStopwatch : MonoBehaviour
{
    [Header("실시간 경과 시간 텍스트 (화면 중앙 HUD용)")]
    public TextMeshProUGUI timerText;

    [Header("종료 시 타이머가 이동할 위치 (종료 UI 내부 빈 오브젝트)")]
    public RectTransform endTimerPos;

    [Header("종료 시 변경할 폰트 크기")]
    public float endFontSize = 20f;

    [Header("탈출 완료 시 뜰 결과 창 및 텍스트 (선택)")]
    public GameObject escapeCompleteUI;
    public TextMeshProUGUI resultText;

    private float elapsedTime = 0f;
    private bool isRunning = true;

    // 원래 중앙 위치, 크기, 폰트 저장용 변수
    private Transform originalParent;
    private Vector2 originalAnchoredPos;
    private Quaternion originalRotation;
    private Vector3 originalScale;
    private float originalFontSize;
    private bool originalAutoSizing;
    private bool isOriginalSaved = false;

    void Awake()
    {
        if (timerText != null)
        {
            RectTransform rt = timerText.rectTransform;
            originalParent = rt.parent;
            originalAnchoredPos = rt.anchoredPosition;
            originalRotation = rt.localRotation;
            originalScale = rt.localScale;
            originalFontSize = timerText.fontSize;
            originalAutoSizing = timerText.enableAutoSizing;
            isOriginalSaved = true;
        }
    }

    void Start()
    {
        ResetStopwatch();
    }

    public void ResetStopwatch()
    {
        elapsedTime = 0f;
        isRunning = true;

        // 시작·재시작 시 타이머를 원래 중앙 위치와 원래 폰트 크기로 복귀
        if (timerText != null && isOriginalSaved)
        {
            RectTransform rt = timerText.rectTransform;
            rt.SetParent(originalParent, false);
            rt.anchoredPosition = originalAnchoredPos;
            rt.localRotation = originalRotation;
            rt.localScale = originalScale;

            timerText.enableAutoSizing = originalAutoSizing;
            timerText.fontSize = originalFontSize;
        }

        if (escapeCompleteUI != null)
            escapeCompleteUI.SetActive(false);
    }

    void Update()
    {
        if (!isRunning) return;

        elapsedTime += Time.deltaTime;

        if (timerText != null)
            timerText.text = FormatTime(elapsedTime);
    }

    // 플레이어(CenterEyeAnchor)가 탈출구 영역에 닿았을 때 실행
    private void OnTriggerEnter(Collider other)
    {
        if (!isRunning) return;

        if (other.CompareTag("Player"))
        {
            StopStopwatch();
        }
    }

    // 다른 스크립트(예: 실패/완료)에서도 호출 가능
    public void StopStopwatch()
    {
        if (!isRunning) return;
        isRunning = false;

        string finalTime = FormatTime(elapsedTime);

        if (timerText != null)
        {
            timerText.text = finalTime;

            // 폰트 크기를 20으로 변경
            timerText.enableAutoSizing = false;
            timerText.fontSize = endFontSize;

            // 종료 UI 안의 지정 위치(endTimerPos)로 이동
            if (endTimerPos != null)
            {
                RectTransform rt = timerText.rectTransform;
                rt.SetParent(endTimerPos, true);
                rt.localPosition = Vector3.zero;
                rt.localRotation = Quaternion.identity;
            }
        }

        if (escapeCompleteUI != null)
            escapeCompleteUI.SetActive(true);

        if (resultText != null)
            resultText.text = $"탈출 성공! 소요 시간: {finalTime}";
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        int seconds = Mathf.FloorToInt(time % 60f);
        return string.Format("{0:00}:{1:00}", minutes, seconds);
    }
}
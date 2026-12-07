using UnityEngine;
using TMPro;

public class EscapeStopwatch : MonoBehaviour
{
    [Header("실시간 경과 시간 텍스트 (화면 상단 HUD용)")]
    public TextMeshProUGUI timerText;

    [Header("탈출 완료 시 띄울 결과 창 및 텍스트 (선택)")]
    public GameObject escapeCompleteUI;
    public TextMeshProUGUI resultText;

    private float elapsedTime = 0f;
    private bool isRunning = true;

    void Start()
    {
        elapsedTime = 0f;
        isRunning = true;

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

    // 플레이어(CenterEyeAnchor)가 탈출구 구역에 들어오면 정지
    private void OnTriggerEnter(Collider other)
    {
        if (!isRunning) return;

        if (other.CompareTag("Player"))
        {
            StopStopwatch();
        }
    }

    // 외부 스크립트(예: 실패 시 정지)에서도 호출 가능
    public void StopStopwatch()
    {
        isRunning = false;
        string finalTime = FormatTime(elapsedTime);

        if (timerText != null)
            timerText.text = finalTime;

        if (escapeCompleteUI != null)
            escapeCompleteUI.SetActive(true);

        if (resultText != null)
            resultText.text = $"탈출 성공! 소요 시간: {finalTime}";
    }

    private string FormatTime(float time)
    {
        int minutes = Mathf.FloorToInt(time / 60f);
        float seconds = time % 60f;
        return string.Format("{0:00}:{1:00.00}", minutes, seconds);
    }
}

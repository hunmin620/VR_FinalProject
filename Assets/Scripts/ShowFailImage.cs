using UnityEngine;
using UnityEngine.SceneManagement;

public class ShowFailImage : MonoBehaviour
{
    [Header("필수 연결 항목")]
    public Transform centerEyeAnchor;   // 플레이어 시점 카메라
    public AudioSource fireAlarmAudio;  // 화재경보음 AudioSource
    public GameObject reportCanvas;     // PNG 이미지가 들어있는 Canvas

    [Header("가려지는 문 숨기기 및 거리 설정")]
    public GameObject[] hideObjects;    // 창이 뜰 때 숨길 출입문 오브젝트들
    public float spawnDistance = 1.0f;  // 플레이어 눈앞 거리 (m)

    [Header("다음 재난 씬 이름")]
    public string nextSceneName = "Module2_Earthquake";

    private bool isShown = false;

    void Start()
    {
        if (reportCanvas != null)
            reportCanvas.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isShown) return;

        if (other.CompareTag("Player") || other.transform == centerEyeAnchor)
        {
            isShown = true;

            // 1. 화재경보음 정지
            if (fireAlarmAudio != null && fireAlarmAudio.isPlaying)
                fireAlarmAudio.Stop();

            // 2. 시야를 가리는 출입문 오브젝트 비활성화(숨김)
            if (hideObjects != null)
            {
                foreach (GameObject obj in hideObjects)
                {
                    if (obj != null)
                        obj.SetActive(false);
                }
            }

            // 3. 플레이어 시선 정면 앞에 수평으로 이미지 창 띄우기
            if (reportCanvas != null && centerEyeAnchor != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(centerEyeAnchor.forward, Vector3.up).normalized;
                if (forward == Vector3.zero) forward = Vector3.forward;

                reportCanvas.transform.position = centerEyeAnchor.position + forward * spawnDistance;
                reportCanvas.transform.rotation = Quaternion.LookRotation(forward);
                reportCanvas.SetActive(true);
            }
        }
    }

    public void OnClickRetry()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void OnClickNext()
    {
        SceneManager.LoadScene(nextSceneName);
    }
}
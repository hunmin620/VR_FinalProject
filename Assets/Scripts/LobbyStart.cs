using UnityEngine;
using UnityEngine.SceneManagement;

public class LobbyStart : MonoBehaviour
{
    public string fireSceneName = "Module1_Fire"; // 이동할 화재 씬의 정확한 이름

    public void StartSimulation()
    {
        SceneManager.LoadScene(fireSceneName);
    }
}
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DemoVerLoginSceneController : MonoBehaviour
{
    [Header("Director & Target Scene")]
    [SerializeField] private LoginScreenDirector loginDirector;
    [SerializeField] private string titleSceneName = "titlescreen";

    [Header("Active Demo Buttons (Only Start & Quit Work)")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;

    private void Start()
    {
        if (startButton != null)
            startButton.onClick.AddListener(OnStartClicked);

        if (quitButton != null)
            quitButton.onClick.AddListener(OnQuitClicked);
    }

    private void OnStartClicked()
    {
        if (loginDirector != null)
            loginDirector.FadeToScene(titleSceneName);
        else
            SceneManager.LoadScene(titleSceneName);
    }

    private void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
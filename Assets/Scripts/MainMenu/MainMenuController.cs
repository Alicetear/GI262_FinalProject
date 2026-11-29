using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject menuFrame;
    public GameObject optionsPanel;

    [Header("Scene Settings")]
    [SerializeField] public string gameSceneName = "GameScene";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [SerializeField] private GameObject continueButton;
    [SerializeField] private RectTransform[] menuActions;

    [Header("New Game Tutorial")]
    [SerializeField] private CanvasGroup tutorialPanel;
    [SerializeField] private Button beginDefenseButton;

    private void Awake()
    {
        if (continueButton == null) return;
        bool hasSave = RunCheckpoint.TryLoad(out _);
        continueButton.SetActive(hasSave);

        if (hasSave || menuActions == null || menuActions.Length == 0) return;
        var continueRect = (RectTransform)continueButton.transform;
        float gap = continueRect.anchoredPosition.y - menuActions[0].anchoredPosition.y;
        foreach (var action in menuActions)
            action.anchoredPosition += Vector2.up * gap;
    }

    public void ContinueGame()
    {
        if (!RunCheckpoint.TryLoad(out _)) return;
        RunCheckpoint.ResumeRequested = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    private void Start()
    {
        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
    }

    public void StartGame()
    {
        if (tutorialPanel.gameObject.activeSelf) return;
        tutorialPanel.alpha = 0f;
        tutorialPanel.interactable = false;
        tutorialPanel.gameObject.SetActive(true);
        menuFrame.SetActive(false);
        StartCoroutine(RevealTutorial());
    }

    private IEnumerator RevealTutorial()
    {
        const float duration = 0.45f;
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            tutorialPanel.alpha = Mathf.SmoothStep(0f, 1f, elapsed / duration);
            yield return null;
        }
        tutorialPanel.alpha = 1f;
        tutorialPanel.interactable = true;
        beginDefenseButton.Select();
    }

    public void BeginDefense()
    {
        if (!tutorialPanel.gameObject.activeSelf || !tutorialPanel.interactable) return;
        tutorialPanel.interactable = false;
        RunCheckpoint.ResumeRequested = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OpenOptions()
    {
        if (optionsPanel != null)
        {
            if (menuFrame != null) menuFrame.SetActive(false);
            optionsPanel.SetActive(true);
        }
    }

    public void CloseOptions()
    {
        if (optionsPanel != null)
        {
            if (menuFrame != null) menuFrame.SetActive(true);
            optionsPanel.SetActive(false);
        }
    }

    public void ExitGame()
    {
        Debug.Log("Exit Game");
        Application.Quit();
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f; // Restore normal game speed.
        SceneManager.LoadScene(mainMenuSceneName);
    }


}
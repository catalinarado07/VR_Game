using UnityEngine;

public class MenuManager : MonoBehaviour
{
    [Header("Panouri")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject questPanel;
    [SerializeField] private GameObject continueButton;
    [SerializeField] private GameObject startButton;
    [SerializeField] private GameObject completePanel;

    private bool _gameStarted = false;

    private void Start()
    {
        if (completePanel != null)
            completePanel.SetActive(false);
        if (continueButton != null)
            continueButton.SetActive(false);

        ShowMenu();
    }

    public void ShowMenu()
    {
        menuPanel.SetActive(true);
        questPanel.SetActive(false);
        if (completePanel != null)
            completePanel.SetActive(false);

        // ✅ Start si Continue se schimba intre ele
        if (startButton != null)
            startButton.SetActive(!_gameStarted);
        if (continueButton != null)
            continueButton.SetActive(_gameStarted);

        Time.timeScale = 0f;
    }

    public void StartGame()
    {
        menuPanel.SetActive(false);
        Time.timeScale = 1f;
        _gameStarted = true;

        QuestManager.Instance.ShowQuest();
    }

    public void ContinueGame()
    {
        menuPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void ExitGame()
    {
        Application.Quit();
    }
}
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance;

    [Header("UI Taskuri")]
    [SerializeField] private TextMeshProUGUI questText;
    [SerializeField] private GameObject questPanel;

    [Header("UI Mesaj Completare")]
    [SerializeField] private GameObject completePanel;
    [SerializeField] private TextMeshProUGUI completeText;
    [SerializeField] private float completeMessageDuration = 3f;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

public void ShowQuest()
{
    questPanel.SetActive(true);
    StartCoroutine(HideQuestAfterSeconds());
}

private IEnumerator HideQuestAfterSeconds()
{
    yield return new WaitForSeconds(5f);
    questPanel.SetActive(false);
}

    public void CompleteQuest()
    {
        StartCoroutine(ShowCompleteMessage());
    }

    private IEnumerator ShowCompleteMessage()
    {
        questPanel.SetActive(false);
        completePanel.SetActive(true);
        yield return new WaitForSeconds(completeMessageDuration);
        completePanel.SetActive(false);
    }
}
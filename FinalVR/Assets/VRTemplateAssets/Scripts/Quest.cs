using UnityEngine;
using UnityEngine.UI; // Dacă folosești UI Text clasic
// using TMPro; // Decomentează dacă folosești TextMeshPro

public class QuestManager : MonoBehaviour
{
    [SerializeField] private Text questText; // Trage aici obiectul de tip Text din Canvas

    private void Start()
    {
        UpdateQuestText("Distruge ursul!");
    }

    public void UpdateQuestText(string message)
    {
        if (questText != null)
        {
            questText.text = message;
        }
    }

    // Această metodă va fi apelată de scriptul ursului când acesta este distrus
    public void CompleteQuest()
    {
        UpdateQuestText("Ai câștigat!");
    }
}
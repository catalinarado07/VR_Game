using UnityEngine;

public class EnvironmentController : MonoBehaviour
{
    [Header("Referințe")]
    [SerializeField] private Light sunLight; // Trage aici Directional Light-ul

    [Header("Setări Culori")]
    public Color colorDay = new Color(1f, 0.95f, 0.8f);
    public Color colorPhase2 = new Color(1f, 0.6f, 0.3f); // Apus/Portocaliu
    public Color colorNight = new Color(0.1f, 0.15f, 0.25f); // Noapte albăstruie

    [Header("Setări Rotație (X Axis)")]
    public float rotDay = 50f;
    public float rotPhase2 = 10f;
    public float rotNight = -10f;

    [SerializeField] private float transitionSpeed = 0.5f;

    private void Update()
    {
        // Luăm faza curentă din managerul tău
        int currentPhase = AdvancedFaunaSystem.CurrentPhase;

        Color targetColor = colorDay;
        float targetRot = rotDay;

        // Alegem valorile în funcție de fază
        switch (currentPhase)
        {
            case 0:
                targetColor = colorDay;
                targetRot = rotDay;
                break;
            case 1:
                targetColor = colorPhase2;
                targetRot = rotPhase2;
                break;
            case 2:
                targetColor = colorNight;
                targetRot = rotNight;
                break;
        }

        // Tranziție fină a culorii
        sunLight.color = Color.Lerp(sunLight.color, targetColor, Time.deltaTime * transitionSpeed);

        // Tranziție fină a rotației
        Quaternion targetRotation = Quaternion.Euler(targetRot, -30f, 0f);
        sunLight.transform.rotation = Quaternion.Slerp(sunLight.transform.rotation, targetRotation, Time.deltaTime * transitionSpeed);

        // Bonus: Ajustăm intensitatea
        sunLight.intensity = Mathf.Lerp(sunLight.intensity, currentPhase == 2 ? 0.2f : 1.0f, Time.deltaTime * transitionSpeed);
    }
}
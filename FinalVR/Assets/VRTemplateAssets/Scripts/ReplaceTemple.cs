using UnityEngine;

public class PreplacedTemple : MonoBehaviour
{
    [Header("Stadii Vizuale (Se vor asocia AUTOMAT la Start)")]
    [SerializeField] private GameObject stage1Visual;
    [SerializeField] private GameObject stage2Visual;
    [SerializeField] private GameObject stage3Visual;

    private void Start()
    {
        // AUTOMATIZARE: Scriptul își ia copiii direct din ierarhia scenei
        AssignVisualsAutomatically();

        // Căutăm managerul hărții
        AdvancedFaunaSystem manager = FindFirstObjectByType<AdvancedFaunaSystem>();

        if (manager != null)
        {
            // Se înregistrează în lista din managerul reparat
            manager.RegisterPreplacedTemple(this);
        }

        // Forțăm starea inițială corectă (Faza 0)
        UpdateTempleVisual(0);
    }

    private void AssignVisualsAutomatically()
    {
        // Încercăm mai întâi să găsim copiii exact după numele lor din ierarhie
        Transform t1 = transform.Find("TempleStage1");
        Transform t2 = transform.Find("TempleStage2");
        Transform t3 = transform.Find("TempleStage3");

        // Dacă nu le găsește după nume, le ia pur și simplu după ordinea poziției lor (index)
        if (t1 == null && transform.childCount >= 1) t1 = transform.GetChild(0);
        if (t2 == null && transform.childCount >= 2) t2 = transform.GetChild(1);
        if (t3 == null && transform.childCount >= 3) t3 = transform.GetChild(2);

        if (t1 != null) stage1Visual = t1.gameObject;
        if (t2 != null) stage2Visual = t2.gameObject;
        if (t3 != null) stage3Visual = t3.gameObject;
    }

    public void HandlePhaseChanged(int newPhase)
    {
        UpdateTempleVisual(newPhase);
    }

    private void UpdateTempleVisual(int phase)
    {
        if (stage1Visual == null || stage2Visual == null || stage3Visual == null)
        {
            return;
        }

        // Stingem toate stadiile
        stage1Visual.SetActive(false);
        stage2Visual.SetActive(false);
        stage3Visual.SetActive(false);

        // Aprindem doar faza curentă primită de la manager
        switch (phase)
        {
            case 0:
                stage1Visual.SetActive(true);
                break;
            case 1:
                stage2Visual.SetActive(true);
                break;
            case 2:
                stage3Visual.SetActive(true);
                break;
        }
    }
}
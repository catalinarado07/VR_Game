using UnityEngine;

public class PasareZborCerc : MonoBehaviour
{
    // Adăugăm o listă de opțiuni (dropdown) pentru Unity Inspector
    public enum MomentDisparitie { DupaFaza1, DupaFaza2 }

    [Header("Setări Sistem Dispariție")]
    [SerializeField] private MomentDisparitie candDispare = MomentDisparitie.DupaFaza2;

    [Header("Setări Mișcare")]
    [SerializeField] private float vitezaMers = 5f;
    [SerializeField] private float vitezaRotire = 45f;

    [Header("Efecte de Zbor Realist")]
    [SerializeField] private float vitezaVal = 3f;
    [SerializeField] private float inaltimeVal = 0.4f;
    [SerializeField] private float inclinareAripi = 15f;

    private float inaltimeInitiala;
    private float offsetAleatoriu;

    private void Start()
    {
        inaltimeInitiala = transform.position.y;
        offsetAleatoriu = Random.Range(0f, 100f);
    }

    private void Update()
    {
        // VERIFICARE DISPARIȚIE: Citim faza din managerul tău static
        VerificaDispariția(AdvancedFaunaSystem.CurrentPhase);

        // --- Restul codului de mișcare rămâne neschimbat ---
        Vector3 directieMers = transform.forward;
        directieMers.y = 0;

        transform.position += directieMers.normalized * vitezaMers * Time.deltaTime;
        transform.Rotate(Vector3.up * vitezaRotire * Time.deltaTime);

        Vector3 pozitieCurenta = transform.position;
        float fazaVal = Time.time * vitezaVal + offsetAleatoriu;
        pozitieCurenta.y = inaltimeInitiala + Mathf.Sin(fazaVal) * inaltimeVal;
        transform.position = pozitieCurenta;

        float unghiY = transform.localEulerAngles.y;
        float unghiX = Mathf.Cos(fazaVal) * 7f;

        float semnInclinare = Mathf.Sign(vitezaRotire);
        float unghiZ = -inclinareAripi * semnInclinare;

        transform.localRotation = Quaternion.Euler(unghiX, unghiY, unghiZ);
    }

    private void VerificaDispariția(int fazaCurenta)
    {
        // 1. Dacă pasărea e setată să dispară după Faza 1 (adică când intrăm în Faza 2, index 1)
        if (candDispare == MomentDisparitie.DupaFaza1 && fazaCurenta >= 1)
        {
            Destroy(gameObject); // Șterge pasărea din scenă
        }
        // 2. Dacă pasărea e setată să reziste mai mult, dar intrăm în Faza 3 (Noapte, index 2), dispar TOATE
        else if (fazaCurenta >= 2)
        {
            Destroy(gameObject); // Șterge pasărea din scenă
        }
    }
}
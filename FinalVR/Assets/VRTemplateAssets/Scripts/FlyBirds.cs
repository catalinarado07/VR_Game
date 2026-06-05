using UnityEngine;

public class PasareZborCerc : MonoBehaviour
{
    [Header("Setări Mișcare")]
    [SerializeField] private float vitezaMers = 5f;
    [SerializeField] private float vitezaRotire = 45f; // Grade pe secundă. Cu cât e mai mare, cu atât cercul e mai mic.

    [Header("Efecte de Zbor Realist")]
    [SerializeField] private float vitezaVal = 3f;      // Cât de repede urcă/coboară (frecvența)
    [SerializeField] private float inaltimeVal = 0.4f;  // Cât de mult urcă și coboară (amplitudinea)
    [SerializeField] private float inclinareAripi = 15f; // Înclinarea corpului (Roll) în interiorul cercului

    private float inaltimeInitiala;
    private float offsetAleatoriu;

    private void Start()
    {
        inaltimeInitiala = transform.position.y;

        // Generăm un punct de pornire aleatoriu în timp, ca să nu zboare toate 
        // păsările perfect sincronizate (să nu urce și să coboare deodată)
        offsetAleatoriu = Random.Range(0f, 100f);
    }

    private void Update()
    {
        // 1. Calculăm direcția "înainte" pe plan orizontal (ignorăm Y pentru a preveni decolarea spre spațiu)
        Vector3 directieMers = transform.forward;
        directieMers.y = 0;

        // Mișcarea efectivă în față
        transform.position += directieMers.normalized * vitezaMers * Time.deltaTime;

        // 2. Rotire constantă pe axa Y (asta creează cercul și o face să privească AUTOMAT în sensul de mers)
        transform.Rotate(Vector3.up * vitezaRotire * Time.deltaTime);

        // 3. Modificăm înălțimea (efectul de valuri sus-jos)
        Vector3 pozitieCurenta = transform.position;
        float fazaVal = Time.time * vitezaVal + offsetAleatoriu;
        pozitieCurenta.y = inaltimeInitiala + Mathf.Sin(fazaVal) * inaltimeVal;
        transform.position = pozitieCurenta;

        // 4. Detalii vizuale: Înclinăm pasarea în viraj (Z) și o aplecăm pe X când urcă/coboară
        float unghiY = transform.localEulerAngles.y;
        float unghiX = Mathf.Cos(fazaVal) * 7f; // Se apleacă ușor cu capul în jos când coboară și în sus când urcă

        // Determinăm direcția înclinării aripilor în funcție de sensul cercului (stânga sau dreapta)
        float semnInclinare = Mathf.Sign(vitezaRotire);
        float unghiZ = -inclinareAripi * semnInclinare;

        // Aplicăm rotația finală combinată
        transform.localRotation = Quaternion.Euler(unghiX, unghiY, unghiZ);
    }
}
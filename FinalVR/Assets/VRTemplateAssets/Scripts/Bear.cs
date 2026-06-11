using UnityEngine;

/// <summary>
/// Gestionează aria de detecție a ursului și controlează tranzițiile dintre stările de Patrulare și Atac.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BearDetection : MonoBehaviour
{
    private BearAI _bearAI;

    private void Awake()
    {
        // Preluarea automată a componentei de AI de pe același obiect
        _bearAI = GetComponent<BearAI>();

        // Validare de siguranță pentru prevenirea erorilor de tip NullReference
        if (_bearAI == null)
        {
            Debug.LogError($"Componenta BearAI lipsește de pe obiectul {gameObject.name}!");
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Verifică dacă obiectul care a intrat în zonă este Jucătorul
        if (other.CompareTag("Player"))
        {
            if (_bearAI != null)
            {
                // Schimbă starea ursului în Atac și îi trimite ținta
                _bearAI.TriggerAttack(other.transform);
                            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Verifică dacă obiectul care a părăsit zona este Jucătorul
        if (other.CompareTag("Player"))
        {
            if (_bearAI != null)
            {
                // Readuce ursul la comportamentul normal de patrulare
                _bearAI.TriggerPatrol();
                           }
        }
    }
}
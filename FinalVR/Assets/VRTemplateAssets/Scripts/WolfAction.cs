using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class WolfAI : MonoBehaviour
{
    [Header("Configurare Viteze pe Faze")]
    [SerializeField] private float speedPhase1 = 3.5f; // Faza 0 (Normală)
    [SerializeField] private float speedPhase2 = 5.5f; // Faza 1 (Declin - aleargă agitat)
    [SerializeField] private float speedPhase3 = 1.8f; // Faza 2 (Colaps - slăbit/lent)

    [Header("Sistem Patrulare (Waypoints)")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waypointTolerance = 1.2f;

    private NavMeshAgent _agent;
    private int _currentWaypointIndex = 0;
    private int _lastCheckedPhase = -1; // Memorează ultima fază procesată intern

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        // Sincronizează viteza inițială pe baza fazei pornite în AdvancedFaunaSystem
        UpdateSpeedBasedOnSystemPhase();
        MoveToNextWaypoint();
    }

    private void Update()
    {
        // Algoritm de patrulare ciclică
        if (!_agent.pathPending && _agent.remainingDistance <= waypointTolerance)
        {
            // Verificăm și actualizăm viteza doar când lupul își schimbă destinația
            UpdateSpeedBasedOnSystemPhase();
            MoveToNextWaypoint();
        }
    }

    /// <summary>
    /// Trite trimiterea agentului către următoarea poziție din listă.
    /// </summary>
    private void MoveToNextWaypoint()
    {
        if (waypoints.Length == 0) return;

        _agent.destination = waypoints[_currentWaypointIndex].position;
        _currentWaypointIndex = (_currentWaypointIndex + 1) % waypoints.Length;
    }

    /// <summary>
    /// Interoghează proprietatea statică din AdvancedFaunaSystem și modifică viteza la nevoie.
    /// </summary>
    private void UpdateSpeedBasedOnSystemPhase()
    {
        // Preluăm faza curentă (0, 1 sau 2) din scriptul tău manager
        int systemPhase = AdvancedFaunaSystem.CurrentPhase;

        // Dacă faza sistemului nu s-a schimbat de la ultima verificare, facem return timpuriu (optimizare)
        if (systemPhase == _lastCheckedPhase) return;

        // Alocăm viteza corespunzătoare
        switch (systemPhase)
        {
            case 0:
                _agent.speed = speedPhase1;
                break;
            case 1:
                _agent.speed = speedPhase2;
                break;
            case 2:
                _agent.speed = speedPhase3;
                break;
            default:
                _agent.speed = speedPhase1;
                break;
        }

        _lastCheckedPhase = systemPhase;
        Debug.Log($"[WolfAI] Viteza lupului a fost adaptată la {_agent.speed} m/s pentru Faza {systemPhase}.");
    }
}
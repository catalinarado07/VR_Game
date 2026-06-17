using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class WolfAI : MonoBehaviour
{
    [Header("Configurare Viteze")]
    [SerializeField] private float speedPhase1 = 3.5f;
    [SerializeField] private float speedPhase2 = 5.5f;
    [SerializeField] private float speedPhase3 = 1.8f;

    [Header("Sistem Patrulare")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float waypointTolerance = 1.0f;

    private NavMeshAgent _agent;
    private Animator _animator;
    private int _currentWaypointIndex = 0;
    private int _lastCheckedPhase = -1;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        // 1. Verificare inițială NavMesh
        if (_agent.isOnNavMesh)
        {
            Debug.Log("[WolfAI] Agentul este pe NavMesh la pornire.");
        }
        else
        {
            Debug.LogWarning("[WolfAI] Agentul NU este pe NavMesh! Încerc ancorarea forțată...");
            NavMeshHit closestHit;
            if (NavMesh.SamplePosition(transform.position, out closestHit, 5.0f, NavMesh.AllAreas))
            {
                transform.position = closestHit.position;
                _agent.enabled = true;
                Debug.Log("[WolfAI] Ancorare reușită pe poziția: " + closestHit.position);
            }
            else
            {
                Debug.LogError("[WolfAI] EROARE: Lupul este prea departe de orice suprafață NavMesh!");
            }
        }

        UpdateSpeedBasedOnSystemPhase();
        MoveToRandomPosition();
    }

    private void Update()
    {
        // Verificăm starea agentului
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;

        // Verificăm dacă faza s-a schimbat
        if (AdvancedFaunaSystem.CurrentPhase != _lastCheckedPhase)
        {
            UpdateSpeedBasedOnSystemPhase();
        }

        // Verificăm distanța
        if (!_agent.pathPending && _agent.remainingDistance <= waypointTolerance)
        {
            Debug.Log($"[WolfAI] Am ajuns la waypoint-ul {_currentWaypointIndex}, caut următorul.");
            MoveToRandomPosition();
        }

        // Animație
        if (_animator != null)
        {
            _animator.SetFloat("Speed", _agent.velocity.magnitude);
        }
    }

    private void MoveToRandomPosition()
    {
        // 1. Generăm o poziție aleatorie într-o rază de 20 de metri față de lup
        Vector3 randomDirection = Random.insideUnitSphere * 20f;
        randomDirection += transform.position;

        // 2. Căutăm cel mai apropiat punct valid de NavMesh
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, 20f, NavMesh.AllAreas))
        {
            _agent.SetDestination(hit.position);
            Debug.Log("Lupul explorează o zonă nouă: " + hit.position);
        }
    }

    private void UpdateSpeedBasedOnSystemPhase()
    {
        int systemPhase = AdvancedFaunaSystem.CurrentPhase;

        _agent.speed = systemPhase switch
        {
            1 => speedPhase2,
            2 => speedPhase3,
            _ => speedPhase1
        };

        _lastCheckedPhase = systemPhase;
        Debug.Log($"[WolfAI] Faza {systemPhase} activată. Viteza setată la: {_agent.speed}");
    }
}
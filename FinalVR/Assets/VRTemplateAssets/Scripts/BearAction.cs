using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BearAI : MonoBehaviour
{
    [Header("Detecție Player & Atac")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float detectionRadius = 12f;
    [SerializeField] private float attackRadius = 3f;
    [SerializeField] private float chaseSpeed = 5.5f;

    [Header("Sistem Patrulare Continuă")]
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float zoneTolerance = 1.2f;

    private NavMeshAgent _agent;
    private Animator _animator;
    private bool _isChasing = false;
    private bool _isAttacking = false;
    private string _currentAnimationState = "";

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        _agent.enabled = false;

        Debug.LogWarning("[BearAI] Ancorare inițială a ursului pe NavMesh...");
        NavMeshHit closestHit;

        if (NavMesh.SamplePosition(transform.position, out closestHit, 10.0f, NavMesh.AllAreas))
        {
            transform.position = closestHit.position;
            _agent.enabled = true;
        }
        else
        {
            Debug.LogError("[BearAI] EROARE: Ursul este prea departe de NavMesh!");
        }

        if (_agent.enabled)
        {
            _agent.speed = walkSpeed;
            MoveToRandomPosition();
        }
    }

    private void Update()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;

        HandleAIBehavior();
        UpdateAnimations();
    }

    private void HandleAIBehavior()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // 1. DISTANȚA E SUB 3 METRI -> ATACĂ (STĂ PE LOC ȘI SE ROTESTE)
        if (distanceToPlayer <= attackRadius)
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero; // Îi tăiem orice viteză reziduală fizică

            // Rotire spre jucător
            Vector3 direction = (playerTransform.position - transform.position).normalized;
            direction.y = 0;
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
            }
        }
        // 2. DISTANȚA E ÎNTRE 3 ȘI 12 METRI -> ALERAGĂ SPRE JUCĂTOR
        else if (distanceToPlayer > attackRadius && distanceToPlayer <= detectionRadius)
        {
            _agent.isStopped = false;
            _agent.speed = chaseSpeed;
            _agent.SetDestination(playerTransform.position);
        }
        // 3. DISTANȚA E MAI MARE DE 12 METRI -> PATRULARE LINIȘTITĂ (STILUL LUPULUI)
        else
        {
            _agent.isStopped = false;
            _agent.speed = walkSpeed;

            // Își caută punct nou doar dacă a ajuns la cel curent
            if (!_agent.pathPending && _agent.remainingDistance <= zoneTolerance)
            {
                MoveToRandomPosition();
            }
        }
    }

   
    private void UpdateAnimations()
    {
        if (_animator == null) return;

        string targetTrigger = "Idle";

        // CRITIC: Schimbăm ordinea! Verificăm INTÂI dacă ursul trebuie să atace sau dacă e oprit forțat.
        // Astfel ignorăm complet dacă `.velocity.magnitude` e mai mare de 0.1 din cauza coliziunilor.
        if (_isAttacking || _agent.isStopped)
        {
            targetTrigger = "Combat Idle";
        }
        else if (_agent.velocity.magnitude > 0.1f && !_agent.isStopped)
        {
            targetTrigger = _isChasing ? "Run Forward" : "WalkForward";
        }
        else
        {
            targetTrigger = "Idle";
        }

        // Aplicăm trigger-ul doar la schimbarea reală de stare
        if (_currentAnimationState != targetTrigger)
        {
            _animator.ResetTrigger("Idle");
            _animator.ResetTrigger("WalkForward");
            _animator.ResetTrigger("Run Forward");
            _animator.ResetTrigger("Combat Idle");

            _animator.SetTrigger(targetTrigger);
            _currentAnimationState = targetTrigger;
            Debug.Log($"[BearAI] Blocare stare nouă confirmată: {targetTrigger}");
        }
    }
    private void MoveToRandomPosition()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh || _isChasing) return;

        Vector3 randomDirection = Random.insideUnitSphere * 20f;
        randomDirection += transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, 20f, NavMesh.AllAreas))
        {
            _agent.SetDestination(hit.position);
        }
    }
}
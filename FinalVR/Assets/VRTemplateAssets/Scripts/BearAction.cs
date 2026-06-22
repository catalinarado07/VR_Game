using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class BearAI : MonoBehaviour
{
    [Header("Detecție Player & Atac")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float detectionRadius = 12f; // Raza în care te vede
    [SerializeField] private float attackRadius = 3f;    // Distanța de la care te lovește
    [SerializeField] private float chaseSpeed = 5.5f;    // Viteza când aleargă spre tine

    [Header("Sistem Patrulare Continuă")]
    [SerializeField] private float walkSpeed = 2.2f;     // Viteza constantă de plimbare
    [SerializeField] private float zoneTolerance = 1.2f; // Distanța față de punct ca să caute altul

    private NavMeshAgent _agent;
    private Animator _animator;
    private bool _isChasing = false;
    private string _currentAnimationState = "";

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        // Ancorarea inițială pe NavMesh pentru siguranță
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

        // Setăm viteza de bază pentru plimbare
        if (_agent.enabled)
        {
            _agent.speed = walkSpeed;
            MoveToRandomPosition();
        }
    }

    private void Update()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;

        // Controlul inteligenței: Jucător vs Patrulare Continuă
        HandleAIBehavior();

        // Controlul fluid al animațiilor cu CrossFade
        UpdateAnimations();
    }

private void HandleAIBehavior()
    {
        if (playerTransform == null) return;

        // 1. Calculăm distanța până la jucător
        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        // ==========================================
        // STAREA 1: URMAREȘTE / ATACĂ JUCĂTORUL
        // ==========================================
        if (distanceToPlayer <= detectionRadius)
        {
            _isChasing = true; // Ne asigurăm că reținem că suntem în mod atac

            if (distanceToPlayer <= attackRadius)
            {
                // Jucătorul e foarte aproape -> Oprim ursul pe loc și îl rotim spre player
                _agent.isStopped = true;
                
                Vector3 direction = (playerTransform.position - transform.position).normalized;
                direction.y = 0;
                if (direction != Vector3.zero)
                {
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);
                }
            }
            else
            {
                // Jucătorul e în zonă, dar la distanță -> Pornește agentul și fugi spre el
                _agent.isStopped = false;
                _agent.speed = chaseSpeed;
                _agent.SetDestination(playerTransform.position);
            }
            
            return; // ⛔ CRITIC: Oprim execuția funcției AICI. Codul de mai jos (patrularea) NU va fi citit deloc!
        }

        // ==========================================
        // STAREA 2: PATRULARE CONTINUĂ (Când player-ul e departe)
        // ==========================================
        
        // Pasul A: Dacă în cadrul trecut urmăream player-ul și tocmai l-am pierdut
        if (_isChasing)
        {
            _isChasing = false;
            _agent.isStopped = false;
            _agent.speed = walkSpeed;
            MoveToRandomPosition(); // Îi dăm o primă destinație imediat ce scapă de player
            return; // Oprim cadrul aici ca să aibă timp NavMesh-ul să proceseze noua rută
        }

        // Pasul B: Patrularea normală din dâmb în dâmb (Stilul Lupului)
        if (!_agent.pathPending && _agent.remainingDistance <= zoneTolerance)
        {
            MoveToRandomPosition();
        }
    }

    private void MoveToRandomPosition()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh || _isChasing) return;

        // Generează un punct aleatoriu pe o rază de 20 de metri (la fel ca lupul)
        Vector3 randomDirection = Random.insideUnitSphere * 20f;
        randomDirection += transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, 20f, NavMesh.AllAreas))
        {
            _agent.SetDestination(hit.position);
            Debug.Log("[BearAI] Ursul patrulează spre o nouă zonă random: " + hit.position);
        }
    }

    private void UpdateAnimations()
    {
        if (_animator == null) return;

        string targetTrigger = "Idle";

        // 1. Stabilim care este starea țintă
        if (_agent.isStopped && _isChasing)
        {
            targetTrigger = "Combat Idle";
        }
        else if (_agent.velocity.magnitude > 0.1f)
        {
            targetTrigger = _isChasing ? "Run Forward" : "WalkForward";
        }
        else
        {
            targetTrigger = "Idle";
        }

        // 2. Trimitem trigger-ul DOAR dacă s-a schimbat starea reală
        if (_currentAnimationState != targetTrigger)
        {
            // Resetăm forțat trigger-ele vechi ca să nu rămână active simultan!
            _animator.ResetTrigger("Idle");
            _animator.ResetTrigger("WalkForward");
            _animator.ResetTrigger("Run Forward");
            _animator.ResetTrigger("Combat Idle");

            // Activăm noul trigger
            _animator.SetTrigger(targetTrigger);
            _currentAnimationState = targetTrigger;
            Debug.Log($"[BearAI] Trigger activat cu succes: {targetTrigger}");
        }
    }
}
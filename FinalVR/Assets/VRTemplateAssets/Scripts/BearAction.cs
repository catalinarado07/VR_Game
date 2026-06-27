using UnityEngine;
using UnityEngine.AI;
using System.Collections;

[RequireComponent(typeof(NavMeshAgent))]
public class BearAI : MonoBehaviour
{
    [Header("Sistem Viață")]
    [SerializeField] private float maxHealth = 100f;
    private float currentHealth;

    [Header("Detecție Player & Atac")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private float detectionRadius = 12f;
    [SerializeField] private float attackRadius = 3f;
    [SerializeField] private float chaseSpeed = 5.5f;

    [Header("Sistem Atacuri")]
    [SerializeField] private float attackCooldown = 1.5f;
    private float _lastAttackTime = 0f;
    private int _attackIndex = 0;
    private static readonly string[] AttackTriggers = { "Attack1", "Attack3", "Attack5" };

    [Header("Sistem Patrulare Continuă")]
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float zoneTolerance = 1.2f;

    private NavMeshAgent _agent;
    private Animator _animator;
    private bool _isChasing = false;
    private bool _isAttacking = false;
    private string _currentAnimationState = "";
    private bool _isDead = false;

    [Header("Sunete Atac")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] attackSounds; 
    [SerializeField] private AudioClip deathSound;

    private void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponent<Animator>();
    }

    private void Start()
    {
        currentHealth = maxHealth;
        _agent.enabled = false;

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

        if (distanceToPlayer <= attackRadius)
        {
            _isAttacking = true;
            _isChasing = false;

            _agent.ResetPath();
            _agent.velocity = Vector3.zero;

            // Rotire spre jucător
            Vector3 direction = (playerTransform.position - transform.position).normalized;
            direction.y = 0;
            if (direction != Vector3.zero)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 5f);

            // Atacuri alternante cu cooldown
            if (Time.time - _lastAttackTime >= attackCooldown)
            {
                string trigger = AttackTriggers[_attackIndex];
                _attackIndex = (_attackIndex + 1) % AttackTriggers.Length;

                _animator.ResetTrigger("Attack1");
                _animator.ResetTrigger("Attack3");
                _animator.ResetTrigger("Attack5");
                _animator.SetTrigger(trigger);

                if (audioSource != null && attackSounds.Length > 0)
                {
                    AudioClip clip = attackSounds[Random.Range(0, attackSounds.Length)];
                    audioSource.PlayOneShot(clip);
                }

                _lastAttackTime = Time.time;
                Debug.Log($"[BearAI] Atac: {trigger}");
            }
        }
        else if (distanceToPlayer <= detectionRadius)
        {
            _isAttacking = false;
            _isChasing = true;

            _agent.isStopped = false;
            _agent.speed = chaseSpeed;
            _agent.SetDestination(playerTransform.position);
        }
        else
        {
            _isAttacking = false;
            _isChasing = false;

            _agent.isStopped = false;
            _agent.speed = walkSpeed;

            if (!_agent.pathPending && _agent.remainingDistance <= zoneTolerance)
                MoveToRandomPosition();
        }
    }

    private void UpdateAnimations()
    {
        if (_animator == null) return;

        // Atacurile sunt gestionate direct în HandleAIBehavior
        // Aici gestionăm doar stările de mișcare
        if (_isAttacking) return;

        string targetTrigger;

        if (_isChasing)
        {
            targetTrigger = "Run Forward";
        }
        else if (_agent.velocity.magnitude > 0.1f)
        {
            targetTrigger = "WalkForward";
        }
        else
        {
            targetTrigger = "Idle";
        }

        if (_currentAnimationState != targetTrigger)
        {
            _animator.ResetTrigger("Idle");
            _animator.ResetTrigger("WalkForward");
            _animator.ResetTrigger("Run Forward");
            _animator.ResetTrigger("Combat Idle");
            _animator.ResetTrigger("Attack1");
            _animator.ResetTrigger("Attack3");
            _animator.ResetTrigger("Attack5");

            _animator.SetTrigger(targetTrigger);
            _currentAnimationState = targetTrigger;
        }
    }

    private void MoveToRandomPosition()
    {
        if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;

        Vector3 randomDirection = Random.insideUnitSphere * 20f;
        randomDirection += transform.position;

        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, 20f, NavMesh.AllAreas))
            _agent.SetDestination(hit.position);
    }

    public void TakeDamage(float amount)
    {
        if (_isDead) return;

        currentHealth -= amount;
        Debug.Log($"[BearAI] Ursul a primit {amount} damage. Viață rămasă: {currentHealth}/{maxHealth}");

        if (currentHealth <= 0)
        {
            _isDead = true;
            StartCoroutine(DeathSequence());
        }
    }
    private IEnumerator DeathSequence()
    {
        // Oprim agentul
        _agent.isStopped = true;
        _agent.velocity = Vector3.zero;

        // Pornim animația Death
        _animator.ResetTrigger("Attack1");
        _animator.ResetTrigger("Attack3");
        _animator.ResetTrigger("Attack5");
        _animator.ResetTrigger("Run Forward");
        _animator.ResetTrigger("WalkForward");
        _animator.ResetTrigger("Idle");
        _animator.SetTrigger("Death");

        if (audioSource != null && deathSound != null)
            audioSource.PlayOneShot(deathSound);

        // Așteptăm durata animației — modifică 3f după cât durează animația ta
        yield return new WaitForSeconds(3f);

        QuestManager qManager = Object.FindFirstObjectByType<QuestManager>();
        if (qManager != null)
            qManager.CompleteQuest();

        Destroy(gameObject);
    }
}
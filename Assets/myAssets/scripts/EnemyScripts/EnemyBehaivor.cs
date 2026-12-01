
using UnityEngine;
using UnityEngine.AI;

public class EnemyBehaivor : MonoBehaviour
{
    public EnemyData enemyData;
    private Transform player;
    [Header("Combat")]
    private Spawner spawner;
    [SerializeField] private GameObject balaPrefab;
    [SerializeField] private Transform salidaPistola;
    [SerializeField] private float bulletSpeed = 30f;

    [Header("Movement")]
    [SerializeField] private NavMeshAgent agent;
    [Header("Obstacle Detection")]
    [SerializeField] private float detectionDistance = 1.5f;
    [SerializeField] private float detectionRadius = 0.4f;
    [SerializeField] private LayerMask obstacleLayers;

    private float attackTimer = 1f;
    private float attackTimerCooldown;
    private float dist;
    public void SetSpawner(Spawner spawner)
    {
        this.spawner = spawner;
    }
    public void SetBulletPrefab(GameObject balaPrefab)
    {
        this.balaPrefab = balaPrefab;
    }
    public void SetSalidaPistola(Transform salidaPistola)
    {
        this.salidaPistola = salidaPistola;
    }
    void Start()
    {
        attackTimerCooldown = attackTimer;

        if (agent == null && !enemyData.vuela)
        {
            agent = GetComponent<NavMeshAgent>();
        }
    }

    void Update()
    {
        if (attackTimerCooldown >= 0)
        {
            attackTimerCooldown -= Time.deltaTime;
        }

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject == null)
                return;

            player = playerObject.transform;
        }

        dist = Vector3.Distance(transform.position, player.position);

        if (dist > enemyData.stopRange &&
            dist < enemyData.detectRange)
        {
            if (enemyData.vuela)
            {
                MoverVolador();
            }
            else
            {
                MoverTerrestre();
            }
        }
        else if (dist <= enemyData.stopRange)
        {
            if (!enemyData.vuela && agent != null)
            {
                agent.isStopped = true;
            }

            if (enemyData.dispara)
            {
                Disparar();
            }
        }
    }

    // --------------------------------
    // MOVIMIENTO ENEMIGO VOLADOR
    // --------------------------------

    private void MoverVolador()
    {
        Vector3 direction =
            (player.position - transform.position).normalized;

        transform.rotation = Quaternion.LookRotation(direction);

        // Comprobar si existe un obstáculo delante

        bool obstacle = Physics.SphereCast(
            transform.position,
            detectionRadius,
            direction,
            out RaycastHit hit,
            detectionDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        // Si hay un obstáculo, no avanzar

        if (obstacle)
        {
            return;
        }

        // Movimiento normal

        transform.position = Vector3.MoveTowards(
            transform.position,
            player.position,
            enemyData.speed * Time.deltaTime
        );
    }

    // --------------------------------
    // MOVIMIENTO ENEMIGO TERRESTRE
    // --------------------------------

    private void MoverTerrestre()
    {
        if (agent == null || !agent.isOnNavMesh)
            return;

        agent.isStopped = false;
        agent.SetDestination(player.position);
    }

    // --------------------------------
    // DAMAGE
    // --------------------------------

    public void TakeDamage(int amount)
    {
        enemyData.vidaActual += amount;

        if (enemyData.vidaActual <= 0)
        {
            if(spawner != null)
            {
                spawner.Despawn();
            }
            Destroy(gameObject);
        }
    }

    // --------------------------------
    // SHOOTING
    // --------------------------------

    private void Disparar()
    {
        if (attackTimerCooldown > 0)
            return;

        attackTimerCooldown = attackTimer;

        if (balaPrefab == null || salidaPistola == null)
            return;

        Vector3 extraRotation = new Vector3(270f, 0f, 0f);

        Quaternion rotation =
            Quaternion.Euler(extraRotation) * salidaPistola.rotation;

        GameObject balaInstance = Instantiate(
            balaPrefab,
            salidaPistola.position,
            rotation
        );

        Rigidbody rb = balaInstance.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = salidaPistola.forward * bulletSpeed;
        }

        Destroy(balaInstance, 5f);
    }

    // --------------------------------
    // COLLISIONS
    // --------------------------------

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("bullet"))
        {
            TakeDamage(-1);
            Destroy(collision.gameObject);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (attackTimerCooldown <= 0 &&
            other.CompareTag("Player"))
        {
            attackTimerCooldown = attackTimer;

            int damage = Random.Range(
                enemyData.damageMin,
                enemyData.damageMax
            );

            other.gameObject
                .GetComponent<PlayerHealth>()
                .ChangeHealth(-damage);
        }
    }

    // --------------------------------
    // DEBUG DETECTION
    // --------------------------------

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            transform.position + transform.forward * detectionDistance,
            detectionRadius
        );

        Gizmos.DrawLine(
            transform.position,
            transform.position + transform.forward * detectionDistance
        );
    }
}

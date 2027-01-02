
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
    [SerializeField] private float bulletSpeed = 100f;

    [Header("Movement")]
    [SerializeField] private NavMeshAgent agent;

    [Header("Obstacle Detection")]
    [SerializeField] private float detectionDistance = 1.5f;
    [SerializeField] private float detectionRadius = 0.4f;
    [SerializeField] private LayerMask obstacleLayers;

    [Header("Rotation")]
    [SerializeField] private float rotationSpeed = 360f;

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

        // Evitar que el NavMeshAgent controle la rotación
        if (agent != null)
        {
            agent.updateRotation = false;
        }
    }

    void Update()
    {
        if (attackTimerCooldown > 0)
        {
            attackTimerCooldown -= Time.deltaTime;
        }

        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject == null)
            {
                Debug.LogWarning("No se encuentra ningún objeto con tag Player");
                return;
            }

            player = playerObject.transform;
        }

        dist = Vector3.Distance(transform.position, player.position);

        // Si el jugador está dentro del rango de detección
        if (dist <= enemyData.detectRange)
        {
            Debug.Log("ENEMIGO: Player detectado");

            // Girar hacia el jugador
            MirarAlJugador();

            // Si está fuera del rango de parada, perseguirlo
            if (dist > enemyData.stopRange)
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
            else
            {
                // Si está suficientemente cerca, detenerse
                if (!enemyData.vuela && agent != null)
                {
                    agent.isStopped = true;
                }

                // Atacar si puede disparar
                if (enemyData.dispara)
                {
                    Disparar();
                }
            }
        }
        else
        {
            // Si el jugador está fuera del rango, detener el movimiento terrestre
            if (!enemyData.vuela && agent != null)
            {
                agent.isStopped = true;
            }
        }
    }

    // --------------------------------
    // MIRAR AL JUGADOR
    // --------------------------------

    private void MirarAlJugador()
    {
        if (player == null)
            return;

        // Calcular dirección hacia el jugador
        Vector3 direction = player.position - transform.position;

        // Evitar inclinaciones verticales
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        // Calcular rotación objetivo
        Quaternion targetRotation =
            Quaternion.LookRotation(direction);

        // Girar progresivamente hacia el jugador
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    // --------------------------------
    // MOVIMIENTO ENEMIGO VOLADOR
    // --------------------------------

    private void MoverVolador()
    {
        Vector3 direction =
            (player.position - transform.position).normalized;

        bool obstacle = Physics.SphereCast(
            transform.position,
            detectionRadius,
            direction,
            out RaycastHit hit,
            detectionDistance,
            obstacleLayers,
            QueryTriggerInteraction.Ignore
        );

        if (obstacle)
        {
            return;
        }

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
            SFXManager.Play3D(SFXTipo.MuerteEnemigo, transform.position, 0.95f);
            if (spawner != null)
            {
                spawner.Despawn();
            }

            Destroy(gameObject);
        }
        else if (amount < 0)
        {
            SFXManager.Play3D(SFXTipo.ImpactoEnemigo, transform.position, 0.8f);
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

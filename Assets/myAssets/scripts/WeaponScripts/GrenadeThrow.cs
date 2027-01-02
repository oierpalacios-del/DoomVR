
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using System.Collections;
using System.Collections.Generic;

public class GrenadeThrow : MonoBehaviour
{
    [Header("Lanzamiento")]
    public float throwSpeed = 8f;

    [Header("Explosion")]
    public GameObject explosionPrefab;
    public float explosionRadius = 4f;
    public int explosionDamage = 3;

    [Header("Trayectoria de apuntado")]
    public int trajectorySteps = 60;
    public float trajectoryTimeStep = 0.05f;

    private XRGrabInteractable grab;
    private Rigidbody rb;
    private LineRenderer aimLine;

    private bool launched;
    private bool exploded;

    private void Awake()
    {
        grab = GetComponent<XRGrabInteractable>();
        rb = GetComponent<Rigidbody>();
        aimLine = GetComponent<LineRenderer>();

        if (aimLine != null)
        {
            aimLine.useWorldSpace = true;
            aimLine.enabled = false;
        }
    }

    private void OnEnable()
    {
        grab.activated.AddListener(ThrowGrenade);
    }

    private void OnDisable()
    {
        grab.activated.RemoveListener(ThrowGrenade);
    }

    private void Update()
    {
        if (aimLine == null)
            return;

        if (grab.isSelected && !launched)
        {
            Transform hand = grab.firstInteractorSelecting.transform;

            aimLine.enabled = true;
            DrawTrajectory(hand.forward);
        }
        else
        {
            aimLine.enabled = false;
        }
    }

    private void DrawTrajectory(Vector3 direction)
    {
        Vector3 position = transform.position;
        Vector3 velocity = direction * throwSpeed;
        Vector3 gravity = Physics.gravity;

        List<Vector3> points = new List<Vector3>();
        points.Add(position);

        for (int i = 0; i < trajectorySteps; i++)
        {
            Vector3 nextPosition =
                position +
                velocity * trajectoryTimeStep +
                0.5f * gravity *
                trajectoryTimeStep * trajectoryTimeStep;

            Vector3 movement = nextPosition - position;
            float distance = movement.magnitude;

            RaycastHit[] hits = Physics.RaycastAll(
                position,
                movement.normalized,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore
            );

            bool foundImpact = false;
            RaycastHit closestHit = new RaycastHit();
            float closestDistance = float.MaxValue;

            foreach (RaycastHit hit in hits)
            {
                // Ignorar la propia granada
                if (hit.collider.transform.IsChildOf(transform))
                    continue;

                if (hit.distance < closestDistance)
                {
                    closestDistance = hit.distance;
                    closestHit = hit;
                    foundImpact = true;
                }
            }

            if (foundImpact)
            {
                points.Add(closestHit.point);
                break;
            }

            points.Add(nextPosition);

            velocity += gravity * trajectoryTimeStep;
            position = nextPosition;
        }

        aimLine.positionCount = points.Count;
        aimLine.SetPositions(points.ToArray());
    }

    private void ThrowGrenade(ActivateEventArgs args)
    {
        if (launched || !grab.isSelected)
            return;

        var hand = args.interactorObject as IXRSelectInteractor;

        if (hand == null)
            return;

        launched = true;

        Vector3 direction = hand.transform.forward;

        if (aimLine != null)
            aimLine.enabled = false;

        grab.throwOnDetach = false;
        grab.interactionManager.SelectExit(hand, grab);
        grab.enabled = false;

        StartCoroutine(Launch(direction));
    }

    private IEnumerator Launch(Vector3 direction)
    {
        yield return null;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.linearVelocity = direction * throwSpeed;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!launched || exploded)
            return;

        exploded = true;

        Vector3 impactPoint = collision.GetContact(0).point;
        SFXManager.Play3D(SFXTipo.ExplosionGranada, impactPoint, 1f);

        // Crear las particulas de explosion
        if (explosionPrefab != null)
        {
            GameObject explosion = Instantiate(
                explosionPrefab,
                impactPoint,
                Quaternion.identity
            );

            Destroy(explosion, 3f);
        }

        // Aplicar daño a los enemigos cercanos
        Collider[] hits = Physics.OverlapSphere(
            impactPoint,
            explosionRadius
        );

        HashSet<EnemyBehaivor> damagedEnemies =
            new HashSet<EnemyBehaivor>();

        foreach (Collider hit in hits)
        {
            EnemyBehaivor enemy =
                hit.GetComponentInParent<EnemyBehaivor>();

            if (enemy != null && damagedEnemies.Add(enemy))
            {
                enemy.TakeDamage(-explosionDamage);

                Debug.Log(
                    "Granada ha dañado a: " +
                    enemy.gameObject.name
                );
            }
        }

        Destroy(gameObject);
    }
}

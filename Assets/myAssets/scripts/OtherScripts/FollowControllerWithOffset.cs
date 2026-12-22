
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;

public class FollowLeftController : MonoBehaviour
{
    [SerializeField] private Transform leftController;
    [SerializeField] private Quaternion rotationOffset = Quaternion.Euler(0, -90, 0);
    [SerializeField] private Vector3 positionOffset = Vector3.zero;

    [Header("Ignorar colisión con este objeto")]
    [SerializeField] private GameObject objetoIgnorado;

    [Header("Bloqueo de movimiento")]
    [SerializeField] private ContinuousMoveProvider moveProvider;

    private Collider[] colliders;
    private Renderer[] renderers;

    private bool isActive = false;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();

        SetShieldActive(false);
    }

    private void LateUpdate()
    {
        if (leftController == null) return;

        // Seguir la posición y rotación del mando izquierdo
        transform.position = leftController.position
            + leftController.rotation * positionOffset;

        transform.rotation = leftController.rotation * rotationOffset;

        // Leer el botón B del mando derecho
        InputDevice device =
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        bool buttonBPressed = false;

        if (device.isValid)
        {
            device.TryGetFeatureValue(
                CommonUsages.secondaryButton,
                out buttonBPressed
            );
        }

        // Activar el escudo y bloquear movimiento mientras B esté pulsado
        if (buttonBPressed != isActive)
        {
            isActive = buttonBPressed;

            // Activar o desactivar escudo
            SetShieldActive(isActive);

            // Bloquear o recuperar movimiento
            if (moveProvider != null)
            {
                moveProvider.enabled = !buttonBPressed;
            }
        }
    }

    private void SetShieldActive(bool active)
    {
        foreach (var c in colliders)
            c.enabled = active;

        // Ignorar colisión solo con el objeto asignado
        if (objetoIgnorado != null)
        {
            Collider otherCollider =
                objetoIgnorado.GetComponent<Collider>();

            if (otherCollider != null)
            {
                foreach (var c in colliders)
                {
                    Physics.IgnoreCollision(
                        c,
                        otherCollider,
                        true
                    );
                }
            }
        }

        foreach (var r in renderers)
            r.enabled = active;
    }

    private void OnDisable()
    {
        // Recuperar el movimiento si se desactiva este objeto
        if (moveProvider != null)
        {
            moveProvider.enabled = true;
        }

        isActive = false;
        SetShieldActive(false);
    }
}


using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using TMPro;

public class GrenadeInventory : MonoBehaviour
{
    [Header("Inventario")]
    public int maxGrenades = 3;
    public int currentGrenades = 3;

    [Header("Granada")]
    public GameObject grenadePrefab;

    [Header("Mano derecha")]
    public NearFarInteractor rightInteractor;
    public Transform grenadeSpawnPoint;

    [Header("HUD")]
    public TMP_Text grenadesText;

    private bool previousA;
    private bool previousB;

    private void Start()
    {
        currentGrenades = Mathf.Clamp(
            currentGrenades, 0, maxGrenades
        );

        UpdateHUD();
    }

    private void Update()
    {
        // TECLADO: PRUEBAS CON XR DEVICE SIMULATOR
        if (Keyboard.current != null)
        {
            // Y: sacar granada
            if (Keyboard.current.yKey.wasPressedThisFrame)
            {
                SpawnGrenade();
            }

            // X: guardar granada
            if (Keyboard.current.xKey.wasPressedThisFrame)
            {
                StoreGrenade();
            }
        }

        // MANDO DERECHO DE META QUEST
        UnityEngine.XR.InputDevice rightController =
            InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        if (!rightController.isValid)
        {
            previousA = false;
            previousB = false;
            return;
        }

        bool buttonA = false;
        bool buttonB = false;

        rightController.TryGetFeatureValue(
            UnityEngine.XR.CommonUsages.primaryButton,
            out buttonA
        );

        rightController.TryGetFeatureValue(
            UnityEngine.XR.CommonUsages.secondaryButton,
            out buttonB
        );

        // B: SACAR GRANADA
        if (buttonB && !previousB)
        {
            SpawnGrenade();
        }

        // A: GUARDAR GRANADA
        if (buttonA && !previousA)
        {
            StoreGrenade();
        }

        previousA = buttonA;
        previousB = buttonB;
    }

    public void SpawnGrenade()
    {
        if (currentGrenades <= 0)
        {
            Debug.Log("No quedan granadas.");
            return;
        }

        if (grenadePrefab == null ||
            rightInteractor == null ||
            grenadeSpawnPoint == null)
        {
            Debug.LogWarning(
                "Faltan referencias en GrenadeInventory."
            );
            return;
        }

        // No sacar una granada si la mano está ocupada
        if (rightInteractor.hasSelection)
            return;

        XRInteractionManager manager =
            rightInteractor.interactionManager;

        if (manager == null)
        {
            Debug.LogError(
                "No se encontró XR Interaction Manager."
            );
            return;
        }

        // Crear granada en la mano derecha
        GameObject grenade = Instantiate(
            grenadePrefab,
            grenadeSpawnPoint.position,
            grenadeSpawnPoint.rotation
        );

        XRGrabInteractable grab =
            grenade.GetComponent<XRGrabInteractable>();

        if (grab == null)
        {
            Debug.LogError(
                "La granada necesita XR Grab Interactable."
            );

            Destroy(grenade);
            return;
        }

        // Agarrar automáticamente la granada
        IXRSelectInteractor interactor = rightInteractor;
        IXRSelectInteractable interactable = grab;

        manager.SelectEnter(interactor, interactable);

        if (!grab.isSelected)
        {
            Debug.LogWarning(
                "No se pudo agarrar la granada."
            );

            Destroy(grenade);
            return;
        }

        // Restar una granada del inventario
        currentGrenades--;
        UpdateHUD();

        Debug.Log(
            "Granadas restantes: " + currentGrenades
        );
    }

    public void StoreGrenade()
    {
        if (rightInteractor == null)
            return;

        if (currentGrenades >= maxGrenades)
        {
            Debug.Log("Inventario de granadas lleno.");
            return;
        }

        // Buscar la granada que sostiene la mano derecha
        foreach (var selected in rightInteractor.interactablesSelected)
        {
            XRGrabInteractable grab =
                selected as XRGrabInteractable;

            if (grab == null)
                continue;

            GrenadeThrow grenade =
                grab.GetComponent<GrenadeThrow>();

            if (grenade == null)
                continue;

            XRInteractionManager manager =
                rightInteractor.interactionManager;

            if (manager == null)
                return;

            IXRSelectInteractor interactor = rightInteractor;
            IXRSelectInteractable interactable = grab;

            // Soltarla antes de guardarla
            manager.SelectExit(interactor, interactable);

            // Desactivar y destruir la granada física
            grenade.gameObject.SetActive(false);
            Destroy(grenade.gameObject);

            // Añadir una granada al inventario
            currentGrenades++;
            UpdateHUD();

            Debug.Log(
                "Granada guardada. Total: " +
                currentGrenades
            );

            return;
        }

        Debug.Log(
            "No tienes ninguna granada en la mano derecha."
        );
    }

    public void AddGrenade()
    {
        if (currentGrenades < maxGrenades)
        {
            currentGrenades++;
            UpdateHUD();

            Debug.Log(
                "Granada recogida. Total: " +
                currentGrenades
            );
        }
    }

    private void UpdateHUD()
    {
        if (grenadesText != null)
        {
            grenadesText.text =
                "GRANADAS       " + currentGrenades;
        }
    }
}

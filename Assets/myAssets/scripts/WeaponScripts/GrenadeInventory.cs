
using UnityEngine;
using UnityEngine.InputSystem;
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

    private void Start()
    {
        currentGrenades = Mathf.Clamp(currentGrenades, 0, maxGrenades);
        UpdateHUD();
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            SpawnGrenade();
        }

        if (Keyboard.current.xKey.wasPressedThisFrame)
        {
            StoreGrenade();
        }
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
            Debug.LogWarning("Faltan referencias en GrenadeInventory.");
            return;
        }

        if (rightInteractor.hasSelection)
            return;

        XRInteractionManager manager = rightInteractor.interactionManager;

        if (manager == null)
        {
            Debug.LogError("No se encontró XR Interaction Manager.");
            return;
        }

        GameObject grenade = Instantiate(
            grenadePrefab,
            grenadeSpawnPoint.position,
            grenadeSpawnPoint.rotation
        );

        XRGrabInteractable grab = grenade.GetComponent<XRGrabInteractable>();

        if (grab == null)
        {
            Debug.LogError("La granada necesita XR Grab Interactable.");
            Destroy(grenade);
            return;
        }

        IXRSelectInteractor interactor = rightInteractor;
        IXRSelectInteractable interactable = grab;

        manager.SelectEnter(interactor, interactable);

        if (!grab.isSelected)
        {
            Debug.LogWarning("No se pudo agarrar la granada.");
            Destroy(grenade);
            return;
        }

        currentGrenades--;
        UpdateHUD();

        Debug.Log("Granadas restantes: " + currentGrenades);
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

        // Buscar la granada agarrada por la mano derecha
        foreach (var selected in rightInteractor.interactablesSelected)
        {
            XRGrabInteractable grab = selected as XRGrabInteractable;

            if (grab == null)
                continue;

            GrenadeThrow grenade = grab.GetComponent<GrenadeThrow>();

            if (grenade == null)
                continue;

            // Soltarla del sistema XR antes de destruirla
            IXRSelectInteractor interactor = rightInteractor;
            IXRSelectInteractable interactable = grab;

            rightInteractor.interactionManager.SelectExit(
                interactor,
                interactable
            );

            // Desactivar el objeto inmediatamente
            grenade.gameObject.SetActive(false);
            Destroy(grenade.gameObject);

            currentGrenades++;
            UpdateHUD();

            Debug.Log("Granada guardada. Total: " + currentGrenades);
            return;
        }

        Debug.Log("No tienes ninguna granada en la mano derecha.");
    }

    public void AddGrenade()
    {
        if (currentGrenades < maxGrenades)
        {
            currentGrenades++;
            UpdateHUD();

            Debug.Log("Granada recogida. Total: " + currentGrenades);
        }
    }

    private void UpdateHUD()
    {
        if (grenadesText != null)
        {
            grenadesText.text = "GRANADAS       " + currentGrenades;
        }
    }
}

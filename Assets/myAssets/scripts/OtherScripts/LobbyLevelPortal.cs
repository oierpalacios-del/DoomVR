using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public class LobbyLevelPortal : MonoBehaviour
{
    [Header("Configuración del Nivel")]
    public string nombreNivel = "Fuente de Energía";
    public string nombreEscena = "Nivel_FuenteEnergia";
    public bool desbloqueado = true;

    private TeleportationAnchor anchor;

    private void Awake()
    {
        anchor = GetComponent<TeleportationAnchor>();
    }

    private void OnEnable()
    {
        if (anchor != null)
            anchor.teleporting.AddListener(AlTeletransportarse);
    }

    private void OnDisable()
    {
        if (anchor != null)
            anchor.teleporting.RemoveListener(AlTeletransportarse);
    }

    private void AlTeletransportarse(TeleportingEventArgs args)
    {
        if (!desbloqueado)
        {
            Debug.Log($"[Anti-Viruz] El nivel '{nombreNivel}' aún está bloqueado.");
            return;
        }

        if (!string.IsNullOrEmpty(nombreEscena) && Application.CanStreamedLevelBeLoaded(nombreEscena))
        {
            SceneManager.LoadScene(nombreEscena);
        }
        else
        {
            Debug.LogWarning($"[Anti-Viruz] La escena '{nombreEscena}' no está añadida en Build Settings.");
        }
    }
}
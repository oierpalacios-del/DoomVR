using UnityEngine;

public static class LobbyProgression
{
    private const string CLAVE_NIVEL = "Lobby_NivelDesbloqueado";

    public static int NivelDesbloqueado
    {
        get => Mathf.Max(1, PlayerPrefs.GetInt(CLAVE_NIVEL, 1));
        private set
        {
            PlayerPrefs.SetInt(CLAVE_NIVEL, Mathf.Max(1, value));
            PlayerPrefs.Save();
        }
    }

    public static bool EstaDesbloqueado(int indiceNivel)
    {
        return indiceNivel <= NivelDesbloqueado;
    }

    public static void DesbloquearSiguiente(int indiceActual)
    {
        int siguiente = indiceActual + 1;
        if (siguiente > NivelDesbloqueado)
        {
            NivelDesbloqueado = siguiente;
        }
    }

    public static void DesbloquearHasta(int indiceNivel)
    {
        if (indiceNivel > NivelDesbloqueado)
        {
            NivelDesbloqueado = indiceNivel;
        }
    }

    public static void ResetearProgreso()
    {
        NivelDesbloqueado = 1;
    }
}

using System.Collections.Generic;
using UnityEngine;

public enum SFXTipo
{
    DisparoPistola,
    DisparoRifle,
    AgarrarArma,
    SoltarArma,
    ImpactoEnemigo,
    MuerteEnemigo,
    ExplosionGranada,
    BloqueoEscudo,
    DanoJugador,
    MuerteJugador,
    PortalTick,
    PortalTP,
    LootPickup,
    UIClick
}

public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Clips (Opcional: si están vacíos se cargan desde Resources/SFX)")]
    public AudioClip disparoPistola;
    public AudioClip disparoRifle;
    public AudioClip agarrarArma;
    public AudioClip soltarArma;
    public AudioClip impactoEnemigo;
    public AudioClip muerteEnemigo;
    public AudioClip explosionGranada;
    public AudioClip bloqueoEscudo;
    public AudioClip danoJugador;
    public AudioClip muerteJugador;
    public AudioClip portalTick;
    public AudioClip portalTP;
    public AudioClip lootPickup;
    public AudioClip uiClick;

    [Header("Pool 3D")]
    public int tamanoPool3D = 10;
    public float distanciaMin3D = 1.5f;
    public float distanciaMax3D = 32f;

    private readonly Dictionary<SFXTipo, AudioClip> clips = new Dictionary<SFXTipo, AudioClip>();
    private AudioSource source2D;
    private AudioSource[] pool3D;
    private int idxPool = 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCrear()
    {
        if (Instance != null)
            return;

        GameObject go = new GameObject("SFXManager");
        go.AddComponent<SFXManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InicializarSources();
        RegistrarClips();
    }

    private void InicializarSources()
    {
        source2D = gameObject.AddComponent<AudioSource>();
        source2D.playOnAwake = false;
        source2D.spatialBlend = 0f;

        pool3D = new AudioSource[Mathf.Max(4, tamanoPool3D)];
        for (int i = 0; i < pool3D.Length; i++)
        {
            GameObject child = new GameObject($"SFX_3D_{i}");
            child.transform.SetParent(transform, false);
            AudioSource s = child.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = distanciaMin3D;
            s.maxDistance = distanciaMax3D;
            pool3D[i] = s;
        }
    }

    private void RegistrarClips()
    {
        clips.Clear();
        Registrar(SFXTipo.DisparoPistola, disparoPistola, "SFX/sfx_disparo_pistola");
        Registrar(SFXTipo.DisparoRifle, disparoRifle, "SFX/sfx_disparo_rifle");
        Registrar(SFXTipo.AgarrarArma, agarrarArma, "SFX/sfx_agarrar_arma");
        Registrar(SFXTipo.SoltarArma, soltarArma, "SFX/sfx_soltar_arma");
        Registrar(SFXTipo.ImpactoEnemigo, impactoEnemigo, "SFX/sfx_impacto_enemigo");
        Registrar(SFXTipo.MuerteEnemigo, muerteEnemigo, "SFX/sfx_muerte_enemigo");
        Registrar(SFXTipo.ExplosionGranada, explosionGranada, "SFX/sfx_explosion_granada");
        Registrar(SFXTipo.BloqueoEscudo, bloqueoEscudo, "SFX/sfx_bloqueo_escudo");
        Registrar(SFXTipo.DanoJugador, danoJugador, "SFX/sfx_dano_jugador");
        Registrar(SFXTipo.MuerteJugador, muerteJugador, "SFX/sfx_muerte_jugador");
        Registrar(SFXTipo.PortalTick, portalTick, "SFX/sfx_portal_tick");
        Registrar(SFXTipo.PortalTP, portalTP, "SFX/sfx_portal_tp");
        Registrar(SFXTipo.LootPickup, lootPickup, "SFX/sfx_loot_pickup");
        Registrar(SFXTipo.UIClick, uiClick, "SFX/sfx_ui_click");
    }

    private void Registrar(SFXTipo tipo, AudioClip manual, string resourcePath)
    {
        AudioClip clip = manual != null ? manual : Resources.Load<AudioClip>(resourcePath);
        if (clip != null)
            clips[tipo] = clip;
    }

    public static void Play2D(SFXTipo tipo, float volumeScale = 1f, float pitchJitter = 0.03f)
    {
        if (Instance == null || !Instance.clips.TryGetValue(tipo, out AudioClip clip) || clip == null)
            return;

        float vol = Mathf.Clamp01(volumeScale) * PauseMenuVR.SFXVolume;
        if (vol <= 0.001f)
            return;

        Instance.source2D.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        Instance.source2D.PlayOneShot(clip, vol);
    }

    public static void Play3D(SFXTipo tipo, Vector3 position, float volumeScale = 1f, float pitchJitter = 0.05f)
    {
        if (Instance == null || !Instance.clips.TryGetValue(tipo, out AudioClip clip) || clip == null)
            return;

        float vol = Mathf.Clamp01(volumeScale) * PauseMenuVR.SFXVolume;
        if (vol <= 0.001f)
            return;

        AudioSource src = Instance.pool3D[Instance.idxPool];
        Instance.idxPool = (Instance.idxPool + 1) % Instance.pool3D.Length;

        src.transform.position = position;
        src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        src.volume = vol;
        src.clip = clip;
        src.Play();
    }
}

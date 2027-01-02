using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;

public class PauseMenuVR : MonoBehaviour
{
    [Header("Escena Lobby")]
    public string nombreEscenaLobby = "Asier";

    [Header("Posición del Menú frente al Jugador")]
    public float distanciaCamara = 1.6f;
    public float offsetVertical = -0.05f;
    public float escalaCanvas = 0.002f;

    [Header("Colores UI")]
    public Color colorFondo = new Color(0.05f, 0.08f, 0.14f, 0.94f);
    public Color colorBorde = new Color(0f, 0.85f, 1f, 1f);
    public Color colorBoton = new Color(0.10f, 0.18f, 0.28f, 1f);
    public Color colorBotonActivo = new Color(0f, 0.65f, 0.85f, 1f);
    public Color colorTexto = Color.white;

    private const string PREF_MASTER_VOL = "DoomVR_Volumen";
    private const string PREF_MUSIC_VOL = "DoomVR_VolumenMusica";
    private const string PREF_SFX_VOL = "DoomVR_VolumenSFX";
    private const string PREF_MASTER_MUTE = "DoomVR_MuteMaster";
    private const string PREF_MUSIC_MUTE = "DoomVR_MuteMusica";
    private const string PREF_SFX_MUTE = "DoomVR_MuteSFX";
    private const string PREF_CALIDAD = "DoomVR_Calidad";

    // Acceso global para scripts de música/SFX y bloqueo durante pausa
    public static bool EstaPausado { get; private set; } = false;
    public static float MasterVolume { get; private set; } = 1f;
    public static float MusicVolume { get; private set; } = 1f;
    public static float SFXVolume { get; private set; } = 1f;

    private float masterSliderVal = 1f;
    private float musicSliderVal = 1f;
    private float sfxSliderVal = 1f;
    private bool masterMute = false;
    private bool musicMute = false;
    private bool sfxMute = false;

    private GameObject canvasGO;
    private GameObject panelPrincipal;
    private GameObject panelAjustes;

    private Slider sliderMaster;
    private Slider sliderMusic;
    private Slider sliderSFX;
    private Toggle toggleMasterMute;
    private Toggle toggleMusicMute;
    private Toggle toggleSFXMute;
    private TMP_Text txtMasterVal;
    private TMP_Text txtMusicVal;
    private TMP_Text txtSFXVal;
    private Button[] botonesCalidad;

    private bool pausado = false;
    private bool comboPresionadoAntes = false;
    private int nivelCalidadActual = 1;

    private UniversalRenderPipelineAsset urpAsset;
    private float origRenderScale = 1f;
    private int origMsaa = 4;
    private float origShadowDistance = 40f;
    private int origMipmapLimit = 0;
    private float origLodBias = 1f;
    private AnisotropicFiltering origAniso = AnisotropicFiltering.Enable;
    private bool origGuardado = false;

    private ContinuousMoveProvider moveProvider;
    private SnapTurnProvider snapTurnProvider;
    private ContinuousTurnProvider continuousTurnProvider;
    private PlayerMovement playerMovement;

    private float prevMoveSpeed = 2f;
    private bool prevSnapEnabled = true;
    private bool prevContEnabled = true;
    private bool prevPmEnabled = true;
    private bool locomocionBloqueada = false;

    private TMP_FontAsset fontAsset;
    private Sprite spriteCirculo;

    private void Awake()
    {
        fontAsset = TMP_Settings.defaultFontAsset;
        spriteCirculo = CrearSpriteCirculo(64);
        AsegurarEventSystem();
        AplicarAjustesGuardados();
        BuscarComponentesJugador();
        CrearUI();
        canvasGO.SetActive(false);
    }

    private Sprite CrearSpriteCirculo(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r;
                float dy = y + 0.5f - r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((r - 1f - d) * 1.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private void AsegurarEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
            return;

        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<XRUIInputModule>();
    }

    private void OnDisable()
    {
        if (pausado)
        {
            EstablecerPausa(false);
        }
    }

    private void OnDestroy()
    {
        if (pausado)
        {
            EstaPausado = false;
            Time.timeScale = 1f;
        }
        RestaurarURPOriginal();
    }

    private void Update()
    {
        bool toggleSolicitado = false;

        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame))
        {
            toggleSolicitado = true;
        }

        UnityEngine.XR.InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        if (leftHand.isValid)
        {
            bool stickClick = false;
            bool gripClick = false;
            leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxisClick, out stickClick);
            leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.gripButton, out gripClick);

            bool comboAhora = stickClick && gripClick;
            if (comboAhora && !comboPresionadoAntes)
            {
                toggleSolicitado = true;
            }
            comboPresionadoAntes = comboAhora;
        }
        else
        {
            comboPresionadoAntes = false;
        }

        if (toggleSolicitado)
        {
            if (pausado && panelAjustes != null && panelAjustes.activeSelf)
            {
                MostrarPanelPrincipal();
            }
            else
            {
                EstablecerPausa(!pausado);
            }
        }
    }

    public void EstablecerPausa(bool activar)
    {
        pausado = activar;
        EstaPausado = activar;
        Time.timeScale = pausado ? 0f : 1f;

        if (pausado)
        {
            BuscarComponentesJugador();
            BloquearLocomocion(true);
            PosicionarFrenteAlJugador();
            MostrarPanelPrincipal();
            canvasGO.SetActive(true);
        }
        else
        {
            canvasGO.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            BloquearLocomocion(false);
        }
    }

    public void Continuar()
    {
        EstablecerPausa(false);
    }

    public void ReiniciarNivel()
    {
        EstablecerPausa(false);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void VolverALobby()
    {
        EstablecerPausa(false);
        if (!string.IsNullOrEmpty(nombreEscenaLobby) && Application.CanStreamedLevelBeLoaded(nombreEscenaLobby))
        {
            SceneManager.LoadScene(nombreEscenaLobby);
        }
        else
        {
            Debug.LogWarning($"[PauseMenuVR] La escena '{nombreEscenaLobby}' no está en Build Settings.");
        }
    }

    public void MostrarPanelAjustes()
    {
        if (panelPrincipal != null) panelPrincipal.SetActive(false);
        if (panelAjustes != null) panelAjustes.SetActive(true);
        RefrescarUIajustes();
    }

    public void MostrarPanelPrincipal()
    {
        if (panelPrincipal != null) panelPrincipal.SetActive(true);
        if (panelAjustes != null) panelAjustes.SetActive(false);
    }

    private void BuscarComponentesJugador()
    {
        if (moveProvider == null) moveProvider = FindAnyObjectByType<ContinuousMoveProvider>();
        if (snapTurnProvider == null) snapTurnProvider = FindAnyObjectByType<SnapTurnProvider>();
        if (continuousTurnProvider == null) continuousTurnProvider = FindAnyObjectByType<ContinuousTurnProvider>();
        if (playerMovement == null) playerMovement = FindAnyObjectByType<PlayerMovement>();
    }

    private void BloquearLocomocion(bool bloquear)
    {
        if (bloquear)
        {
            if (locomocionBloqueada) return;
            locomocionBloqueada = true;

            if (playerMovement != null) { prevPmEnabled = playerMovement.enabled; playerMovement.enabled = false; }
            if (moveProvider != null) { prevMoveSpeed = moveProvider.moveSpeed; moveProvider.moveSpeed = 0f; }
            if (snapTurnProvider != null) { prevSnapEnabled = snapTurnProvider.enabled; snapTurnProvider.enabled = false; }
            if (continuousTurnProvider != null) { prevContEnabled = continuousTurnProvider.enabled; continuousTurnProvider.enabled = false; }
        }
        else
        {
            locomocionBloqueada = false;

            if (moveProvider != null) moveProvider.moveSpeed = prevMoveSpeed;
            if (playerMovement != null) playerMovement.enabled = prevPmEnabled;
            if (snapTurnProvider != null) snapTurnProvider.enabled = prevSnapEnabled;
            if (continuousTurnProvider != null) continuousTurnProvider.enabled = prevContEnabled;
        }
    }

    private void PosicionarFrenteAlJugador()
    {
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        if (cam == null)
        {
            XROrigin origin = FindAnyObjectByType<XROrigin>();
            cam = origin != null && origin.Camera != null ? origin.Camera.transform : transform;
        }

        Vector3 forwardHorizontal = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
        if (forwardHorizontal.sqrMagnitude < 0.001f)
            forwardHorizontal = Vector3.forward;

        Vector3 pos = cam.position + forwardHorizontal * distanciaCamara + Vector3.up * offsetVertical;
        canvasGO.transform.position = pos;
        canvasGO.transform.rotation = Quaternion.LookRotation(forwardHorizontal, Vector3.up);
    }

    private void AplicarAjustesGuardados()
    {
        masterSliderVal = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_MASTER_VOL, 1f));
        musicSliderVal = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_MUSIC_VOL, 1f));
        sfxSliderVal = Mathf.Clamp01(PlayerPrefs.GetFloat(PREF_SFX_VOL, 1f));
        masterMute = PlayerPrefs.GetInt(PREF_MASTER_MUTE, 0) == 1;
        musicMute = PlayerPrefs.GetInt(PREF_MUSIC_MUTE, 0) == 1;
        sfxMute = PlayerPrefs.GetInt(PREF_SFX_MUTE, 0) == 1;

        AplicarAudio();

        urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urpAsset != null && !origGuardado)
        {
            origRenderScale = urpAsset.renderScale;
            origMsaa = urpAsset.msaaSampleCount;
            origShadowDistance = urpAsset.shadowDistance;
            origMipmapLimit = QualitySettings.globalTextureMipmapLimit;
            origLodBias = QualitySettings.lodBias;
            origAniso = QualitySettings.anisotropicFiltering;
            origGuardado = true;
        }

        nivelCalidadActual = Mathf.Clamp(PlayerPrefs.GetInt(PREF_CALIDAD, 1), 0, 2);
        AplicarPresetGraficos(nivelCalidadActual);
    }

    private void AplicarAudio()
    {
        MasterVolume = masterMute ? 0f : masterSliderVal;
        MusicVolume = musicMute ? 0f : musicSliderVal;
        SFXVolume = sfxMute ? 0f : sfxSliderVal;

        AudioListener.volume = MasterVolume;

        // Aplicar música directamente al Orquestrador si existe en la escena
        Orquestrador orq = FindAnyObjectByType<Orquestrador>();
        if (orq != null && orq.audios != null)
        {
            for (int i = 0; i < orq.audios.Length; i++)
            {
                if (orq.audios[i] != null)
                    orq.audios[i].volume = MusicVolume;
            }
        }
    }

    private void RestaurarURPOriginal()
    {
        if (!origGuardado || urpAsset == null)
            return;

        urpAsset.renderScale = origRenderScale;
        urpAsset.msaaSampleCount = origMsaa;
        urpAsset.shadowDistance = origShadowDistance;
        QualitySettings.globalTextureMipmapLimit = origMipmapLimit;
        QualitySettings.lodBias = origLodBias;
        QualitySettings.anisotropicFiltering = origAniso;
    }

    private void AplicarPresetGraficos(int preset)
    {
        if (urpAsset == null)
            urpAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        switch (preset)
        {
            case 0: // Bajo (máximo rendimiento Quest)
                if (urpAsset != null)
                {
                    urpAsset.renderScale = 0.7f;
                    urpAsset.msaaSampleCount = 1;
                    urpAsset.shadowDistance = 12f;
                }
                QualitySettings.globalTextureMipmapLimit = 1;
                QualitySettings.lodBias = 0.7f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                break;

            case 1: // Medio (equilibrado)
                if (urpAsset != null)
                {
                    urpAsset.renderScale = 0.9f;
                    urpAsset.msaaSampleCount = 2;
                    urpAsset.shadowDistance = 28f;
                }
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.lodBias = 1.2f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                break;

            default: // Alto (máxima nitidez)
                if (urpAsset != null)
                {
                    urpAsset.renderScale = 1.0f;
                    urpAsset.msaaSampleCount = 4;
                    urpAsset.shadowDistance = 50f;
                }
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.lodBias = 2.0f;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                break;
        }
    }

    private void GuardarYRefrescarAudio()
    {
        PlayerPrefs.SetFloat(PREF_MASTER_VOL, masterSliderVal);
        PlayerPrefs.SetFloat(PREF_MUSIC_VOL, musicSliderVal);
        PlayerPrefs.SetFloat(PREF_SFX_VOL, sfxSliderVal);
        PlayerPrefs.SetInt(PREF_MASTER_MUTE, masterMute ? 1 : 0);
        PlayerPrefs.SetInt(PREF_MUSIC_MUTE, musicMute ? 1 : 0);
        PlayerPrefs.SetInt(PREF_SFX_MUTE, sfxMute ? 1 : 0);
        PlayerPrefs.Save();

        AplicarAudio();
        RefrescarLabelsAudio();
    }

    private void RefrescarLabelsAudio()
    {
        if (txtMasterVal != null)
            txtMasterVal.text = masterMute ? "OFF" : $"{Mathf.RoundToInt(masterSliderVal * 100f)}%";
        if (txtMusicVal != null)
            txtMusicVal.text = musicMute ? "OFF" : $"{Mathf.RoundToInt(musicSliderVal * 100f)}%";
        if (txtSFXVal != null)
            txtSFXVal.text = sfxMute ? "OFF" : $"{Mathf.RoundToInt(sfxSliderVal * 100f)}%";
    }

    private void CambiarCalidad(int indicePreset)
    {
        nivelCalidadActual = Mathf.Clamp(indicePreset, 0, 2);
        AplicarPresetGraficos(nivelCalidadActual);
        PlayerPrefs.SetInt(PREF_CALIDAD, nivelCalidadActual);
        PlayerPrefs.Save();
        RefrescarUIajustes();
    }

    private void RefrescarUIajustes()
    {
        if (sliderMaster != null) sliderMaster.SetValueWithoutNotify(masterSliderVal);
        if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(musicSliderVal);
        if (sliderSFX != null) sliderSFX.SetValueWithoutNotify(sfxSliderVal);
        if (toggleMasterMute != null) toggleMasterMute.SetIsOnWithoutNotify(!masterMute);
        if (toggleMusicMute != null) toggleMusicMute.SetIsOnWithoutNotify(!musicMute);
        if (toggleSFXMute != null) toggleSFXMute.SetIsOnWithoutNotify(!sfxMute);
        RefrescarLabelsAudio();

        if (botonesCalidad != null && botonesCalidad.Length == 3)
        {
            for (int i = 0; i < 3; i++)
            {
                Image img = botonesCalidad[i].GetComponent<Image>();
                if (img != null)
                    img.color = (i == nivelCalidadActual) ? colorBotonActivo : colorBoton;
            }
        }
    }

    private void CrearUI()
    {
        canvasGO = new GameObject("Canvas_MenuPausa_VR");
        canvasGO.transform.SetParent(transform, false);

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 50;

        RectTransform crt = canvasGO.GetComponent<RectTransform>();
        crt.sizeDelta = new Vector2(620f, 780f);
        canvasGO.transform.localScale = Vector3.one * escalaCanvas;

        canvasGO.AddComponent<GraphicRaycaster>();
        canvasGO.AddComponent<TrackedDeviceGraphicRaycaster>();

        // Panel Principal
        panelPrincipal = CrearPanelBase("Panel_Principal", crt, 520f, 480f);
        CrearTexto(panelPrincipal.transform, "Titulo", "PAUSA", 42f, FontStyles.Bold, colorBorde, new Vector2(0f, 170f), new Vector2(440f, 64f));

        CrearBoton(panelPrincipal.transform, "Btn_Continuar", "CONTINUAR", new Vector2(0f, 75f), new Vector2(360f, 62f), colorBotonActivo, Continuar);
        CrearBoton(panelPrincipal.transform, "Btn_Reiniciar", "REINICIAR NIVEL", new Vector2(0f, -5f), new Vector2(360f, 62f), colorBoton, ReiniciarNivel);
        CrearBoton(panelPrincipal.transform, "Btn_Lobby", "VOLVER A LA LOBBY", new Vector2(0f, -85f), new Vector2(360f, 62f), colorBoton, VolverALobby);
        CrearBoton(panelPrincipal.transform, "Btn_Ajustes", "AJUSTES", new Vector2(0f, -165f), new Vector2(360f, 62f), colorBoton, MostrarPanelAjustes);

        // Panel Ajustes
        panelAjustes = CrearPanelBase("Panel_Ajustes", crt, 600f, 760f);
        CrearTexto(panelAjustes.transform, "Titulo_Ajustes", "AJUSTES", 36f, FontStyles.Bold, colorBorde, new Vector2(0f, 326f), new Vector2(460f, 52f));

        // Audio: Master, Música y SFX con checkbox de activo/apagado
        CrearTexto(panelAjustes.transform, "Lbl_Audio", "AUDIO", 20f, FontStyles.Bold, colorBorde, new Vector2(0f, 272f), new Vector2(520f, 30f));

        CrearFilaAudio(
            panelAjustes.transform, "Master", "Master", 220f,
            out sliderMaster, out toggleMasterMute, out txtMasterVal,
            v => { masterSliderVal = v; GuardarYRefrescarAudio(); },
            activo => { masterMute = !activo; GuardarYRefrescarAudio(); }
        );
        CrearFilaAudio(
            panelAjustes.transform, "Music", "Música", 160f,
            out sliderMusic, out toggleMusicMute, out txtMusicVal,
            v => { musicSliderVal = v; GuardarYRefrescarAudio(); },
            activo => { musicMute = !activo; GuardarYRefrescarAudio(); }
        );
        CrearFilaAudio(
            panelAjustes.transform, "SFX", "Efectos (SFX)", 100f,
            out sliderSFX, out toggleSFXMute, out txtSFXVal,
            v => { sfxSliderVal = v; GuardarYRefrescarAudio(); },
            activo => { sfxMute = !activo; GuardarYRefrescarAudio(); }
        );

        // Gráficos
        CrearTexto(panelAjustes.transform, "Lbl_Graficos", "GRÁFICOS", 20f, FontStyles.Bold, colorBorde, new Vector2(0f, 32f), new Vector2(460f, 30f));
        botonesCalidad = new Button[3];
        botonesCalidad[0] = CrearBoton(panelAjustes.transform, "Btn_Bajo", "BAJO", new Vector2(-150f, -18f), new Vector2(130f, 48f), colorBoton, () => CambiarCalidad(0));
        botonesCalidad[1] = CrearBoton(panelAjustes.transform, "Btn_Medio", "MEDIO", new Vector2(0f, -18f), new Vector2(130f, 48f), colorBoton, () => CambiarCalidad(1));
        botonesCalidad[2] = CrearBoton(panelAjustes.transform, "Btn_Alto", "ALTO", new Vector2(150f, -18f), new Vector2(130f, 48f), colorBoton, () => CambiarCalidad(2));

        // Resumen de Controles
        CrearTexto(panelAjustes.transform, "Lbl_Controles", "RESUMEN DE CONTROLES", 20f, FontStyles.Bold, colorBorde, new Vector2(0f, -84f), new Vector2(520f, 30f));
        string resumen =
            "• Joystick Izq.: Moverse (pulsar = Sprint)\n" +
            "• Joystick Izq. + Grip: Abrir/Cerrar Pausa\n" +
            "• Trigger Der.: Disparar\n" +
            "• Grip: Agarrar arma / escudo\n" +
            "• Botón Prim./Sec.: Granadas / utilidades\n" +
            "• Escape / P (Editor): Pausa";
        TMP_Text txtResumen = CrearTexto(panelAjustes.transform, "Txt_Resumen", resumen, 18f, FontStyles.Normal, colorTexto, new Vector2(0f, -180f), new Vector2(500f, 155f));
        txtResumen.alignment = TextAlignmentOptions.Left;

        // Volver
        CrearBoton(panelAjustes.transform, "Btn_Volver", "VOLVER", new Vector2(0f, -310f), new Vector2(260f, 54f), colorBotonActivo, MostrarPanelPrincipal);
        panelAjustes.SetActive(false);
    }

    private void CrearFilaAudio(
        Transform padre,
        string id,
        string etiqueta,
        float y,
        out Slider slider,
        out Toggle toggleActivo,
        out TMP_Text txtValor,
        UnityEngine.Events.UnityAction<float> onSlider,
        UnityEngine.Events.UnityAction<bool> onToggle)
    {
        TMP_Text lbl = CrearTexto(padre, $"Lbl_{id}", etiqueta, 19f, FontStyles.Bold, colorTexto, new Vector2(-190f, y), new Vector2(150f, 34f));
        lbl.alignment = TextAlignmentOptions.Left;

        slider = CrearSlider(padre, $"Slider_{id}", new Vector2(10f, y), new Vector2(240f, 32f));
        slider.onValueChanged.AddListener(onSlider);

        txtValor = CrearTexto(padre, $"Val_{id}", "100%", 18f, FontStyles.Normal, colorTexto, new Vector2(170f, y), new Vector2(64f, 34f));

        toggleActivo = CrearCheckbox(padre, $"Toggle_{id}", new Vector2(236f, y), new Vector2(32f, 32f));
        toggleActivo.onValueChanged.AddListener(onToggle);
    }

    private Toggle CrearCheckbox(Transform padre, string nombre, Vector2 pos, Vector2 tam)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;

        Image bg = go.AddComponent<Image>();
        bg.color = new Color(0.14f, 0.2f, 0.28f, 1f);

        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = colorBorde;
        outline.effectDistance = new Vector2(2f, -2f);

        GameObject check = new GameObject("Checkmark");
        check.transform.SetParent(go.transform, false);
        RectTransform crt = check.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.18f, 0.18f);
        crt.anchorMax = new Vector2(0.82f, 0.82f);
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;

        Image cImg = check.AddComponent<Image>();
        cImg.color = colorBorde;

        Toggle toggle = go.AddComponent<Toggle>();
        toggle.targetGraphic = bg;
        toggle.graphic = cImg;
        toggle.isOn = true;
        return toggle;
    }

    private GameObject CrearPanelBase(string nombre, Transform padre, float ancho, float alto)
    {
        GameObject panel = new GameObject(nombre);
        panel.transform.SetParent(padre, false);

        RectTransform rt = panel.AddComponent<RectTransform>();
        rt.sizeDelta = new Vector2(ancho, alto);

        Image bg = panel.AddComponent<Image>();
        bg.color = colorFondo;

        Outline outline = panel.AddComponent<Outline>();
        outline.effectColor = colorBorde;
        outline.effectDistance = new Vector2(3f, -3f);

        return panel;
    }

    private TMP_Text CrearTexto(Transform padre, string nombre, string texto, float size, FontStyles style, Color col, Vector2 pos, Vector2 tam)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;

        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (fontAsset != null) tmp.font = fontAsset;
        tmp.text = texto;
        tmp.fontSize = size;
        tmp.fontStyle = style;
        tmp.color = col;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CrearBoton(Transform padre, string nombre, string etiqueta, Vector2 pos, Vector2 tam, Color colFondo, UnityEngine.Events.UnityAction accion)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;

        Image img = go.AddComponent<Image>();
        img.color = colFondo;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() => SFXManager.Play2D(SFXTipo.UIClick, 0.7f));
        btn.onClick.AddListener(accion);

        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        btn.colors = cb;

        CrearTexto(go.transform, "Label", etiqueta, 22f, FontStyles.Bold, colorTexto, Vector2.zero, tam);
        return btn;
    }

    private Slider CrearSlider(Transform padre, string nombre, Vector2 pos, Vector2 tam)
    {
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);

        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;

        Slider slider = go.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        GameObject bg = new GameObject("Background");
        bg.transform.SetParent(go.transform, false);
        RectTransform bgRt = bg.AddComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.35f);
        bgRt.anchorMax = new Vector2(1f, 0.65f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0.18f, 0.24f, 0.32f, 1f);

        GameObject fillArea = new GameObject("Fill Area");
        fillArea.transform.SetParent(go.transform, false);
        RectTransform faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.35f);
        faRt.anchorMax = new Vector2(1f, 0.65f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        GameObject fill = new GameObject("Fill");
        fill.transform.SetParent(fillArea.transform, false);
        RectTransform fRt = fill.AddComponent<RectTransform>();
        fRt.sizeDelta = Vector2.zero;
        Image fImg = fill.AddComponent<Image>();
        fImg.color = colorBorde;

        GameObject handleArea = new GameObject("Handle Slide Area");
        handleArea.transform.SetParent(go.transform, false);
        RectTransform haRt = handleArea.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero;
        haRt.anchorMax = Vector2.one;
        haRt.offsetMin = Vector2.zero;
        haRt.offsetMax = Vector2.zero;

        GameObject handle = new GameObject("Handle");
        handle.transform.SetParent(handleArea.transform, false);
        RectTransform hRt = handle.AddComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0.5f, 0.5f);
        hRt.anchorMax = new Vector2(0.5f, 0.5f);
        hRt.sizeDelta = new Vector2(26f, 26f);
        Image hImg = handle.AddComponent<Image>();
        hImg.sprite = spriteCirculo;
        hImg.color = Color.white;
        hImg.preserveAspect = true;

        slider.fillRect = fRt;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        return slider;
    }
}

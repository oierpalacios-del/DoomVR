using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

public class LobbyLevelPortal : MonoBehaviour
{
    public enum TipoDestino
    {
        TeletransporteLocal,
        CargarEscena
    }

    [Header("Configuración del Nivel")]
    [Min(1)] public int indiceNivel = 1;
    public string nombreNivel = "1. Fuente de Energía";
    [Tooltip("Actívalo en el Inspector para probar este portal aunque no esté desbloqueado en PlayerPrefs")]
    public bool forzarDesbloqueado = false;

    [Header("Destino")]
    public TipoDestino tipoDestino = TipoDestino.CargarEscena;
    [Tooltip("Punto destino si el modo es TeletransporteLocal")]
    public Transform destinoLocal;
    [Tooltip("Nombre de la escena (en Build Settings) si el modo es CargarEscena")]
    public string nombreEscena = "Nivel_PSU";
    [Tooltip("Opcional: se busca automáticamente si se deja vacío")]
    public Transform xrOrigin;

    [Header("Activación")]
    [Min(0.5f)] public float tiempoActivacion = 3f;
    [Min(0.2f)] public float radioActivacion = 0.85f;
    [Min(0.5f)] public float alturaActivacion = 2.5f;

    [Header("Visuales (Opcionales: se autodetectan)")]
    public Renderer anilloRenderer;
    public TMP_Text etiquetaTexto;
    public ParticleSystem particulasActivas;
    public GameObject cilindroEnergia;
    public Color colorActivo = new Color(0f, 0.9f, 1f);
    public Color colorBloqueado = new Color(0.22f, 0.24f, 0.28f);
    public float intensidadEmisionActiva = 2.5f;

    [Header("Cilindro HexShield")]
    public float alturaCilindro = 2.4f;
    public float brilloCilindroNormal = 2.2f;
    public float brilloCilindroCuentaAtras = 4.5f;
    public float scrollCilindroNormal = -0.2f;
    public float scrollCilindroCuentaAtras = -0.85f;

    [Header("Partículas Automáticas")]
    public float tasaParticulasNormal = 14f;
    public float tasaParticulasCuentaAtras = 35f;

    private TeleportationAnchor anchor;
    private CharacterController characterController;
    private Material anilloMatInstancia;
    private Material cilindroMatInstancia;
    private float temporizador;
    private float cooldownTP;
    private bool jugadorDentro;
    private bool estadoDesbloqueadoActual;
    private int ultimoSegundoTick = -1;

    public bool EstaDesbloqueado => forzarDesbloqueado || LobbyProgression.EstaDesbloqueado(indiceNivel);

    private void Awake()
    {
        anchor = GetComponent<TeleportationAnchor>();
        ResolverReferencias();
        CrearCilindroSiFalta();
        CrearParticulasSiFaltan();
    }

    private void Start()
    {
        ActualizarEstadoVisual(true);
    }

    private void Update()
    {
        bool desbloqueado = EstaDesbloqueado;
        if (desbloqueado != estadoDesbloqueadoActual)
        {
            ActualizarEstadoVisual(false);
        }

        if (!desbloqueado)
        {
            return;
        }

        if (cooldownTP > 0f)
        {
            cooldownTP -= Time.deltaTime;
            return;
        }

        bool dentroAhora = ComprobarJugadorDentro();

        if (dentroAhora)
        {
            if (!jugadorDentro)
            {
                jugadorDentro = true;
                temporizador = tiempoActivacion;
                ultimoSegundoTick = -1;
                AjustarIntensidadActiva(true);
            }

            temporizador -= Time.deltaTime;
            int segundos = Mathf.Max(1, Mathf.CeilToInt(temporizador));
            if (segundos != ultimoSegundoTick)
            {
                ultimoSegundoTick = segundos;
                SFXManager.Play3D(SFXTipo.PortalTick, transform.position, 0.75f, 0f);
            }

            if (etiquetaTexto != null)
            {
                etiquetaTexto.text = $"{nombreNivel}\n<size=75%>TP en {segundos}...</size>";
            }

            if (temporizador <= 0f)
            {
                EjecutarPortal();
            }
        }
        else if (jugadorDentro)
        {
            CancelarCuentaAtras();
        }
    }

    private void ResolverReferencias()
    {
        Transform pad = transform.parent != null ? transform.parent : transform;

        if (anilloRenderer == null)
        {
            Transform anillo = pad.Find("Anillo_Neon");
            if (anillo != null)
                anilloRenderer = anillo.GetComponent<Renderer>();
        }

        if (anilloRenderer != null)
        {
            anilloMatInstancia = anilloRenderer.material;
        }

        if (etiquetaTexto == null)
        {
            Transform etiqueta = pad.Find("Etiqueta_Nivel");
            if (etiqueta != null)
                etiquetaTexto = etiqueta.GetComponent<TMP_Text>();
        }

        if (xrOrigin == null)
        {
            XROrigin origin = FindAnyObjectByType<XROrigin>();
            if (origin != null)
                xrOrigin = origin.transform;
        }

        if (xrOrigin != null)
        {
            characterController = xrOrigin.GetComponent<CharacterController>();
        }
    }

    private void CrearCilindroSiFalta()
    {
        Transform pad = transform.parent != null ? transform.parent : transform;

        if (cilindroEnergia == null)
        {
            Transform existente = pad.Find("Cilindro_Energia_Portal");
            if (existente != null)
            {
                cilindroEnergia = existente.gameObject;
            }
        }

        if (cilindroEnergia == null)
        {
            cilindroEnergia = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cilindroEnergia.name = "Cilindro_Energia_Portal";
            cilindroEnergia.transform.SetParent(pad, false);

            Collider col = cilindroEnergia.GetComponent<Collider>();
            if (col != null)
                Destroy(col);

            float diametro = radioActivacion * 1.9f;
            cilindroEnergia.transform.localPosition = new Vector3(0f, alturaCilindro * 0.5f + 0.06f, 0f);
            cilindroEnergia.transform.localScale = new Vector3(diametro, alturaCilindro * 0.5f, diametro);
        }

        Renderer r = cilindroEnergia.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;

            Shader hexShader = Shader.Find("ShieldEffect/HexShield");
            if (hexShader != null)
            {
                cilindroMatInstancia = new Material(hexShader);
                cilindroMatInstancia.SetColor("_BaseColor", colorActivo);
                cilindroMatInstancia.SetFloat("_GlowIntensity", brilloCilindroNormal);
                cilindroMatInstancia.SetFloat("_FresnelPower", 1.8f);
                cilindroMatInstancia.SetFloat("_HexScale", 10f);
                cilindroMatInstancia.SetFloat("_LineWidth", 0.045f);
                cilindroMatInstancia.SetFloat("_ScrollSpeed", scrollCilindroNormal);
                cilindroMatInstancia.SetFloat("_LineOpacity", 0.85f);
                cilindroMatInstancia.SetFloat("_CellOpacity", 0.06f);
                r.material = cilindroMatInstancia;
            }
            else
            {
                cilindroMatInstancia = r.material;
                Debug.LogWarning("[LobbyLevelPortal] No se encontró el shader 'ShieldEffect/HexShield'.");
            }
        }
    }

    private void CrearParticulasSiFaltan()
    {
        if (particulasActivas != null)
            return;

        Transform pad = transform.parent != null ? transform.parent : transform;
        Transform existente = pad.Find("Particulas_Portal");
        if (existente != null)
        {
            particulasActivas = existente.GetComponent<ParticleSystem>();
            if (particulasActivas != null)
                return;
        }

        GameObject go = new GameObject("Particulas_Portal");
        go.transform.SetParent(pad, false);
        go.transform.localPosition = new Vector3(0f, 0.08f, 0f);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.0f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.085f);
        main.startColor = colorActivo;
        main.maxParticles = 45;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = ps.emission;
        emission.rateOverTime = tasaParticulasNormal;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = Mathf.Max(0.45f, radioActivacion * 0.85f);
        shape.radiusThickness = 0.2f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        Color colorBrillante = Color.Lerp(colorActivo, Color.white, 0.25f);
        grad.SetKeys(
            new[] { new GradientColorKey(colorActivo, 0f), new GradientColorKey(colorBrillante, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = grad;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.5f),
            new Keyframe(0.25f, 1f),
            new Keyframe(1f, 0f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader == null)
            particleShader = Shader.Find("Particles/Standard Unlit");
        if (particleShader != null)
        {
            Material mat = new Material(particleShader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", colorActivo);
            else
                mat.color = colorActivo;
            renderer.material = mat;
        }

        particulasActivas = ps;
    }

    private bool ComprobarJugadorDentro()
    {
        Vector3 refPos;
        if (Camera.main != null)
            refPos = Camera.main.transform.position;
        else if (xrOrigin != null)
            refPos = xrOrigin.position;
        else
            return false;

        Vector3 centro = transform.position;
        float dx = refPos.x - centro.x;
        float dz = refPos.z - centro.z;
        float distHorizontalSq = dx * dx + dz * dz;
        float dy = refPos.y - centro.y;

        return distHorizontalSq <= radioActivacion * radioActivacion && dy >= -0.5f && dy <= alturaActivacion;
    }

    private void CancelarCuentaAtras()
    {
        jugadorDentro = false;
        temporizador = tiempoActivacion;
        AjustarIntensidadActiva(false);
        ActualizarTexto();
    }

    private void EjecutarPortal()
    {
        jugadorDentro = false;
        cooldownTP = 1.5f;
        temporizador = tiempoActivacion;
        ultimoSegundoTick = -1;
        AjustarIntensidadActiva(false);
        SFXManager.Play3D(SFXTipo.PortalTP, transform.position, 0.95f, 0f);

        if (tipoDestino == TipoDestino.TeletransporteLocal)
        {
            if (destinoLocal == null)
            {
                Debug.LogWarning($"[LobbyLevelPortal] '{nombreNivel}' no tiene destinoLocal asignado.");
                ActualizarTexto();
                return;
            }

            if (xrOrigin == null)
            {
                Debug.LogWarning($"[LobbyLevelPortal] '{nombreNivel}' no encontró el XR Origin.");
                ActualizarTexto();
                return;
            }

            bool ccEstabaActivo = characterController != null && characterController.enabled;
            if (ccEstabaActivo)
                characterController.enabled = false;

            xrOrigin.SetPositionAndRotation(destinoLocal.position, destinoLocal.rotation);

            if (ccEstabaActivo)
                characterController.enabled = true;

            ActualizarTexto();
        }
        else
        {
            if (!string.IsNullOrEmpty(nombreEscena) && Application.CanStreamedLevelBeLoaded(nombreEscena))
            {
                SceneManager.LoadScene(nombreEscena);
            }
            else
            {
                Debug.LogWarning($"[LobbyLevelPortal] La escena '{nombreEscena}' no está añadida en Build Settings.");
                if (etiquetaTexto != null)
                {
                    etiquetaTexto.text = $"{nombreNivel}\n<size=65%>Escena no disponible</size>";
                }
            }
        }
    }

    public void DesbloquearPortal()
    {
        LobbyProgression.DesbloquearHasta(indiceNivel);
        ActualizarEstadoVisual(false);
    }

    public void ActualizarEstadoVisual(bool forzar)
    {
        bool desbloqueado = EstaDesbloqueado;
        if (!forzar && desbloqueado == estadoDesbloqueadoActual)
            return;

        estadoDesbloqueadoActual = desbloqueado;

        if (!desbloqueado)
        {
            jugadorDentro = false;
            temporizador = tiempoActivacion;
        }

        if (anchor != null)
        {
            anchor.enabled = desbloqueado;
        }

        if (cilindroEnergia != null)
        {
            cilindroEnergia.SetActive(desbloqueado);
            if (desbloqueado)
                AjustarIntensidadActiva(false);
        }

        if (anilloMatInstancia != null)
        {
            Color col = desbloqueado ? colorActivo : colorBloqueado;
            if (anilloMatInstancia.HasProperty("_BaseColor"))
                anilloMatInstancia.SetColor("_BaseColor", col);
            else
                anilloMatInstancia.color = col;

            if (desbloqueado && intensidadEmisionActiva > 0f)
            {
                anilloMatInstancia.EnableKeyword("_EMISSION");
                anilloMatInstancia.SetColor("_EmissionColor", colorActivo * intensidadEmisionActiva);
            }
            else
            {
                anilloMatInstancia.DisableKeyword("_EMISSION");
                anilloMatInstancia.SetColor("_EmissionColor", Color.black);
            }
        }

        if (particulasActivas != null)
        {
            if (desbloqueado)
            {
                AjustarTasaParticulas(tasaParticulasNormal);
                if (!particulasActivas.isPlaying)
                    particulasActivas.Play();
            }
            else
            {
                particulasActivas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        ActualizarTexto();
    }

    private void ActualizarTexto()
    {
        if (etiquetaTexto == null)
            return;

        if (estadoDesbloqueadoActual)
        {
            etiquetaTexto.color = colorActivo;
            etiquetaTexto.text = nombreNivel;
        }
        else
        {
            etiquetaTexto.color = new Color(0.55f, 0.58f, 0.62f);
            etiquetaTexto.text = $"{nombreNivel}\n<size=65%>BLOQUEADO</size>";
        }
    }

    private void AjustarIntensidadActiva(bool cuentaAtras)
    {
        AjustarTasaParticulas(cuentaAtras ? tasaParticulasCuentaAtras : tasaParticulasNormal);

        if (cilindroMatInstancia != null)
        {
            if (cilindroMatInstancia.HasProperty("_BaseColor"))
                cilindroMatInstancia.SetColor("_BaseColor", colorActivo);
            if (cilindroMatInstancia.HasProperty("_GlowIntensity"))
                cilindroMatInstancia.SetFloat("_GlowIntensity", cuentaAtras ? brilloCilindroCuentaAtras : brilloCilindroNormal);
            if (cilindroMatInstancia.HasProperty("_ScrollSpeed"))
                cilindroMatInstancia.SetFloat("_ScrollSpeed", cuentaAtras ? scrollCilindroCuentaAtras : scrollCilindroNormal);
        }
    }

    private void AjustarTasaParticulas(float tasa)
    {
        if (particulasActivas == null)
            return;

        var emission = particulasActivas.emission;
        emission.rateOverTime = tasa;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = EstaDesbloqueado ? colorActivo : colorBloqueado;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.05f, radioActivacion);

        if (tipoDestino == TipoDestino.TeletransporteLocal && destinoLocal != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, destinoLocal.position);
            Gizmos.DrawWireSphere(destinoLocal.position, 0.35f);
        }
    }
}

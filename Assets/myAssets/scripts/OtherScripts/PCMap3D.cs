using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class PCMap3D : MonoBehaviour
{
    [Header("Pruebas / Progreso")]
    [Tooltip("0 = usa LobbyProgression.NivelDesbloqueado. 1..7 = fuerza ese nivel como el actual para probar.")]
    [Range(0, 7)] public int forzarNivelPrueba = 0;
    public bool mostrarTodosDesbloqueados = false;

    [Header("Animación")]
    public float velocidadVentiladorNormal = 140f;
    public float velocidadVentiladorActivo = 360f;
    public float velocidadPulso = 3.5f;
    public float emisionCompletado = 0.85f;
    public float emisionActivoMin = 1.6f;
    public float emisionActivoMax = 4.0f;

    [Header("Colores por Nivel (1..7)")]
    public Color[] coloresNivel = new Color[]
    {
        new Color(1.0f, 0.85f, 0.1f),   // 1. Fuente de Energía (PSU)
        new Color(0.0f, 0.9f, 1.0f),    // 2. Placa Madre (Motherboard)
        new Color(1.0f, 0.45f, 0.1f),   // 3. Refrigeración (Cooling)
        new Color(1.0f, 0.15f, 0.25f),  // 4. CPU (Núcleo)
        new Color(0.85f, 0.15f, 1.0f),  // 5. Tarjeta Gráfica (GPU)
        new Color(0.2f, 1.0f, 0.45f),   // 6. Almacenamiento (HDD)
        new Color(0.2f, 0.55f, 1.0f)    // 7. Memoria RAM
    };

    private class ZonaComponente
    {
        public int indiceNivel;
        public Color colorNeon;
        public List<Material> materialesEmisivos = new List<Material>();
        public List<Transform> ventiladores = new List<Transform>();
        public List<Vector3> ejesRotacion = new List<Vector3>();
    }

    private readonly List<ZonaComponente> zonas = new List<ZonaComponente>();
    private Shader shaderLit;
    private int ultimoNivel = -1;
    private bool ultimoMostrarTodos;

    private Material matChasis;
    private Material matChasisOscuro;
    private Material matMetal;
    private Material matPCB;
    private Material matOscuro;

    private const string NOMBRE_HIJO = "PC_Torre_LowPoly";

    private void Awake()
    {
        Inicializar();
    }

    private void OnEnable()
    {
        if (zonas.Count == 0 || transform.Find(NOMBRE_HIJO) == null)
        {
            Inicializar();
            ActualizarEstados(true);
        }
    }

    private void Inicializar()
    {
        shaderLit = Shader.Find("Universal Render Pipeline/Lit");
        if (shaderLit == null)
            shaderLit = Shader.Find("Standard");

        ConstruirModelo();
    }

    private void Start()
    {
        ActualizarEstados(true);
    }

    private void Update()
    {
        int nivelActual = ObtenerNivelActual();
        if (nivelActual != ultimoNivel || mostrarTodosDesbloqueados != ultimoMostrarTodos)
        {
            ActualizarEstados(false);
        }

        float pulso = Application.isPlaying ? (0.5f + 0.5f * Mathf.Sin(Time.time * velocidadPulso)) : 1f;

        for (int i = 0; i < zonas.Count; i++)
        {
            ZonaComponente z = zonas[i];
            bool esActual = !mostrarTodosDesbloqueados && z.indiceNivel == nivelActual;
            bool estaActivo = mostrarTodosDesbloqueados || z.indiceNivel <= nivelActual;

            if (esActual)
            {
                float intensidad = Mathf.Lerp(emisionActivoMin, emisionActivoMax, pulso);
                AplicarEmision(z, z.colorNeon * intensidad, true);
            }

            if (Application.isPlaying && estaActivo && z.ventiladores.Count > 0)
            {
                float vel = esActual ? velocidadVentiladorActivo : velocidadVentiladorNormal;
                for (int v = 0; v < z.ventiladores.Count; v++)
                {
                    z.ventiladores[v].Rotate(z.ejesRotacion[v], vel * Time.deltaTime, Space.Self);
                }
            }
        }
    }

    private int ObtenerNivelActual()
    {
        if (forzarNivelPrueba > 0)
            return forzarNivelPrueba;
        return LobbyProgression.NivelDesbloqueado;
    }

    private void ActualizarEstados(bool forzar)
    {
        int nivelActual = ObtenerNivelActual();
        if (!forzar && nivelActual == ultimoNivel && mostrarTodosDesbloqueados == ultimoMostrarTodos)
            return;

        ultimoNivel = nivelActual;
        ultimoMostrarTodos = mostrarTodosDesbloqueados;

        for (int i = 0; i < zonas.Count; i++)
        {
            ZonaComponente z = zonas[i];
            if (mostrarTodosDesbloqueados || z.indiceNivel < nivelActual)
            {
                AplicarEmision(z, z.colorNeon * emisionCompletado, true);
            }
            else if (z.indiceNivel == nivelActual)
            {
                AplicarEmision(z, z.colorNeon * emisionActivoMax, true);
            }
            else
            {
                AplicarEmision(z, Color.black, false);
            }
        }
    }

    private void AplicarEmision(ZonaComponente z, Color emissionColor, bool encender)
    {
        for (int i = 0; i < z.materialesEmisivos.Count; i++)
        {
            Material m = z.materialesEmisivos[i];
            if (m == null) continue;

            if (encender)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emissionColor);
                Color col = Color.Lerp(new Color(0.18f, 0.2f, 0.23f), z.colorNeon, 0.85f);
                SetBaseColor(m, col);
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
                SetBaseColor(m, new Color(0.16f, 0.18f, 0.21f));
            }
        }
    }

    private void ConstruirModelo()
    {
        Transform existente = transform.Find(NOMBRE_HIJO);
        if (existente != null)
        {
            if (Application.isPlaying)
                Destroy(existente.gameObject);
            else
                DestroyImmediate(existente.gameObject);
        }

        zonas.Clear();

        matChasis = CrearMat("Mat_PC_Chasis", new Color(0.24f, 0.27f, 0.30f), 0.35f, 0.45f);
        matChasisOscuro = CrearMat("Mat_PC_ChasisOscuro", new Color(0.11f, 0.13f, 0.15f), 0.25f, 0.35f);
        matMetal = CrearMat("Mat_PC_Metal", new Color(0.55f, 0.59f, 0.63f), 0.7f, 0.6f);
        matPCB = CrearMat("Mat_PC_PCB", new Color(0.08f, 0.18f, 0.13f), 0.15f, 0.4f);
        matOscuro = CrearMat("Mat_PC_Oscuro", new Color(0.06f, 0.07f, 0.09f), 0.15f, 0.3f);

        GameObject root = new GameObject(NOMBRE_HIJO);
        root.hideFlags = HideFlags.DontSave;
        root.transform.SetParent(transform, false);
        Transform r = root.transform;

        // 0. Chasis abierto por el frente (-Z)
        ConstruirChasis(r);

        // 1. Fuente de Energía (PSU) - abajo izquierda
        ZonaComponente zPSU = CrearZona(1, r, "Zona_1_PSU");
        ConstruirPSU(zPSU, r);

        // 2. Placa Madre - parte superior central
        ZonaComponente zMobo = CrearZona(2, r, "Zona_2_PlacaMadre");
        ConstruirPlacaMadre(zMobo, r);

        // 3. Refrigeración - ventilador trasero + cooler CPU
        ZonaComponente zCool = CrearZona(3, r, "Zona_3_Refrigeracion");
        ConstruirRefrigeracion(zCool, r);

        // 4. CPU (Núcleo) - marco/chip bajo el cooler
        ZonaComponente zCPU = CrearZona(4, r, "Zona_4_CPU");
        ConstruirCPU(zCPU, r);

        // 5. Tarjeta Gráfica (GPU) - 3 ventiladores horizontal
        ZonaComponente zGPU = CrearZona(5, r, "Zona_5_GPU");
        ConstruirGPU(zGPU, r);

        // 6. Almacenamiento (HDD) - bahía abajo derecha
        ZonaComponente zHDD = CrearZona(6, r, "Zona_6_Almacenamiento");
        ConstruirAlmacenamiento(zHDD, r);

        // 7. Memoria RAM - 4 módulos verticales
        ZonaComponente zRAM = CrearZona(7, r, "Zona_7_RAM");
        ConstruirRAM(zRAM, r);
    }

    private ZonaComponente CrearZona(int indice, Transform padre, string nombre)
    {
        Color col = (indice - 1 < coloresNivel.Length) ? coloresNivel[indice - 1] : Color.cyan;
        ZonaComponente z = new ZonaComponente
        {
            indiceNivel = indice,
            colorNeon = col
        };
        GameObject go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        zonas.Add(z);
        return z;
    }

    private void ConstruirChasis(Transform r)
    {
        const float W = 2.4f;
        const float H = 3.2f;
        const float D = 0.85f;
        const float T = 0.10f;

        // Fondo, arriba, abajo, lados (sin caras superpuestas / z-fighting)
        float innerW = W - T * 2f;
        float innerH = H - T * 2f;
        CrearCaja(r, "Chasis_Techo", new Vector3(0f, H - T * 0.5f, 0f), new Vector3(W, T, D), matChasis);
        CrearCaja(r, "Chasis_Base", new Vector3(0f, T * 0.5f, 0f), new Vector3(W, T, D), matChasis);
        CrearCaja(r, "Chasis_Izq", new Vector3(-W * 0.5f + T * 0.5f, H * 0.5f, 0f), new Vector3(T, innerH, D), matChasis);
        CrearCaja(r, "Chasis_Der", new Vector3(W * 0.5f - T * 0.5f, H * 0.5f, 0f), new Vector3(T, innerH, D), matChasis);
        CrearCaja(r, "Chasis_Fondo", new Vector3(0f, H * 0.5f, D * 0.5f - T * 0.5f), new Vector3(innerW, innerH, T), matChasisOscuro);

        // Marcos frontales interiores (remetidos, sin chocar con la caja ni entre sí)
        const float mf = 0.055f;
        const float md = 0.05f;
        float mz = -D * 0.5f + md * 0.5f + 0.01f;
        CrearCaja(r, "Marco_Sup", new Vector3(0f, H - T - mf * 0.5f, mz), new Vector3(innerW, mf, md), matMetal);
        CrearCaja(r, "Marco_Inf", new Vector3(0f, T + mf * 0.5f, mz), new Vector3(innerW, mf, md), matMetal);
        CrearCaja(r, "Marco_Izq", new Vector3(-W * 0.5f + T + mf * 0.5f, H * 0.5f, mz), new Vector3(mf, innerH - mf * 2f, md), matMetal);
        CrearCaja(r, "Marco_Der", new Vector3(W * 0.5f - T - mf * 0.5f, H * 0.5f, mz), new Vector3(mf, innerH - mf * 2f, md), matMetal);

        // Pasacables oscuros en el panel trasero
        CrearCaja(r, "Pasacables_1", new Vector3(0.86f, 2.1f, 0.31f), new Vector3(0.18f, 0.65f, 0.04f), matOscuro);
        CrearCaja(r, "Pasacables_2", new Vector3(0.86f, 1.3f, 0.31f), new Vector3(0.18f, 0.45f, 0.04f), matOscuro);
        CrearCaja(r, "Pasacables_3", new Vector3(0.05f, 0.42f, 0.31f), new Vector3(0.24f, 0.32f, 0.04f), matOscuro);

        // Soporte trasero GPU / slots PCIe
        CrearCaja(r, "Bracket_PCIe", new Vector3(-1.02f, 1.38f, 0.08f), new Vector3(0.12f, 0.72f, 0.28f), matMetal);
    }

    private void ConstruirPSU(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_1_PSU");
        Material matNeon = CrearMatZona(z, "Mat_Neon_PSU");

        CrearCaja(p, "PSU_Cuerpo", new Vector3(-0.58f, 0.37f, 0.06f), new Vector3(0.96f, 0.54f, 0.56f), matOscuro);
        CrearCaja(p, "PSU_Tapa", new Vector3(-0.58f, 0.645f, 0.06f), new Vector3(0.94f, 0.02f, 0.54f), matChasis);

        // Franja luminosa frontal + contorno superior
        CrearCaja(p, "PSU_Neon_Frente", new Vector3(-0.58f, 0.37f, -0.225f), new Vector3(0.84f, 0.08f, 0.03f), matNeon);
        CrearCaja(p, "PSU_Neon_Sup", new Vector3(-0.58f, 0.655f, -0.21f), new Vector3(0.96f, 0.04f, 0.04f), matNeon);
        CrearCaja(p, "PSU_Neon_Inf", new Vector3(-0.58f, 0.12f, -0.225f), new Vector3(0.96f, 0.04f, 0.04f), matNeon);

        // Rejilla superior del ventilador PSU
        for (int i = -2; i <= 2; i++)
        {
            CrearCaja(p, $"PSU_Rejilla_{i}", new Vector3(-0.58f, 0.66f, 0.06f + i * 0.09f), new Vector3(0.46f, 0.015f, 0.02f), matOscuro);
        }
    }

    private void ConstruirPlacaMadre(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_2_PlacaMadre");
        Material matNeon = CrearMatZona(z, "Mat_Neon_Mobo");

        // PCB principal
        CrearCaja(p, "Mobo_PCB", new Vector3(-0.08f, 1.94f, 0.28f), new Vector3(1.68f, 2.0f, 0.05f), matPCB);

        // Borde neón de la placa (sin solaparse en las esquinas)
        CrearCaja(p, "Mobo_Neon_Sup", new Vector3(-0.08f, 2.93f, 0.245f), new Vector3(1.68f, 0.045f, 0.03f), matNeon);
        CrearCaja(p, "Mobo_Neon_Inf", new Vector3(-0.08f, 0.95f, 0.245f), new Vector3(1.68f, 0.045f, 0.03f), matNeon);
        CrearCaja(p, "Mobo_Neon_Izq", new Vector3(-0.91f, 1.94f, 0.245f), new Vector3(0.045f, 1.935f, 0.03f), matNeon);
        CrearCaja(p, "Mobo_Neon_Der", new Vector3(0.75f, 1.94f, 0.245f), new Vector3(0.045f, 1.935f, 0.03f), matNeon);

        // Conector 24 pines derecha
        CrearCaja(p, "Mobo_24Pin", new Vector3(0.67f, 1.95f, 0.22f), new Vector3(0.10f, 0.52f, 0.08f), matOscuro);

        // Ranura PCIe horizontal
        CrearCaja(p, "Mobo_PCIe", new Vector3(-0.26f, 1.66f, 0.22f), new Vector3(0.78f, 0.06f, 0.08f), matMetal);

        // Bloques I/O izquierda y condensadores
        CrearCaja(p, "Mobo_IO_1", new Vector3(-0.79f, 2.45f, 0.20f), new Vector3(0.16f, 0.24f, 0.14f), matMetal);
        CrearCaja(p, "Mobo_IO_2", new Vector3(-0.79f, 2.12f, 0.20f), new Vector3(0.16f, 0.20f, 0.14f), matMetal);
        CrearCaja(p, "Mobo_IO_3", new Vector3(-0.79f, 1.82f, 0.20f), new Vector3(0.16f, 0.18f, 0.14f), matMetal);
        CrearCaja(p, "Mobo_VRM_Sup", new Vector3(-0.08f, 2.74f, 0.21f), new Vector3(0.46f, 0.12f, 0.09f), matChasis);
        CrearCaja(p, "Mobo_VRM_Izq", new Vector3(-0.56f, 2.30f, 0.21f), new Vector3(0.12f, 0.42f, 0.09f), matChasis);
    }

    private void ConstruirRefrigeracion(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_3_Refrigeracion");
        Material matNeon = CrearMatZona(z, "Mat_Neon_Cooling");

        // Cooler frontal del CPU (carcasa + rotor giratorio)
        Vector3 posCooler = new Vector3(-0.08f, 2.26f, 0.08f);
        CrearCaja(p, "Cooler_Carcasa", posCooler, new Vector3(0.56f, 0.56f, 0.14f), matChasis);
        CrearCaja(p, "Cooler_Neon_Sup", posCooler + new Vector3(0f, 0.29f, -0.05f), new Vector3(0.58f, 0.04f, 0.04f), matNeon);
        CrearCaja(p, "Cooler_Neon_Inf", posCooler + new Vector3(0f, -0.29f, -0.05f), new Vector3(0.58f, 0.04f, 0.04f), matNeon);

        Transform rotorCPU = CrearRotor(p, "Cooler_Rotor_CPU", posCooler + new Vector3(0f, 0f, -0.07f), 0.21f, 7, matOscuro, matNeon, Quaternion.identity);
        z.ventiladores.Add(rotorCPU);
        z.ejesRotacion.Add(Vector3.forward);

        // Ventilador trasero de la caja (izquierda superior)
        Vector3 posTrasero = new Vector3(-0.96f, 2.36f, 0.02f);
        CrearCaja(p, "FanTrasero_Marco", posTrasero, new Vector3(0.14f, 0.62f, 0.56f), matChasis);
        CrearCaja(p, "FanTrasero_Neon", posTrasero + new Vector3(0.08f, 0f, -0.28f), new Vector3(0.04f, 0.62f, 0.04f), matNeon);

        Transform rotorTrasero = CrearRotor(p, "FanTrasero_Rotor", posTrasero + new Vector3(0.08f, 0f, 0f), 0.22f, 6, matOscuro, matNeon, Quaternion.Euler(0f, 90f, 0f));
        z.ventiladores.Add(rotorTrasero);
        z.ejesRotacion.Add(Vector3.forward);
    }

    private void ConstruirCPU(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_4_CPU");
        Material matNeon = CrearMatZona(z, "Mat_Neon_CPU");

        // Sustrato/marco del núcleo visible alrededor del cooler
        Vector3 pos = new Vector3(-0.08f, 2.26f, 0.20f);
        CrearCaja(p, "CPU_Sustrato", pos, new Vector3(0.72f, 0.72f, 0.07f), matChasisOscuro);
        CrearCaja(p, "CPU_Borde_Sup", pos + new Vector3(0f, 0.36f, -0.03f), new Vector3(0.775f, 0.055f, 0.05f), matNeon);
        CrearCaja(p, "CPU_Borde_Inf", pos + new Vector3(0f, -0.36f, -0.03f), new Vector3(0.775f, 0.055f, 0.05f), matNeon);
        CrearCaja(p, "CPU_Borde_Izq", pos + new Vector3(-0.36f, 0f, -0.03f), new Vector3(0.055f, 0.665f, 0.05f), matNeon);
        CrearCaja(p, "CPU_Borde_Der", pos + new Vector3(0.36f, 0f, -0.03f), new Vector3(0.055f, 0.665f, 0.05f), matNeon);
    }

    private void ConstruirGPU(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_5_GPU");
        Material matNeon = CrearMatZona(z, "Mat_Neon_GPU");

        Vector3 pos = new Vector3(-0.04f, 1.18f, -0.02f);
        // Cuerpo principal triple ventilador
        CrearCaja(p, "GPU_Cuerpo", pos, new Vector3(1.88f, 0.56f, 0.34f), matChasis);
        CrearCaja(p, "GPU_Franja_Sup", pos + new Vector3(0f, 0.29f, -0.15f), new Vector3(1.72f, 0.045f, 0.06f), matNeon);
        CrearCaja(p, "GPU_Franja_Inf", pos + new Vector3(0f, -0.29f, -0.15f), new Vector3(1.72f, 0.045f, 0.06f), matNeon);
        CrearCaja(p, "GPU_Conector_PCIe", pos + new Vector3(-0.38f, -0.33f, 0.14f), new Vector3(0.58f, 0.08f, 0.05f), matMetal);

        // 3 ventiladores frontales giratorios
        float[] xs = { -0.58f, 0.0f, 0.58f };
        for (int i = 0; i < xs.Length; i++)
        {
            Vector3 fPos = pos + new Vector3(xs[i], 0f, -0.175f);
            CrearCilindro(p, $"GPU_Aro_{i}", fPos, new Vector3(0.49f, 0.015f, 0.49f), Quaternion.Euler(90f, 0f, 0f), matOscuro);
            Transform rotor = CrearRotor(p, $"GPU_Rotor_{i}", fPos + new Vector3(0f, 0f, -0.012f), 0.20f, 7, matChasisOscuro, matNeon, Quaternion.identity);
            z.ventiladores.Add(rotor);
            z.ejesRotacion.Add(Vector3.forward);
        }
    }

    private void ConstruirAlmacenamiento(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_6_Almacenamiento");
        Material matNeon = CrearMatZona(z, "Mat_Neon_HDD");

        Vector3 basePos = new Vector3(0.62f, 0.37f, 0.06f);
        // Jaula metálica abierta por delante
        CrearCaja(p, "HDD_Techo", basePos + new Vector3(0f, 0.26f, 0f), new Vector3(0.84f, 0.04f, 0.56f), matChasis);
        CrearCaja(p, "HDD_Piso", basePos + new Vector3(0f, -0.25f, 0f), new Vector3(0.84f, 0.04f, 0.56f), matChasis);
        CrearCaja(p, "HDD_Izq", basePos + new Vector3(-0.40f, 0f, 0f), new Vector3(0.04f, 0.54f, 0.56f), matChasis);
        CrearCaja(p, "HDD_Der", basePos + new Vector3(0.40f, 0f, 0f), new Vector3(0.04f, 0.54f, 0.56f), matChasis);

        // Disco duro (HDD) dentro de la bahía
        CrearCaja(p, "HDD_Cuerpo", basePos + new Vector3(0f, 0.05f, -0.02f), new Vector3(0.68f, 0.14f, 0.48f), matOscuro);
        CrearCaja(p, "HDD_Tapa", basePos + new Vector3(0f, 0.125f, -0.02f), new Vector3(0.62f, 0.018f, 0.42f), matMetal);

        // Indicadores neón de la bahía / disco
        CrearCaja(p, "HDD_Neon_Frente", basePos + new Vector3(0f, 0.05f, -0.27f), new Vector3(0.66f, 0.045f, 0.03f), matNeon);
        CrearCaja(p, "HDD_Neon_Sup", basePos + new Vector3(0f, 0.285f, -0.26f), new Vector3(0.84f, 0.04f, 0.04f), matNeon);
    }

    private void ConstruirRAM(ZonaComponente z, Transform r)
    {
        Transform p = r.Find("Zona_7_RAM");
        Material matNeon = CrearMatZona(z, "Mat_Neon_RAM");

        float[] xs = { 0.34f, 0.43f, 0.52f, 0.61f };
        for (int i = 0; i < xs.Length; i++)
        {
            Vector3 mPos = new Vector3(xs[i], 2.26f, 0.17f);
            CrearCaja(p, $"RAM_Modulo_{i}", mPos, new Vector3(0.045f, 0.72f, 0.18f), matOscuro);
            CrearCaja(p, $"RAM_Neon_{i}", mPos + new Vector3(0f, 0f, -0.095f), new Vector3(0.038f, 0.70f, 0.025f), matNeon);
        }
    }

    private Transform CrearRotor(Transform padre, string nombre, Vector3 localPos, float radio, int aspas, Material matAspa, Material matCentro, Quaternion rotBase)
    {
        GameObject rotor = new GameObject(nombre);
        rotor.transform.SetParent(padre, false);
        rotor.transform.localPosition = localPos;
        rotor.transform.localRotation = rotBase;

        CrearCilindro(rotor.transform, "Hub", Vector3.zero, new Vector3(radio * 0.55f, 0.02f, radio * 0.55f), Quaternion.Euler(90f, 0f, 0f), matCentro);

        for (int i = 0; i < aspas; i++)
        {
            float ang = i * (360f / aspas);
            GameObject aspa = GameObject.CreatePrimitive(PrimitiveType.Cube);
            aspa.name = $"Aspa_{i}";
            aspa.transform.SetParent(rotor.transform, false);
            QuitarCollider(aspa);

            float rad = ang * Mathf.Deg2Rad;
            aspa.transform.localPosition = new Vector3(Mathf.Cos(rad) * radio * 0.55f, Mathf.Sin(rad) * radio * 0.55f, 0f);
            aspa.transform.localRotation = Quaternion.Euler(0f, 0f, ang + 20f);
            aspa.transform.localScale = new Vector3(radio * 0.75f, radio * 0.22f, 0.018f);

            ConfigurarRenderer(aspa, matAspa);
        }

        return rotor.transform;
    }

    private GameObject CrearCaja(Transform padre, string nombre, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        QuitarCollider(go);
        ConfigurarRenderer(go, mat);
        return go;
    }

    private GameObject CrearCilindro(Transform padre, string nombre, Vector3 localPos, Vector3 localScale, Quaternion localRot, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        QuitarCollider(go);
        ConfigurarRenderer(go, mat);
        return go;
    }

    private void QuitarCollider(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying)
                Destroy(col);
            else
                DestroyImmediate(col);
        }
    }

    private void ConfigurarRenderer(GameObject go, Material mat)
    {
        Renderer r = go.GetComponent<Renderer>();
        if (r != null)
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }

    private Material CrearMatZona(ZonaComponente z, string nombre)
    {
        Material m = CrearMat(nombre, z.colorNeon, 0.15f, 0.75f);
        z.materialesEmisivos.Add(m);
        return m;
    }

    private Material CrearMat(string nombre, Color baseColor, float metalico, float suavidad)
    {
        Material mat = new Material(shaderLit);
        mat.name = nombre;
        SetBaseColor(mat, baseColor);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metalico);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", suavidad);
        return mat;
    }

    private void SetBaseColor(Material mat, Color col)
    {
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", col);
        else
            mat.color = col;
    }
}

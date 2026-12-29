using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

[ExecuteAlways]
public class PSUArenaBuilder : MonoBehaviour
{
    [Header("Dimensiones de la Arena PSU")]
    public float anchoArena = 40f;
    public float largoArena = 40f;
    public float alturaMuros = 9.5f;

    [Header("Paleta PSU (Fuente de Energía - Oscura)")]
    public Color colorNeonPSU = new Color(1.0f, 0.82f, 0.08f);
    public Color colorSuelo = new Color(0.045f, 0.05f, 0.06f);
    public Color colorMuro = new Color(0.06f, 0.07f, 0.085f);
    public Color colorMetal = new Color(0.26f, 0.29f, 0.33f);
    public Color colorCobre = new Color(0.48f, 0.26f, 0.09f);

    [Header("Ventilador Superior")]
    public float velocidadVentiladorTecho = 55f;

    private const string NOMBRE_RAIZ = "PSU_Interior_Generado";
    private Shader shaderLit;
    private Transform rotorTecho;

    private Material matSuelo;
    private Material matMuro;
    private Material matOscuro;
    private Material matMetal;
    private Material matCobre;
    private Material matNeon;
    private Material matCableNegro;

    private void Awake()
    {
        ConstruirArena();
    }

    private void OnEnable()
    {
        if (transform.Find(NOMBRE_RAIZ) == null)
        {
            ConstruirArena();
        }
    }

    private void Update()
    {
        if (Application.isPlaying && rotorTecho != null)
        {
            rotorTecho.Rotate(Vector3.up, velocidadVentiladorTecho * Time.deltaTime, Space.Self);
        }
    }

    private void ConstruirArena()
    {
        Transform existente = transform.Find(NOMBRE_RAIZ);
        if (existente != null)
        {
            if (Application.isPlaying)
                Destroy(existente.gameObject);
            else
                DestroyImmediate(existente.gameObject);
        }

        shaderLit = Shader.Find("Universal Render Pipeline/Lit");
        if (shaderLit == null)
            shaderLit = Shader.Find("Standard");

        matSuelo = CrearMat("Mat_PSU_Suelo", colorSuelo, 0.2f, 0.35f, false);
        matMuro = CrearMat("Mat_PSU_Muro", colorMuro, 0.35f, 0.4f, false);
        matOscuro = CrearMat("Mat_PSU_Oscuro", new Color(0.05f, 0.06f, 0.08f), 0.2f, 0.3f, false);
        matMetal = CrearMat("Mat_PSU_Metal", colorMetal, 0.75f, 0.6f, false);
        matCobre = CrearMat("Mat_PSU_Cobre", colorCobre, 0.65f, 0.55f, false);
        matNeon = CrearMat("Mat_PSU_Neon", colorNeonPSU, 0.1f, 0.8f, true);
        matCableNegro = CrearMat("Mat_PSU_CableNegro", new Color(0.07f, 0.07f, 0.08f), 0.1f, 0.25f, false);

        GameObject root = new GameObject(NOMBRE_RAIZ);
        root.hideFlags = HideFlags.DontSave;
        root.transform.SetParent(transform, false);
        Transform r = root.transform;

        float hw = anchoArena * 0.5f;
        float hl = largoArena * 0.5f;

        // 1. Suelo con TeleportationArea
        GameObject suelo = CrearCaja(r, "Suelo_PSU", new Vector3(0f, -0.25f, 0f), new Vector3(anchoArena, 0.5f, largoArena), matSuelo, true);
        if (Application.isPlaying)
        {
            suelo.AddComponent<TeleportationArea>();
        }

        // Líneas guía luminosas en el suelo
        for (int i = -2; i <= 2; i++)
        {
            CrearCaja(r, $"Guia_Suelo_Z_{i}", new Vector3(i * 6.5f, 0.01f, 0f), new Vector3(0.14f, 0.02f, largoArena - 2f), i == 0 ? matNeon : matOscuro, false);
        }
        CrearCaja(r, "Guia_Suelo_X_Centro", new Vector3(0f, 0.01f, 0f), new Vector3(anchoArena - 2f, 0.02f, 0.14f), matOscuro, false);
        CrearCaja(r, "Guia_Suelo_X_Norte", new Vector3(0f, 0.01f, 10f), new Vector3(anchoArena - 2f, 0.02f, 0.12f), matNeon, false);
        CrearCaja(r, "Guia_Suelo_X_Sur", new Vector3(0f, 0.01f, -10f), new Vector3(anchoArena - 2f, 0.02f, 0.12f), matNeon, false);

        // 2. Muros perimetrales de la carcasa PSU
        float grosorMuro = 0.8f;
        CrearCaja(r, "Muro_Norte", new Vector3(0f, alturaMuros * 0.5f, hl + grosorMuro * 0.5f), new Vector3(anchoArena + grosorMuro * 2f, alturaMuros, grosorMuro), matMuro, true);
        CrearCaja(r, "Muro_Sur", new Vector3(0f, alturaMuros * 0.5f, -hl - grosorMuro * 0.5f), new Vector3(anchoArena + grosorMuro * 2f, alturaMuros, grosorMuro), matMuro, true);
        CrearCaja(r, "Muro_Este", new Vector3(hw + grosorMuro * 0.5f, alturaMuros * 0.5f, 0f), new Vector3(grosorMuro, alturaMuros, largoArena), matMuro, true);
        CrearCaja(r, "Muro_Oeste", new Vector3(-hw - grosorMuro * 0.5f, alturaMuros * 0.5f, 0f), new Vector3(grosorMuro, alturaMuros, largoArena), matMuro, true);

        // Pilares estructurales en las 4 esquinas para dar profundidad
        float px = hw - 0.6f;
        float pz = hl - 0.6f;
        CrearCaja(r, "Pilar_NO", new Vector3(-px, alturaMuros * 0.5f, pz), new Vector3(1.2f, alturaMuros, 1.2f), matOscuro, true);
        CrearCaja(r, "Pilar_NE", new Vector3(px, alturaMuros * 0.5f, pz), new Vector3(1.2f, alturaMuros, 1.2f), matOscuro, true);
        CrearCaja(r, "Pilar_SO", new Vector3(-px, alturaMuros * 0.5f, -pz), new Vector3(1.2f, alturaMuros, 1.2f), matOscuro, true);
        CrearCaja(r, "Pilar_SE", new Vector3(px, alturaMuros * 0.5f, -pz), new Vector3(1.2f, alturaMuros, 1.2f), matOscuro, true);

        // Franjas amarillas de advertencia/energía en los muros
        CrearCaja(r, "Franja_Norte_Inf", new Vector3(0f, 0.7f, hl - 0.04f), new Vector3(anchoArena, 0.2f, 0.08f), matNeon, false);
        CrearCaja(r, "Franja_Norte_Sup", new Vector3(0f, alturaMuros - 1.1f, hl - 0.04f), new Vector3(anchoArena, 0.16f, 0.08f), matNeon, false);
        CrearCaja(r, "Franja_Sur_Inf", new Vector3(0f, 0.7f, -hl + 0.04f), new Vector3(anchoArena, 0.2f, 0.08f), matNeon, false);
        CrearCaja(r, "Franja_Sur_Sup", new Vector3(0f, alturaMuros - 1.1f, -hl + 0.04f), new Vector3(anchoArena, 0.16f, 0.08f), matNeon, false);
        CrearCaja(r, "Franja_Este_Inf", new Vector3(hw - 0.04f, 0.7f, 0f), new Vector3(0.08f, 0.2f, largoArena), matNeon, false);
        CrearCaja(r, "Franja_Este_Sup", new Vector3(hw - 0.04f, alturaMuros - 1.1f, 0f), new Vector3(0.08f, 0.16f, largoArena), matNeon, false);
        CrearCaja(r, "Franja_Oeste_Inf", new Vector3(-hw + 0.04f, 0.7f, 0f), new Vector3(0.08f, 0.2f, largoArena), matNeon, false);
        CrearCaja(r, "Franja_Oeste_Sup", new Vector3(-hw + 0.04f, alturaMuros - 1.1f, 0f), new Vector3(0.08f, 0.16f, largoArena), matNeon, false);

        // 3. Rejilla y ventilador gigante apoyados directamente sobre los muros
        ConstruirVentiladorTecho(r, alturaMuros);

        // 4. Coberturas: Condensadores electrolíticos gigantes (amplios carriles)
        ConstruirCondensador(r, "Condensador_1", new Vector3(-8.0f, 0f, -6.5f), 1.6f, 3.0f);
        ConstruirCondensador(r, "Condensador_2", new Vector3(8.0f, 0f, -6.5f), 1.6f, 3.0f);
        ConstruirCondensador(r, "Condensador_3", new Vector3(-10.5f, 0f, 6.5f), 2.0f, 4.2f);
        ConstruirCondensador(r, "Condensador_4", new Vector3(10.5f, 0f, 6.5f), 2.0f, 4.2f);
        ConstruirCondensador(r, "Condensador_5", new Vector3(-4.5f, 0f, 2.0f), 1.3f, 2.3f);
        ConstruirCondensador(r, "Condensador_6", new Vector3(4.5f, 0f, 2.0f), 1.3f, 2.3f);

        // 5. Coberturas: Transformadores de cobre y bobinas
        ConstruirTransformador(r, "Transformador_Izq", new Vector3(-14.5f, 0f, 0f), new Vector3(3.2f, 2.5f, 4.6f));
        ConstruirTransformador(r, "Transformador_Der", new Vector3(14.5f, 0f, 0f), new Vector3(3.2f, 2.5f, 4.6f));

        // 6. Disipadores de calor metálicos en el fondo (Norte)
        for (int i = -1; i <= 1; i++)
        {
            if (i == 0) continue;
            ConstruirDisipador(r, $"Disipador_Norte_{i}", new Vector3(i * 6.5f, 0f, 14.0f));
        }

        // 7. Cables gruesos amarillos/negros decorativos pegados a los bordes
        ConstruirCablesPared(r, hw, hl);
    }

    private void ConstruirVentiladorTecho(Transform r, float yBase)
    {
        GameObject grupo = new GameObject("Ventilador_Gigante_Techo");
        grupo.transform.SetParent(r, false);
        grupo.transform.localPosition = new Vector3(0f, yBase, 0f);

        float grosorMuro = 0.8f;
        float anchoTotal = anchoArena + grosorMuro * 2f;
        float largoTotal = largoArena + grosorMuro * 2f;
        float hw = anchoArena * 0.5f + grosorMuro * 0.5f;
        float hl = largoArena * 0.5f + grosorMuro * 0.5f;
        float hMarco = 0.3f;

        // Marco perimetral apoyado exactamente sobre los muros
        CrearCaja(grupo.transform, "Techo_Marco_Norte", new Vector3(0f, hMarco * 0.5f, hl), new Vector3(anchoTotal, hMarco, grosorMuro), matOscuro, false);
        CrearCaja(grupo.transform, "Techo_Marco_Sur", new Vector3(0f, hMarco * 0.5f, -hl), new Vector3(anchoTotal, hMarco, grosorMuro), matOscuro, false);
        CrearCaja(grupo.transform, "Techo_Marco_Este", new Vector3(hw, hMarco * 0.5f, 0f), new Vector3(grosorMuro, hMarco, largoArena), matOscuro, false);
        CrearCaja(grupo.transform, "Techo_Marco_Oeste", new Vector3(-hw, hMarco * 0.5f, 0f), new Vector3(grosorMuro, hMarco, largoArena), matOscuro, false);

        // Barras de la rejilla unidas al marco
        float paso = anchoArena / 8f;
        for (int i = -3; i <= 3; i++)
        {
            CrearCaja(grupo.transform, $"Rejilla_X_{i}", new Vector3(0f, hMarco * 0.5f, i * paso), new Vector3(anchoArena, 0.28f, 0.42f), matOscuro, false);
            CrearCaja(grupo.transform, $"Rejilla_Z_{i}", new Vector3(i * paso, hMarco * 0.5f, 0f), new Vector3(0.42f, 0.28f, largoArena), matOscuro, false);
        }

        // Eje central que une el rotor a la rejilla
        CrearCilindro(grupo.transform, "Eje_Rotor", new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 0.5f, 1.6f), Quaternion.identity, matMetal, false);

        // Rotor central lento apoyado en el eje
        GameObject rotor = new GameObject("Rotor_Techo");
        rotor.transform.SetParent(grupo.transform, false);
        rotor.transform.localPosition = new Vector3(0f, 0.8f, 0f);

        CrearCilindro(rotor.transform, "Hub", Vector3.zero, new Vector3(4.5f, 0.36f, 4.5f), Quaternion.identity, matNeon, false);
        for (int i = 0; i < 7; i++)
        {
            float ang = i * (360f / 7f);
            float rad = ang * Mathf.Deg2Rad;
            GameObject aspa = CrearCaja(
                rotor.transform,
                $"Aspa_{i}",
                new Vector3(Mathf.Cos(rad) * 7.8f, 0f, Mathf.Sin(rad) * 7.8f),
                new Vector3(11.5f, 0.22f, 2.6f),
                matOscuro,
                false
            );
            aspa.transform.localRotation = Quaternion.Euler(10f, -ang, 0f);
        }
        rotorTecho = rotor.transform;
    }

    private void ConstruirCondensador(Transform r, string nombre, Vector3 pos, float radio, float altura)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(r, false);
        g.transform.localPosition = pos;

        float d = radio * 2f;
        CrearCilindro(g.transform, "Cuerpo", new Vector3(0f, altura * 0.5f, 0f), new Vector3(d, altura * 0.5f, d), Quaternion.identity, matOscuro, true);
        CrearCilindro(g.transform, "Banda_Amarilla", new Vector3(0f, altura * 0.65f, 0f), new Vector3(d + 0.06f, altura * 0.12f, d + 0.06f), Quaternion.identity, matNeon, false);
        CrearCilindro(g.transform, "Tapa_Aluminio", new Vector3(0f, altura + 0.04f, 0f), new Vector3(d * 0.92f, 0.05f, d * 0.92f), Quaternion.identity, matMetal, false);
    }

    private void ConstruirTransformador(Transform r, string nombre, Vector3 pos, Vector3 tam)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(r, false);
        g.transform.localPosition = pos;

        CrearCaja(g.transform, "Bloque", new Vector3(0f, tam.y * 0.5f, 0f), tam, matOscuro, true);
        CrearCaja(g.transform, "Bobina_Cobre", new Vector3(0f, tam.y * 0.55f, 0f), new Vector3(tam.x * 1.06f, tam.y * 0.45f, tam.z * 0.65f), matCobre, false);
        CrearCaja(g.transform, "Tira_Neon", new Vector3(0f, tam.y + 0.05f, 0f), new Vector3(tam.x * 0.9f, 0.08f, tam.z * 0.9f), matNeon, false);
    }

    private void ConstruirDisipador(Transform r, string nombre, Vector3 pos)
    {
        GameObject g = new GameObject(nombre);
        g.transform.SetParent(r, false);
        g.transform.localPosition = pos;

        CrearCaja(g.transform, "Base", new Vector3(0f, 1.1f, 0f), new Vector3(2.8f, 2.2f, 0.6f), matMetal, true);
        for (int i = -2; i <= 2; i++)
        {
            CrearCaja(g.transform, $"Aleta_{i}", new Vector3(i * 0.55f, 1.25f, -0.35f), new Vector3(0.16f, 2.5f, 0.5f), matMetal, false);
        }
        CrearCaja(g.transform, "Linea_Energia", new Vector3(0f, 2.55f, 0f), new Vector3(2.8f, 0.1f, 0.65f), matNeon, false);
    }

    private void ConstruirCablesPared(Transform r, float hw, float hl)
    {
        // Cables en los lados (amarillo/negro)
        for (int i = 0; i < 3; i++)
        {
            float y = 1.6f + i * 0.75f;
            Material m = (i % 2 == 0) ? matNeon : matCableNegro;
            CrearCaja(r, $"Cable_Izq_{i}", new Vector3(-hw + 0.2f, y, 0f), new Vector3(0.26f, 0.26f, largoArena - 1f), m, false);
            CrearCaja(r, $"Cable_Der_{i}", new Vector3(hw - 0.2f, y, 0f), new Vector3(0.26f, 0.26f, largoArena - 1f), m, false);
        }
    }

    private GameObject CrearCaja(Transform padre, string nombre, Vector3 pos, Vector3 scale, Material mat, bool conCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (!conCollider) QuitarCollider(go);
        ConfigurarRenderer(go, mat);
        return go;
    }

    private GameObject CrearCilindro(Transform padre, string nombre, Vector3 pos, Vector3 scale, Quaternion rot, Material mat, bool conCollider)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        if (!conCollider)
        {
            QuitarCollider(go);
        }
        else
        {
            // Evitar el bug de CapsuleCollider escalado en cilindros anchos/bajos
            Collider old = go.GetComponent<Collider>();
            if (old != null)
            {
                if (Application.isPlaying) Destroy(old);
                else DestroyImmediate(old);
            }
            MeshCollider mc = go.AddComponent<MeshCollider>();
            mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
            mc.convex = false;
        }
        ConfigurarRenderer(go, mat);
        return go;
    }

    private void QuitarCollider(GameObject go)
    {
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Destroy(col);
            else DestroyImmediate(col);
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

    private Material CrearMat(string nombre, Color baseColor, float metalico, float suavidad, bool emisivo)
    {
        Material m = new Material(shaderLit);
        m.name = nombre;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseColor);
        else m.color = baseColor;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metalico);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", suavidad);
        if (emisivo)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", baseColor * 2.2f);
        }
        return m;
    }
}

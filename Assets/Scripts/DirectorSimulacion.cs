using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Reproduce en Unity la jornada que calculo Python (Assets/StreamingAssets/eventos.json).
// Python decide QUE pasa; este script solo lo dibuja.
//
// No hace falta configurarlo: al darle Play se crea solo si la escena no tiene uno.
// Tambien puedes ponerlo en un GameObject vacio para ajustar sus valores en el Inspector.
public class DirectorSimulacion : MonoBehaviour
{
    public static DirectorSimulacion Instancia { get; private set; }
    public static float VelocidadActual { get; private set; }

    [Header("Reloj")]
    [Tooltip("Minutos simulados que pasan por cada segundo real.")]
    public float minutosPorSegundo = 1f;
    [Tooltip("Hora de apertura de la casilla.")]
    public int horaApertura = 8;
    [Tooltip("Que tan rapido caminan los votantes, en unidades por minuto simulado.")]
    public float unidadesPorMinuto = 12f;

    // ---- Distribucion de la casilla (vista desde arriba: entrada a la izquierda, salida a la derecha)
    static readonly Vector3 Entrada = new Vector3(-17f, 0f, 0f);
    static readonly Vector3 InicioFilaVerificacion = new Vector3(-6f, 0f, 0f);
    static readonly Vector3 InicioFilaMampara = new Vector3(3f, 0f, 0f);
    static readonly Vector3 PuestoUrna = new Vector3(9.2f, 0f, 0f);
    static readonly Vector3 PosicionUrna = new Vector3(10f, 0f, 0f);
    static readonly Vector3 InicioFilaUrna = new Vector3(9.2f, 0f, 1.6f);
    static readonly Vector3 Salida = new Vector3(17f, 0f, 0f);
    const float Separacion = 0.9f;

    static readonly Vector3[] PuestosVerificacion =
    {
        new Vector3(-3f, 0f, -3.5f), new Vector3(-3f, 0f, 0f), new Vector3(-3f, 0f, 3.5f)
    };
    static readonly Vector3[] PuestosMampara =
    {
        new Vector3(6f, 0f, -2.5f), new Vector3(6f, 0f, 2.5f)
    };

    // ---- Colores
    static readonly Color ColorVotante = new Color(0.25f, 0.5f, 0.95f);
    static readonly Color ColorPreferente = new Color(0.65f, 0.35f, 0.9f);
    static readonly Color ColorYaVoto = new Color(0.2f, 0.75f, 0.35f);
    static readonly Color ColorAbandona = new Color(0.9f, 0.3f, 0.25f);

    // ---- Estado
    ArchivoSimulacion datos;
    string error;
    int indice;
    float tiempoSim;
    bool pausado;
    readonly Dictionary<int, VotanteVisual> votantes = new Dictionary<int, VotanteVisual>();
    GameObject urna;
    bool urnaRobada;
    float alertaHasta = -1f;
    string alerta = "";

    int enFilaVerificacion, enFilaMampara, votaron, abandonaron, boletasEnUrna;

    Shader shaderLit;
    Font fuente;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearSiNoExiste()
    {
        if (FindAnyObjectByType<DirectorSimulacion>() == null)
        {
            new GameObject("DirectorSimulacion").AddComponent<DirectorSimulacion>();
        }
    }

    void Awake()
    {
        Instancia = this;
        shaderLit = Shader.Find("Universal Render Pipeline/Lit");
        if (shaderLit == null) shaderLit = Shader.Find("Standard");
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    void Start()
    {
        CargarEventos();
        ConstruirCasilla();
        AcomodarCamara();
    }

    void CargarEventos()
    {
        string ruta = Path.Combine(Application.streamingAssetsPath, "eventos.json");
        if (!File.Exists(ruta))
        {
            error = "No encontre " + ruta + "\nCorre Simulacion/Ih-Simulation_Core.py para generarlo.";
            Debug.LogError(error);
            return;
        }
        datos = JsonUtility.FromJson<ArchivoSimulacion>(File.ReadAllText(ruta));
        Debug.Log($"Simulacion cargada: {datos.eventos.Length} acciones.");
    }

    // ------------------------------------------------------------------
    // RELOJ: avanza el tiempo y ejecuta los eventos cuyo minuto ya llego
    // ------------------------------------------------------------------
    void Update()
    {
        VelocidadActual = pausado ? 0f : unidadesPorMinuto * minutosPorSegundo;
        if (datos == null || pausado) return;

        if (indice < datos.eventos.Length)
        {
            tiempoSim += Time.deltaTime * minutosPorSegundo;
        }

        while (indice < datos.eventos.Length && datos.eventos[indice].t <= tiempoSim)
        {
            Procesar(datos.eventos[indice]);
            indice++;
        }
    }

    void Procesar(EventoSimulacion e)
    {
        VotanteVisual v = e.votante > 0 ? ObtenerVotante(e) : null;

        switch (e.accion)
        {
            case "llega_forma":
                break; // su lugar en la fila lo da AcomodarFilas
            case "llega_preferente":
                Alerta($"Votante {e.votante} pide pase preferente", 2f);
                break;
            case "abandona":
                abandonaron++;
                v.CambiarColor(ColorAbandona);
                v.IrA(InicioFilaVerificacion + new Vector3(-2f, 0f, -2f));
                v.SalirYDesaparecer(Entrada + new Vector3(0f, 0f, -3f));
                break;
            case "inicia_verificacion":
                v.IrA(PuestosVerificacion[e.recurso]);
                break;
            case "fin_verificacion":
                break; // pasa a la fila de mamparas (AcomodarFilas)
            case "inicia_mampara":
                v.IrA(PuestosMampara[e.recurso]);
                break;
            case "camina_urna":
                v.IrA(PuestoUrna);
                break;
            case "espera_urna":
                break; // se queda en la fila de la urna (AcomodarFilas)
            case "deposita":
                boletasEnUrna = e.extra;
                v.IrA(PuestoUrna);
                v.CambiarColor(ColorYaVoto);
                break;
            case "sale":
                votaron++;
                v.SalirYDesaparecer(Salida);
                break;
            case "robo":
                urnaRobada = true;
                boletasEnUrna = 0;
                urna.SetActive(false);
                Alerta($"ROBO DE URNA: se pierden {e.extra} votos", 6f);
                break;
            case "urna_repuesta":
                urnaRobada = false;
                urna.SetActive(true);
                Alerta("Los funcionarios reponen la urna", 3f);
                break;
            default:
                Debug.LogWarning("Accion desconocida: " + e.accion);
                break;
        }

        AcomodarFilas(e);
    }

    // Coloca a cada votante en su lugar segun el orden de las filas que manda Python.
    void AcomodarFilas(EventoSimulacion e)
    {
        Formar(e.filaVerificacion, InicioFilaVerificacion, Vector3.left);
        Formar(e.filaMampara, InicioFilaMampara, Vector3.back);
        Formar(e.filaUrna, InicioFilaUrna, Vector3.forward);
        enFilaVerificacion = e.filaVerificacion != null ? e.filaVerificacion.Length : 0;
        enFilaMampara = e.filaMampara != null ? e.filaMampara.Length : 0;
    }

    void Formar(int[] fila, Vector3 inicio, Vector3 direccion)
    {
        if (fila == null) return;
        for (int i = 0; i < fila.Length; i++)
        {
            if (votantes.TryGetValue(fila[i], out var v))
            {
                v.IrA(inicio + direccion * (Separacion * i));
            }
        }
    }

    VotanteVisual ObtenerVotante(EventoSimulacion e)
    {
        if (votantes.TryGetValue(e.votante, out var existente)) return existente;

        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        go.name = $"Votante {e.votante:00}";
        go.transform.localScale = new Vector3(0.55f, 0.5f, 0.55f);
        go.transform.position = Entrada + new Vector3(0f, 0.5f, 0f);
        Destroy(go.GetComponent<Collider>());

        var v = go.AddComponent<VotanteVisual>();
        v.Inicializar(e.votante, e.preferente ? ColorPreferente : ColorVotante);
        Etiqueta(e.votante.ToString(), go.transform, new Vector3(0f, 1.5f, 0f), 0.09f, Color.white);

        votantes[e.votante] = v;
        return v;
    }

    public void OlvidarVotante(int id) => votantes.Remove(id);

    // Vuelve a empezar la jornada desde el minuto 0.
    void Reiniciar()
    {
        foreach (var v in votantes.Values)
        {
            if (v != null) Destroy(v.gameObject);
        }
        votantes.Clear();
        indice = 0;
        tiempoSim = 0f;
        enFilaVerificacion = enFilaMampara = votaron = abandonaron = boletasEnUrna = 0;
        urnaRobada = false;
        urna.SetActive(true);
        alertaHasta = -1f;
        CargarEventos();
    }

    void Alerta(string texto, float segundos)
    {
        alerta = texto;
        alertaHasta = Time.time + segundos;
    }

    // ------------------------------------------------------------------
    // ESCENARIO: se arma con figuras simples para no depender de modelos
    // ------------------------------------------------------------------
    void ConstruirCasilla()
    {
        var piso = GameObject.CreatePrimitive(PrimitiveType.Plane);
        piso.name = "Piso";
        piso.transform.localScale = new Vector3(4f, 1f, 2f);
        Pintar(piso, new Color(0.82f, 0.8f, 0.75f));

        for (int i = 0; i < PuestosVerificacion.Length; i++)
        {
            var p = PuestosVerificacion[i];
            Caja($"Mesa verificacion {i + 1}", p + new Vector3(1.1f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 2f), new Color(0.55f, 0.38f, 0.22f));
            var funcionario = Caja($"Funcionario {i + 1}", p + new Vector3(2.1f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.5f), new Color(0.35f, 0.35f, 0.35f));
            Etiqueta($"Verificacion {i + 1}", null, p + new Vector3(1.1f, 1.6f, 0f), 0.12f, Color.black);
            funcionario.name = $"Funcionario {i + 1}";
        }

        for (int i = 0; i < PuestosMampara.Length; i++)
        {
            var p = PuestosMampara[i];
            Caja($"Mampara {i + 1}", p + new Vector3(0.9f, 0.75f, 0f), new Vector3(0.15f, 1.5f, 1.6f), new Color(0.85f, 0.85f, 0.88f));
            Caja($"Mampara {i + 1} lado A", p + new Vector3(0.2f, 0.75f, 0.8f), new Vector3(1.4f, 1.5f, 0.1f), new Color(0.85f, 0.85f, 0.88f));
            Caja($"Mampara {i + 1} lado B", p + new Vector3(0.2f, 0.75f, -0.8f), new Vector3(1.4f, 1.5f, 0.1f), new Color(0.85f, 0.85f, 0.88f));
            Etiqueta($"Mampara {i + 1}", null, p + new Vector3(0.5f, 2.1f, 0f), 0.12f, Color.black);
        }

        urna = Caja("Urna", PosicionUrna + new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f), new Color(0.9f, 0.9f, 0.95f));
        Etiqueta("Urna", null, PosicionUrna + new Vector3(0f, 1.6f, 0f), 0.12f, Color.black);

        Etiqueta("Entrada", null, Entrada + new Vector3(0f, 0.2f, -1.5f), 0.14f, Color.black);
        Etiqueta("Salida", null, Salida + new Vector3(0f, 0.2f, -1.5f), 0.14f, Color.black);
    }

    GameObject Caja(string nombre, Vector3 posicion, Vector3 tamano, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nombre;
        go.transform.position = posicion;
        go.transform.localScale = tamano;
        Pintar(go, color);
        return go;
    }

    void Pintar(GameObject go, Color color)
    {
        var mat = new Material(shaderLit);
        mat.SetColor("_BaseColor", color);
        mat.color = color;
        go.GetComponent<Renderer>().material = mat;
    }

    void Etiqueta(string texto, Transform padre, Vector3 posicion, float tamano, Color color)
    {
        var go = new GameObject("Etiqueta " + texto);
        if (padre != null)
        {
            go.transform.SetParent(padre, false);
            go.transform.localPosition = posicion;
        }
        else
        {
            go.transform.position = posicion;
        }

        var tm = go.AddComponent<TextMesh>();
        tm.text = texto;
        tm.font = fuente;
        tm.fontSize = 48;
        tm.characterSize = tamano;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = color;
        go.GetComponent<MeshRenderer>().material = fuente.material;

        var cam = Camera.main;
        if (cam != null) go.transform.rotation = cam.transform.rotation;
        go.AddComponent<MirarCamara>();
    }

    void AcomodarCamara()
    {
        var cam = Camera.main;
        if (cam == null) return;
        cam.transform.position = new Vector3(0f, 17f, -15f);
        cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
        cam.fieldOfView = 55f;
    }

    // ------------------------------------------------------------------
    // INTERFAZ: reloj, contadores, controles y escrutinio final
    // ------------------------------------------------------------------
    void OnGUI()
    {
        var estilo = new GUIStyle(GUI.skin.label) { fontSize = 16 };
        estilo.normal.textColor = Color.white;

        if (error != null)
        {
            GUI.Box(new Rect(10, 10, 620, 70), "");
            GUI.Label(new Rect(20, 15, 600, 60), error, estilo);
            return;
        }
        if (datos == null) return;

        int minuto = Mathf.FloorToInt(tiempoSim);
        int hora = horaApertura + minuto / 60;
        string reloj = $"{hora:00}:{minuto % 60:00}";

        GUI.Box(new Rect(10, 10, 270, 230), "");
        GUI.Label(new Rect(20, 15, 260, 25), $"Hora: {reloj}  (minuto {minuto})", estilo);
        GUI.Label(new Rect(20, 40, 260, 25), $"Fila verificacion: {enFilaVerificacion}", estilo);
        GUI.Label(new Rect(20, 62, 260, 25), $"Fila mamparas: {enFilaMampara}", estilo);
        GUI.Label(new Rect(20, 84, 260, 25), $"Votaron: {votaron}", estilo);
        GUI.Label(new Rect(20, 106, 260, 25), $"Abandonaron: {abandonaron}", estilo);
        GUI.Label(new Rect(20, 128, 260, 25), urnaRobada ? "Urna: ROBADA" : $"Boletas en urna: {boletasEnUrna}", estilo);

        GUI.Label(new Rect(20, 158, 260, 25), $"Velocidad: x{minutosPorSegundo:0.#} min/seg", estilo);
        if (GUI.Button(new Rect(20, 185, 40, 25), "x1")) minutosPorSegundo = 1f;
        if (GUI.Button(new Rect(65, 185, 40, 25), "x2")) minutosPorSegundo = 2f;
        if (GUI.Button(new Rect(110, 185, 40, 25), "x5")) minutosPorSegundo = 5f;
        if (GUI.Button(new Rect(155, 185, 55, 25), pausado ? "Seguir" : "Pausa")) pausado = !pausado;
        if (GUI.Button(new Rect(215, 185, 55, 25), "Reset")) Reiniciar();

        if (Time.time < alertaHasta)
        {
            var estiloAlerta = new GUIStyle(GUI.skin.box) { fontSize = 22, fontStyle = FontStyle.Bold };
            estiloAlerta.normal.textColor = urnaRobada ? new Color(1f, 0.4f, 0.35f) : Color.white;
            GUI.Box(new Rect(Screen.width / 2f - 250, 15, 500, 45), alerta, estiloAlerta);
        }

        bool termino = indice >= datos.eventos.Length && votantes.Count == 0;
        if (termino && datos.resumen != null) DibujarEscrutinio(estilo);
    }

    void DibujarEscrutinio(GUIStyle estilo)
    {
        var r = datos.resumen;
        float alto = 150 + r.partidos.Length * 22;
        float x = Screen.width - 290;
        GUI.Box(new Rect(x, 10, 280, alto), "");
        GUI.Label(new Rect(x + 10, 15, 260, 25), "ESCRUTINIO", estilo);

        int ganador = 0;
        for (int i = 0; i < r.partidos.Length; i++)
        {
            GUI.Label(new Rect(x + 10, 40 + i * 22, 260, 25), $"{r.partidos[i]}: {r.votos[i]}", estilo);
            if (r.partidos[i] != "Nulo" && r.votos[i] > r.votos[ganador]) ganador = i;
        }

        float y = 45 + r.partidos.Length * 22;
        GUI.Label(new Rect(x + 10, y, 260, 25), $"Mas votado: {r.partidos[ganador]}", estilo);
        GUI.Label(new Rect(x + 10, y + 22, 260, 25), $"Votos perdidos por robo: {r.votosRobados}", estilo);
        GUI.Label(new Rect(x + 10, y + 44, 260, 25), $"Participacion: {100f * r.finalizaron / r.totalVotantes:0.#}%", estilo);
        GUI.Label(new Rect(x + 10, y + 66, 260, 25), $"Promedio: {r.promedio:0.##} min", estilo);
    }
}

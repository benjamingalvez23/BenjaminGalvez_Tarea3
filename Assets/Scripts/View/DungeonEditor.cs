using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public enum Herramienta { Pincel, Sala, Candado }

public partial class DungeonEditor : MonoBehaviour
{
    public DungeonRenderer vista;
    public int ancho = 40;
    public int alto = 24;
    public EvolutionConfig cfg = new EvolutionConfig();

    const float TopH = 36f, LeftW = 200f, RightW = 320f, StatusH = 26f, ToolH = 62f, ToolW = 520f;
    const int WfcIntentos = 30;

    float s = 1f, vw = 1280f, vh = 720f;
    Rect rTop, rLeft, rRight, rStatus, rTool, rCanvas;
    int anchoPantalla, altoPantalla;
    float pxTile = 15f;

    // Mapa y herramientas
    DungeonGrid grid;
    TileType seleccionado = TileType.Suelo;
    Herramienta herramienta = Herramienta.Pincel;
    Camera cam;
    readonly List<DungeonGrid> undo = new List<DungeonGrid>();

    // Trazo del mouse
    int botonTrazo = -1;
    DungeonGrid snapTrazo;
    bool cambioTrazo;
    Vector2Int ini, fin;
    Vector2Int hover = new Vector2Int(-1, -1);

    // Evaluación
    FitnessEvaluator evaluador = new FitnessEvaluator();
    FitnessResult fit;
    ValidationResult resultado;
    bool sucio = true;

    // Genético
    EvolutionaryOptimizer opt = new EvolutionaryOptimizer();
    int versionVista = -1;
    bool corriendoPrev;
    int candIdx = -1;

    // WFC e híbrido
    WFCGenerator wfc = new WFCGenerator();
    WFCModel modelo;
    bool modeloSucio = true;
    float modeloMs;
    string wfcMensaje = "";
    bool ocupadoExt;
    bool cancelarExt;
    int wfcContador;

    // Experimentos
    ExperimentRunner exp = new ExperimentRunner();
    int expN = 10;
    string expMensaje = "";

    bool Ocupado { get { return opt.Corriendo || ocupadoExt; } }

    // ================= ciclo de vida =================

    void Start()
    {
        cam = Camera.main;
        grid = new DungeonGrid(ancho, alto);
        vista.Init();
        vista.RenderAll(grid);
        AjustarCamara();
        Revalidar();
    }

    void Layout()
    {
        s = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.7f, 2.5f);
        vw = Screen.width / s;
        vh = Screen.height / s;
        rTop = new Rect(0, 0, vw, TopH);
        rLeft = new Rect(0, TopH, LeftW, vh - TopH);
        rRight = new Rect(vw - RightW, TopH, RightW, vh - TopH);
        float cw = vw - LeftW - RightW;
        rStatus = new Rect(LeftW, vh - StatusH, cw, StatusH);
        float tw = Mathf.Min(ToolW, cw - 16f);
        rTool = new Rect(LeftW + (cw - tw) / 2f, vh - StatusH - ToolH - 8f, tw, ToolH);
        rCanvas = new Rect(LeftW, TopH, cw, vh - TopH - StatusH - ToolH - 16f);
    }

    // Centra el mapa dentro del área libre del centro.
    void AjustarCamara()
    {
        Layout();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.17f, 0.18f, 0.22f);

        float pxv = Mathf.Min(rCanvas.width / (ancho + 2f), rCanvas.height / (alto + 2f));
        float px = Mathf.Max(pxv * s, 4f);
        pxTile = px;
        cam.orthographicSize = Screen.height / (2f * px);

        float cx = (rCanvas.x + rCanvas.width / 2f) * s;
        float cyTop = (rCanvas.y + rCanvas.height / 2f) * s;
        float dx = cx - Screen.width / 2f;
        float dy = Screen.height / 2f - cyTop;
        cam.transform.position = new Vector3(ancho / 2f - dx / px, alto / 2f - dy / px, -10f);

        anchoPantalla = Screen.width;
        altoPantalla = Screen.height;
    }

    void Update()
    {
        if (Screen.width != anchoPantalla || Screen.height != altoPantalla) AjustarCamara();
        else Layout();

        if (Input.GetKeyDown(KeyCode.Escape)) mostrarAyuda = false;
        bool bloqueado = mostrarAyuda;

        if (!bloqueado) Atajos();

        if (!bloqueado && !Ocupado) ManejarMouse();
        else
        {
            if (botonTrazo >= 0) TerminarTrazo();
            hover = new Vector2Int(-1, -1);
        }

        SincronizarConOptimizador();

        if (sucio)
        {
            Revalidar();
            sucio = false;
        }
    }

    void Atajos()
    {
        if (Input.GetKeyDown(KeyCode.X)) CancelarTodo();
        if (Ocupado) return;

        for (int i = 0; i < 9; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i)) ElegirTile((TileType)i);
        if (Input.GetKeyDown(KeyCode.Alpha0)) ElegirTile((TileType)9);

        if (Input.GetKeyDown(KeyCode.B)) herramienta = Herramienta.Pincel;
        if (Input.GetKeyDown(KeyCode.R)) herramienta = Herramienta.Sala;
        if (Input.GetKeyDown(KeyCode.C)) herramienta = Herramienta.Candado;

        if (Input.GetKeyDown(KeyCode.G)) Evolucionar();
        if (Input.GetKeyDown(KeyCode.W)) GenerarWFC();
        if (Input.GetKeyDown(KeyCode.H)) Hibrido();
        if (Input.GetKeyDown(KeyCode.Z)) Deshacer();
    }

    void ElegirTile(TileType t)
    {
        seleccionado = t;
        herramienta = Herramienta.Pincel;
    }

    void CancelarTodo()
    {
        opt.Cancelar = true;
        cancelarExt = true;
        exp.Cancelar();
    }

    void Aviso(string t)
    {
        toast = t;
        toastHasta = Time.realtimeSinceStartup + 4f;
    }

    // Mientras evoluciona, mostramos en pantalla al mejor individuo actual.
    void SincronizarConOptimizador()
    {
        if (opt.MejorActual != null && opt.Version != versionVista &&
            (opt.Corriendo || corriendoPrev))
        {
            versionVista = opt.Version;
            grid = opt.MejorActual.Clone();
            vista.RenderAll(grid);
            sucio = true;
        }
        if (corriendoPrev && !opt.Corriendo)
            candIdx = opt.Candidatos.Count > 0 ? 0 : -1;
        corriendoPrev = opt.Corriendo;
    }

    void Revalidar()
    {
        fit = evaluador.Evaluar(grid);
        resultado = fit.Validacion;
        vista.RenderAlcance(resultado.Alcanzable, true);
    }

    // ================= mouse y herramientas =================

    void ManejarMouse()
    {
        Vector2 mv = new Vector2(Input.mousePosition.x / s, (Screen.height - Input.mousePosition.y) / s);
        bool sobreUI = rTop.Contains(mv) || rLeft.Contains(mv) || rRight.Contains(mv) ||
                       rStatus.Contains(mv) || rTool.Contains(mv);

        Vector3 w = cam.ScreenToWorldPoint(Input.mousePosition);
        int x = Mathf.FloorToInt(w.x), y = Mathf.FloorToInt(w.y);
        bool dentro = !sobreUI && grid.InBounds(x, y);
        hover = dentro ? new Vector2Int(x, y) : new Vector2Int(-1, -1);

        if (botonTrazo < 0)
        {
            if (!dentro) return;
            if (Input.GetMouseButtonDown(0)) IniciarTrazo(0, x, y);
            else if (Input.GetMouseButtonDown(1)) IniciarTrazo(1, x, y);
            return;
        }

        int cx = Mathf.Clamp(x, 0, ancho - 1), cy = Mathf.Clamp(y, 0, alto - 1);
        if (!Input.GetMouseButton(botonTrazo)) { TerminarTrazo(); return; }
        if (cx == fin.x && cy == fin.y) return;

        if (herramienta == Herramienta.Pincel) PintarLinea(fin, new Vector2Int(cx, cy));
        fin = new Vector2Int(cx, cy);
    }

    void IniciarTrazo(int boton, int x, int y)
    {
        botonTrazo = boton;
        snapTrazo = grid.Clone();
        cambioTrazo = false;
        ini = new Vector2Int(x, y);
        fin = ini;
        if (herramienta == Herramienta.Pincel) PintarEn(x, y);
    }

    void TerminarTrazo()
    {
        if (botonTrazo < 0) return;
        if (herramienta != Herramienta.Pincel) AplicarRect();
        if (cambioTrazo)
        {
            PushUndo(snapTrazo);
            sucio = true;
        }
        botonTrazo = -1;
        snapTrazo = null;
    }

    // Pincel: clic izquierdo pinta el tile elegido, clic derecho lo vuelve pared.
    void PintarEn(int x, int y)
    {
        if (!grid.InBounds(x, y)) return;
        CambiarTile(x, y, botonTrazo == 1 ? TileType.Pared : seleccionado);
    }

    void PintarLinea(Vector2Int a, Vector2Int b)
    {
        int pasos = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        for (int i = 1; i <= pasos; i++)
        {
            int px = a.x + Mathf.RoundToInt((b.x - a.x) * i / (float)pasos);
            int py = a.y + Mathf.RoundToInt((b.y - a.y) * i / (float)pasos);
            PintarEn(px, py);
        }
    }

    // Sala: rellena de suelo solo lo que es pared. Clic der: pared.
    // Candado: bloquea el rectángulo. Clic der: libera.
    void AplicarRect()
    {
        int x0 = Mathf.Min(ini.x, fin.x), x1 = Mathf.Max(ini.x, fin.x);
        int y0 = Mathf.Min(ini.y, fin.y), y1 = Mathf.Max(ini.y, fin.y);
        bool der = botonTrazo == 1;
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                if (herramienta == Herramienta.Sala)
                {
                    if (der) CambiarTile(x, y, TileType.Pared);
                    else if (grid.Tiles[x, y] == TileType.Pared) CambiarTile(x, y, TileType.Suelo);
                }
                else CambiarLock(x, y, !der);
            }
    }

    void CambiarTile(int x, int y, TileType t)
    {
        if (grid.Tiles[x, y] == t) return;
        if (!grid.TrySet(x, y, t)) return;
        cambioTrazo = true;
        if (t == TileType.Inicio) vista.RenderAll(grid);
        else vista.RenderCell(grid, x, y);
        sucio = true;
    }

    void CambiarLock(int x, int y, bool valor)
    {
        if (grid.Locked[x, y] == valor) return;
        grid.SetLock(x, y, valor);
        cambioTrazo = true;
        vista.RenderCell(grid, x, y);
    }

    // ================= deshacer / limpiar =================

    void PushUndo(DungeonGrid snapshot)
    {
        undo.Add(snapshot);
        if (undo.Count > 40) undo.RemoveAt(0);
    }

    void Deshacer()
    {
        if (Ocupado || undo.Count == 0) return;
        grid = undo[undo.Count - 1];
        undo.RemoveAt(undo.Count - 1);
        vista.RenderAll(grid);
        candIdx = -1;
        sucio = true;
    }

    void MapaNuevo()
    {
        if (Ocupado) return;
        PushUndo(grid.Clone());
        grid = new DungeonGrid(ancho, alto);
        vista.RenderAll(grid);
        candIdx = -1;
        sucio = true;
    }

    // ================= genético =================

    void Evolucionar()
    {
        if (Ocupado) return;
        PushUndo(grid.Clone());
        versionVista = -1;
        candIdx = -1;
        opt.SemillasExtra.Clear();
        StartCoroutine(opt.Correr(grid.Clone(), evaluador, cfg));
    }

    void SeleccionarCandidato(int delta)
    {
        int n = opt.Candidatos.Count;
        if (n == 0) return;
        candIdx = (candIdx + delta + n) % n;
        grid = opt.Candidatos[candIdx].Clone();
        vista.RenderAll(grid);
        sucio = true;
    }

    // ================= WFC e híbrido =================

    bool HayCandados()
    {
        for (int x = 0; x < ancho; x++)
            for (int y = 0; y < alto; y++)
                if (grid.Locked[x, y]) return true;
        return false;
    }

    // Si hay candados, WFC también aprende del mapa actual para que lo bloqueado encaje.
    void ConstruirModelo()
    {
        float t0 = Time.realtimeSinceStartup;
        var ejemplos = WFCExamples.Cargar();
        if (HayCandados()) ejemplos.Add(WFCExamples.Copiar(grid));
        modelo = WFCModel.Construir(ejemplos, false);
        modeloMs = (Time.realtimeSinceStartup - t0) * 1000f;
        modeloSucio = false;
    }

    bool NecesitaModelo()
    {
        return modelo == null || modeloSucio || HayCandados();
    }

    System.Random NuevoRng()
    {
        wfcContador++;
        int baseSeed = cfg.Semilla != 0 ? cfg.Semilla : System.Environment.TickCount;
        return new System.Random(baseSeed + wfcContador);
    }

    void GenerarWFC()
    {
        if (Ocupado) return;
        candIdx = -1;
        StartCoroutine(CorrerWFC());
    }

    IEnumerator CorrerWFC()
    {
        ocupadoExt = true;
        wfcMensaje = "Aprendiendo patrones…";
        if (NecesitaModelo()) ConstruirModelo();
        wfcMensaje = "Generando con WFC…";

        var rng = NuevoRng();
        DungeonGrid antes = grid.Clone();
        yield return StartCoroutine(wfc.Generar(modelo, antes, WfcIntentos, true, rng));

        if (wfc.Exito)
        {
            DungeonGrid r = wfc.Resultado;
            DungeonOperators.Reparar(r, rng);   // deja un Inicio y una Salida
            PushUndo(antes);
            grid = r;
            vista.RenderAll(grid);
            sucio = true;
        }
        wfcMensaje = wfc.Mensaje;
        ocupadoExt = false;
    }

    void Hibrido()
    {
        if (Ocupado) return;
        StartCoroutine(CorrerHibrido());
    }

    // WFC fabrica la población inicial y el genético la mejora.
    IEnumerator CorrerHibrido()
    {
        ocupadoExt = true;
        cancelarExt = false;
        versionVista = -1;
        candIdx = -1;

        wfcMensaje = "Aprendiendo patrones…";
        if (NecesitaModelo()) ConstruirModelo();

        var rng = NuevoRng();
        DungeonGrid plantilla = grid.Clone();
        opt.SemillasExtra.Clear();

        int objetivo = Mathf.Max(4, cfg.Poblacion / 2);
        int maxCorridas = objetivo * 2;
        int corridas = 0;

        while (opt.SemillasExtra.Count < objetivo && corridas < maxCorridas && !cancelarExt)
        {
            corridas++;
            wfcMensaje = "Semillas con WFC: " + opt.SemillasExtra.Count + "/" + objetivo;
            yield return StartCoroutine(wfc.Generar(modelo, plantilla, 8, true, rng));

            if (wfc.Exito)
            {
                DungeonGrid sm = wfc.Resultado;
                DungeonOperators.Reparar(sm, rng);
                opt.SemillasExtra.Add(sm);
            }
            else if (wfc.Intentos == 0) break;   // los bloqueos no encajan: no tiene sentido seguir
        }

        wfcMensaje = opt.SemillasExtra.Count + " semillas WFC listas. Evolucionando…";
        if (!cancelarExt)
        {
            PushUndo(plantilla.Clone());
            yield return StartCoroutine(opt.Correr(plantilla, evaluador, cfg));
        }

        opt.SemillasExtra.Clear();
        wfcMensaje = cancelarExt ? "Híbrido cancelado." : "Híbrido terminado.";
        ocupadoExt = false;
    }

    void GuardarEjemplo()
    {
        if (Ocupado) return;
        if (!resultado.Valido)
        {
            Aviso("Solo se guardan mapas jugables como ejemplo.");
            return;
        }
        if (DungeonOperators.Esparso(grid))
        {
            Aviso("El mapa está casi vacío: dibuja algo más.");
            return;
        }
        WFCExamples.GuardarUsuario(grid);
        modeloSucio = true;
        Aviso("Ejemplo guardado (tienes " + WFCExamples.CantidadUsuario + ").");
    }

    void BorrarEjemplos()
    {
        if (Ocupado) return;
        WFCExamples.BorrarUsuario();
        modeloSucio = true;
        Aviso("Tus ejemplos se borraron.");
    }

    // ================= experimentos =================

    void EjecutarExperimentos()
    {
        if (Ocupado) return;
        StartCoroutine(CorrerExperimentos());
    }

    IEnumerator CorrerExperimentos()
    {
        ocupadoExt = true;
        expMensaje = "";
        yield return StartCoroutine(exp.Correr(this, expN, cfg, ancho, alto));
        expMensaje = exp.Estado;
        ocupadoExt = false;
    }

    void GuardarExperimentos()
    {
        if (exp.Grupos.Count == 0) { Aviso("Primero corre los experimentos."); return; }
        try
        {
            string dir = Application.persistentDataPath;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "experimentos_resumen.csv"),
                                        exp.CsvResumen(), Encoding.UTF8);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "experimentos_corridas.csv"),
                                        exp.CsvCorridas(), Encoding.UTF8);
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "experimentos_curvas.csv"),
                                        exp.CsvCurvas(), Encoding.UTF8);
            expMensaje = "CSV guardados en: " + dir;
            Debug.Log(expMensaje);
            Aviso(expMensaje);
        }
        catch (System.Exception e)
        {
            expMensaje = "No se pudo guardar: " + e.Message;
            Aviso(expMensaje);
        }
    }
}
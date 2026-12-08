using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class GrupoResultado
{
    public string Nombre;
    public int Corridas, Jugables, Fallos;
    public bool Omitido;
    public string Nota = "";
    public int Patrones;
    public int Intentos, Contradicciones;      // solo grupos de WFC
    public int LocksOk, LocksTotal;
    public float Diversidad;

    public List<float> Fitness = new List<float>();
    public List<float> Tiempos = new List<float>();
    public List<float> Fidelidad = new List<float>();
    public List<float> Gen0 = new List<float>();
    public List<float> GenValido = new List<float>();
    public List<float> Evals = new List<float>();
    public List<DungeonGrid> Mapas = new List<DungeonGrid>();
    public List<string> Filas = new List<string>();

    public float[] CurvaMejor = new float[0];
    public float[] CurvaValidos = new float[0];
    public int[] CurvaN = new int[0];

    public string Detalle()
    {
        if (Omitido) return Nota;
        if (Corridas == 0) return "sin datos";
        var sb = new StringBuilder();
        if (Patrones > 0) sb.Append("patrones " + Patrones);
        if (Intentos > 0)
        {
            sb.Append(" | éxito WFC " + (100f * (Corridas - Fallos) / Corridas).ToString("0") +
                      "% | contradicción por intento " +
                      (100f * Contradicciones / Intentos).ToString("0") + "%");
        }
        if (Gen0.Count > 0)
        {
            sb.Append(" | fitness gen 0: " + ExperimentRunner.Media(Gen0).ToString("0.00") +
                      " | 1ª gen con jugable: " + ExperimentRunner.Media(GenValido).ToString("0.0") +
                      " | evaluaciones: " + ExperimentRunner.Media(Evals).ToString("0"));
        }
        if (LocksTotal > 0)
            sb.Append(" | candados respetados: " + LocksOk + "/" + LocksTotal);
        return sb.ToString();
    }
}

public class ExperimentRunner
{
    public const int SemillaBase = 12345;

    public bool Corriendo { get; private set; }
    public List<GrupoResultado> Grupos = new List<GrupoResultado>();
    public string Estado = "";
    public float Progreso;

    bool cancelar;
    int hechos, pasosTotales;
    EvolutionaryOptimizer optX;
    WFCGenerator wfcX;

    public void Cancelar()
    {
        cancelar = true;
        if (optX != null) optX.Cancelar = true;
    }

    // ================= flujo principal =================

    public IEnumerator Correr(MonoBehaviour host, int n, EvolutionConfig cfgBase, int ancho, int alto)
    {
        Corriendo = true;
        cancelar = false;
        Grupos.Clear();
        hechos = 0;
        pasosTotales = 5 * n;
        Progreso = 0f;
        optX = new EvolutionaryOptimizer();
        wfcX = new WFCGenerator();
        var ev = new FitnessEvaluator();      // pesos por defecto

        Estado = "Construyendo el modelo de WFC…";
        yield return null;

        var ejemplos = WFCExamples.Cargar();
        var modeloSin = WFCModel.Construir(ejemplos, false);
        var conjunto = new HashSet<long>(modeloSin.Codigo);   // patrones de los ejemplos originales

        // 1) WFC sin simetrías
        var g1 = Nuevo("WFC sin simetrías");
        g1.Patrones = modeloSin.P;
        for (int r = 0; r < n && !cancelar; r++)
        {
            Estado = g1.Nombre + ": corrida " + (r + 1) + "/" + n;
            yield return host.StartCoroutine(
                CorridaWFC(host, g1, modeloSin, Seed(1, r), ev, conjunto, ancho, alto));
        }
        Cerrar(g1);
        if (cancelar) { Fin(); yield break; }

        // 2) WFC con simetrías
        var g2 = Nuevo("WFC con simetrías");
        Estado = "Construyendo el modelo con simetrías…";
        yield return null;
        var modeloSim = WFCModel.Construir(ejemplos, true);
        g2.Patrones = modeloSim.P;
        if (modeloSim.P > 1500)
        {
            g2.Omitido = true;
            g2.Nota = "Omitido: " + modeloSim.P + " patrones (más de 1500)";
            hechos += n;
            Progreso = Mathf.Clamp01(hechos / (float)pasosTotales);
        }
        else
        {
            for (int r = 0; r < n && !cancelar; r++)
            {
                Estado = g2.Nombre + ": corrida " + (r + 1) + "/" + n;
                yield return host.StartCoroutine(
                    CorridaWFC(host, g2, modeloSim, Seed(2, r), ev, conjunto, ancho, alto));
            }
        }
        Cerrar(g2);
        if (cancelar) { Fin(); yield break; }

        // 3) GA solo
        var g3 = Nuevo("GA solo");
        for (int r = 0; r < n && !cancelar; r++)
        {
            Estado = g3.Nombre + ": corrida " + (r + 1) + "/" + n;
            yield return host.StartCoroutine(
                CorridaGA(host, g3, cfgBase, Seed(3, r), ev, conjunto, ancho, alto));
        }
        Cerrar(g3);
        if (cancelar) { Fin(); yield break; }

        // 4) Híbrido WFC + GA
        var g4 = Nuevo("Híbrido WFC+GA");
        g4.Patrones = modeloSin.P;
        for (int r = 0; r < n && !cancelar; r++)
        {
            Estado = g4.Nombre + ": corrida " + (r + 1) + "/" + n;
            yield return host.StartCoroutine(
                CorridaHibrida(host, g4, modeloSin, new DungeonGrid(ancho, alto), cfgBase,
                               Seed(4, r), ev, conjunto, false));
        }
        Cerrar(g4);
        if (cancelar) { Fin(); yield break; }

        // 5) Híbrido con candados (Iniciativa Mixta)
        Estado = "Preparando el experimento con candados…";
        yield return null;
        var plantilla = PlantillaConCandados(ancho, alto);
        var ejemplos2 = WFCExamples.Cargar();
        ejemplos2.Add(WFCExamples.Copiar(plantilla));          // como «Usar mapa actual»
        var modeloLock = WFCModel.Construir(ejemplos2, false);

        var g5 = Nuevo("Híbrido con candados");
        g5.Patrones = modeloLock.P;
        for (int r = 0; r < n && !cancelar; r++)
        {
            Estado = g5.Nombre + ": corrida " + (r + 1) + "/" + n;
            yield return host.StartCoroutine(
                CorridaHibrida(host, g5, modeloLock, plantilla, cfgBase,
                               Seed(5, r), ev, conjunto, true));
        }
        Cerrar(g5);

        Fin();
    }

    void Fin()
    {
        Estado = cancelar ? "Cancelado (resultados parciales)" : "Listo";
        if (!cancelar) Progreso = 1f;
        Corriendo = false;
    }

    // ================= corridas =================

    IEnumerator CorridaWFC(MonoBehaviour host, GrupoResultado g, WFCModel modelo, int seed,
                           FitnessEvaluator ev, HashSet<long> conjunto, int ancho, int alto)
    {
        var rng = new System.Random(seed);
        yield return host.StartCoroutine(
            wfcX.Generar(modelo, new DungeonGrid(ancho, alto), 30, true, rng));
        if (cancelar) yield break;

        g.Corridas++;
        g.Intentos += wfcX.Intentos;
        g.Contradicciones += wfcX.Contradicciones;

        if (!wfcX.Exito)
        {
            g.Fallos++;
            g.Filas.Add(g.Nombre + "," + g.Corridas + ",0,,," + F(wfcX.TiempoMs) + ",");
        }
        else
        {
            DungeonGrid mapa = wfcX.Resultado;
            DungeonOperators.Reparar(mapa, rng);
            Registrar(g, mapa, ev, wfcX.TiempoMs, conjunto);
        }
        Paso();
    }

    IEnumerator CorridaGA(MonoBehaviour host, GrupoResultado g, EvolutionConfig cfgBase, int seed,
                          FitnessEvaluator ev, HashSet<long> conjunto, int ancho, int alto)
    {
        var cfg = Copia(cfgBase);
        cfg.Semilla = seed;
        optX.SemillasExtra.Clear();
        yield return host.StartCoroutine(optX.Correr(new DungeonGrid(ancho, alto), ev, cfg));
        if (cancelar) yield break;

        g.Corridas++;
        Registrar(g, optX.MejorActual, ev, optX.TiempoMs, conjunto);
        RegistrarGA(g);
        Paso();
    }

    IEnumerator CorridaHibrida(MonoBehaviour host, GrupoResultado g, WFCModel modelo,
                               DungeonGrid plantilla, EvolutionConfig cfgBase, int seed,
                               FitnessEvaluator ev, HashSet<long> conjunto, bool verificarLocks)
    {
        var rng = new System.Random(seed);
        var cfg = Copia(cfgBase);
        cfg.Semilla = seed;
        optX.SemillasExtra.Clear();

        long msSemillas = 0;
        int objetivo = Math.Max(4, cfg.Poblacion / 2);
        int maxCorridas = objetivo * 2, c = 0;

        while (optX.SemillasExtra.Count < objetivo && c < maxCorridas && !cancelar)
        {
            c++;
            yield return host.StartCoroutine(wfcX.Generar(modelo, plantilla, 8, true, rng));
            msSemillas += wfcX.TiempoMs;
            if (wfcX.Exito)
            {
                DungeonGrid s = wfcX.Resultado;
                DungeonOperators.Reparar(s, rng);
                optX.SemillasExtra.Add(s);
            }
            else if (wfcX.Intentos == 0) break;     // los bloqueos no encajan con el modelo
        }
        if (cancelar) yield break;

        yield return host.StartCoroutine(optX.Correr(plantilla, ev, cfg));
        optX.SemillasExtra.Clear();
        if (cancelar) yield break;

        g.Corridas++;
        DungeonGrid mejor = optX.MejorActual;
        Registrar(g, mejor, ev, msSemillas + optX.TiempoMs, conjunto);
        RegistrarGA(g);

        if (verificarLocks)
        {
            bool ok = true;
            for (int x = 0; x < plantilla.Width && ok; x++)
                for (int y = 0; y < plantilla.Height && ok; y++)
                    if (plantilla.Locked[x, y] && mejor.Tiles[x, y] != plantilla.Tiles[x, y])
                        ok = false;
            g.LocksTotal++;
            if (ok) g.LocksOk++;
        }
        Paso();
    }

    // ================= registro y métricas =================

    GrupoResultado Nuevo(string nombre)
    {
        var g = new GrupoResultado { Nombre = nombre };
        Grupos.Add(g);
        return g;
    }

    void Paso()
    {
        hechos++;
        Progreso = Mathf.Clamp01(hechos / (float)pasosTotales);
    }

    void Registrar(GrupoResultado g, DungeonGrid mapa, FitnessEvaluator ev, float ms,
                   HashSet<long> conjunto)
    {
        FitnessResult fr = ev.Evaluar(mapa);
        bool jug = fr.Validacion.Valido;
        float fid = Fidelidad(mapa, conjunto);

        if (jug) g.Jugables++;
        g.Fitness.Add(fr.Total);
        g.Tiempos.Add(ms);
        g.Fidelidad.Add(fid);
        g.Mapas.Add(mapa);
        g.Filas.Add(g.Nombre + "," + g.Corridas + "," + (jug ? 1 : 0) + "," +
                    F(fr.Total) + "," + F(ms) + "," + F(fid));
    }

    void RegistrarGA(GrupoResultado g)
    {
        int len = optX.HistMejor.Count;
        if (len == 0) return;

        g.Gen0.Add(optX.HistMejor[0]);
        int primero = len;                         // len = "nunca hubo uno jugable"
        for (int i = 0; i < len; i++)
            if (optX.HistValidos[i] > 0f) { primero = i; break; }
        g.GenValido.Add(primero);
        g.Evals.Add(optX.Evaluaciones);

        if (g.CurvaMejor.Length < len)
        {
            Array.Resize(ref g.CurvaMejor, len);
            Array.Resize(ref g.CurvaValidos, len);
            Array.Resize(ref g.CurvaN, len);
        }
        for (int i = 0; i < len; i++)
        {
            g.CurvaMejor[i] += optX.HistMejor[i];
            g.CurvaValidos[i] += optX.HistValidos[i];
            g.CurvaN[i]++;
        }
    }

    void Cerrar(GrupoResultado g)
    {
        g.Diversidad = Diversidad(g.Mapas);
    }

    static int Seed(int grupo, int corrida)
    {
        return SemillaBase + grupo * 1000 + corrida * 7;
    }

    static EvolutionConfig Copia(EvolutionConfig c)
    {
        return new EvolutionConfig
        {
            Poblacion = c.Poblacion, Generaciones = c.Generaciones, Elite = c.Elite,
            Torneo = c.Torneo, ProbCruce = c.ProbCruce, MutMin = c.MutMin, MutMax = c.MutMax,
            Candidatos = c.Candidatos, Semilla = c.Semilla
        };
    }

    // Sala de inicio 5x5 fija (con su marco de pared) y una salida abierta hacia el este.
    static DungeonGrid PlantillaConCandados(int w, int h)
    {
        var g = new DungeonGrid(w, h);
        for (int x = 2; x <= 6; x++)
            for (int y = 2; y <= 6; y++)
                g.Tiles[x, y] = TileType.Suelo;
        g.Tiles[4, 4] = TileType.Inicio;
        g.Tiles[7, 4] = TileType.Suelo;
        for (int x = 1; x <= 7; x++)
            for (int y = 1; y <= 7; y++)
                g.Locked[x, y] = true;
        return g;
    }

    // % de patrones 3x3 del mapa que existen en los ejemplos originales.
    static float Fidelidad(DungeonGrid g, HashSet<long> conjunto)
    {
        int n = WFCModel.N, total = 0, ok = 0;
        for (int y = 0; y + n <= g.Height; y++)
            for (int x = 0; x + n <= g.Width; x++)
            {
                long c = 0;
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                        c |= (long)g.Tiles[x + i, y + j] << (4 * (i + j * n));
                total++;
                if (conjunto.Contains(c)) ok++;
            }
        return total > 0 ? 100f * ok / total : 0f;
    }

    // Distancia de Hamming promedio entre pares, como % de celdas.
    static float Diversidad(List<DungeonGrid> mapas)
    {
        if (mapas.Count < 2) return 0f;
        double suma = 0;
        int pares = 0;
        for (int i = 0; i < mapas.Count; i++)
            for (int j = i + 1; j < mapas.Count; j++)
            {
                suma += EvolutionaryOptimizer.Distancia(mapas[i], mapas[j]);
                pares++;
            }
        int celdas = mapas[0].Width * mapas[0].Height;
        return (float)(100.0 * suma / pares / celdas);
    }

    public static float Media(List<float> v)
    {
        if (v.Count == 0) return 0f;
        float s = 0f;
        foreach (float x in v) s += x;
        return s / v.Count;
    }

    public static float Desv(List<float> v)
    {
        if (v.Count < 2) return 0f;
        float m = Media(v), s = 0f;
        foreach (float x in v) s += (x - m) * (x - m);
        return Mathf.Sqrt(s / (v.Count - 1));
    }

    // ================= exportación =================

    static string F(float v)
    {
        return v.ToString("0.0000", CultureInfo.InvariantCulture);
    }

    public string TextoResumen()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Método | Jugables | Fitness | ms | Diversidad % | Fidelidad %");
        foreach (var g in Grupos)
        {
            if (g.Omitido || g.Corridas == 0)
            {
                sb.AppendLine(g.Nombre + " | " + g.Detalle());
                continue;
            }
            sb.AppendLine(g.Nombre + " | " + g.Jugables + "/" + g.Corridas + " | " +
                          Media(g.Fitness).ToString("0.00") + "±" + Desv(g.Fitness).ToString("0.00") +
                          " | " + Media(g.Tiempos).ToString("0") +
                          " | " + g.Diversidad.ToString("0") +
                          " | " + Media(g.Fidelidad).ToString("0"));
            sb.AppendLine("   " + g.Detalle());
        }
        return sb.ToString();
    }

    public string CsvResumen()
    {
        var sb = new StringBuilder();
        sb.AppendLine("metodo,corridas,jugables_pct,fallos,fitness_media,fitness_desv," +
                      "tiempo_ms_media,tiempo_ms_desv,diversidad_pct,fidelidad_pct," +
                      "fitness_gen0,gen_primer_jugable,evaluaciones,patrones," +
                      "wfc_contradiccion_por_intento_pct,candados_respetados_pct");
        foreach (var g in Grupos)
        {
            if (g.Corridas == 0) { sb.AppendLine(g.Nombre + ",0"); continue; }
            float contra = g.Intentos > 0 ? 100f * g.Contradicciones / g.Intentos : 0f;
            float locks = g.LocksTotal > 0 ? 100f * g.LocksOk / g.LocksTotal : 0f;
            sb.AppendLine(g.Nombre + "," + g.Corridas + "," +
                          F(100f * g.Jugables / g.Corridas) + "," + g.Fallos + "," +
                          F(Media(g.Fitness)) + "," + F(Desv(g.Fitness)) + "," +
                          F(Media(g.Tiempos)) + "," + F(Desv(g.Tiempos)) + "," +
                          F(g.Diversidad) + "," + F(Media(g.Fidelidad)) + "," +
                          F(Media(g.Gen0)) + "," + F(Media(g.GenValido)) + "," +
                          F(Media(g.Evals)) + "," + g.Patrones + "," +
                          F(contra) + "," + F(locks));
        }
        return sb.ToString();
    }

    public string CsvCorridas()
    {
        var sb = new StringBuilder("metodo,corrida,jugable,fitness,tiempo_ms,fidelidad_pct\n");
        foreach (var g in Grupos)
            foreach (string fila in g.Filas) sb.AppendLine(fila);
        return sb.ToString();
    }

    // Curva de convergencia promedio: GA solo vs. híbrido.
    public string CsvCurvas()
    {
        GrupoResultado ga = null, hib = null;
        foreach (var g in Grupos)
        {
            if (g.Nombre == "GA solo") ga = g;
            if (g.Nombre == "Híbrido WFC+GA") hib = g;
        }
        var sb = new StringBuilder("generacion,ga_mejor,ga_jugables,hibrido_mejor,hibrido_jugables\n");
        int len = Math.Max(ga != null ? ga.CurvaMejor.Length : 0,
                           hib != null ? hib.CurvaMejor.Length : 0);
        for (int i = 0; i < len; i++)
            sb.AppendLine(i + "," + Prom(ga, i, false) + "," + Prom(ga, i, true) + "," +
                          Prom(hib, i, false) + "," + Prom(hib, i, true));
        return sb.ToString();
    }

    static string Prom(GrupoResultado g, int i, bool validos)
    {
        if (g == null || i >= g.CurvaN.Length || g.CurvaN[i] == 0) return "";
        float v = (validos ? g.CurvaValidos[i] : g.CurvaMejor[i]) / g.CurvaN[i];
        return F(v);
    }
}
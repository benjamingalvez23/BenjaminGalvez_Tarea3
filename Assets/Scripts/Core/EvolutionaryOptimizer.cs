using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

public class EvolutionaryOptimizer
{
    class Individuo
    {
        public DungeonGrid G;
        public float Fit;
        public bool Valido;
    }

    public bool Corriendo { get; private set; }
    public bool Cancelar;
    public int Generacion { get; private set; }
    public int GeneracionesTotales { get; private set; }
    public int Version { get; private set; }
    public DungeonGrid MejorActual { get; private set; }
    public float MejorFitness { get; private set; }
    public long TiempoMs { get; private set; }
    public int Evaluaciones { get; private set; }
    public int SemillaUsada { get; private set; }
    public List<DungeonGrid> SemillasExtra = new List<DungeonGrid>();
    public List<float> HistMejor = new List<float>();
    public List<float> HistPromedio = new List<float>();
    public List<float> HistValidos = new List<float>();
    public List<DungeonGrid> Candidatos = new List<DungeonGrid>();
    public List<float> FitCandidatos = new List<float>();

    const long PresupuestoMs = 12;

    Individuo Evaluar(DungeonGrid g, FitnessEvaluator ev)
    {
        FitnessResult r = ev.Evaluar(g);
        Evaluaciones++;
        return new Individuo { G = g, Fit = r.Total, Valido = r.Validacion.Valido };
    }

    public IEnumerator Correr(DungeonGrid semilla, FitnessEvaluator ev, EvolutionConfig cfg)
    {
        Corriendo = true;
        Cancelar = false;
        Generacion = 0;
        GeneracionesTotales = cfg.Generaciones;
        Version = 0;
        MejorActual = null;
        MejorFitness = 0f;
        Evaluaciones = 0;
        HistMejor.Clear(); HistPromedio.Clear(); HistValidos.Clear();
        Candidatos.Clear(); FitCandidatos.Clear();

        SemillaUsada = cfg.Semilla != 0 ? cfg.Semilla : Environment.TickCount;
        var rng = new Random(SemillaUsada);

        var corte = Stopwatch.StartNew();
        long cpuMs = 0;

        var pob = new List<Individuo>();
        bool esparso = DungeonOperators.Esparso(semilla);

        int semillasUsadas = 0;
        while (pob.Count < cfg.Poblacion)
        {
            var g = semilla.Clone();
            if (!esparso && pob.Count == 0)
            {
                // el primero conserva tu mapa tal cual
            }
            else if (semillasUsadas < SemillasExtra.Count)
            {
                g = SemillasExtra[semillasUsadas++].Clone();   // viene de WFC
            }
            else if (esparso)
            {
                DungeonOperators.InicializarEsparso(g, rng);
            }
            else
            {
                int m = rng.Next(4, 13);
                for (int k = 0; k < m; k++) DungeonOperators.Mutar(g, rng);
            }
            DungeonOperators.Reparar(g, rng);
            pob.Add(Evaluar(g, ev));

            if (corte.ElapsedMilliseconds > PresupuestoMs)
            {
                cpuMs += corte.ElapsedMilliseconds; TiempoMs = cpuMs;
                yield return null;
                corte.Restart();
            }
        }

        float[] pesosPrev = (float[])ev.Pesos.Clone();
        float densPrev = ev.ObjetivoDensidad;

        while (true)
        {
            if (CambioFitness(ev, pesosPrev, ref densPrev))
            {
                foreach (var ind in pob)
                {
                    var r = ev.Evaluar(ind.G);
                    Evaluaciones++;
                    ind.Fit = r.Total;
                    ind.Valido = r.Validacion.Valido;
                }
            }

            pob.Sort((a, b) => b.Fit.CompareTo(a.Fit));

            float suma = 0f; int validos = 0;
            foreach (var ind in pob) { suma += ind.Fit; if (ind.Valido) validos++; }
            HistMejor.Add(pob[0].Fit);
            HistPromedio.Add(suma / pob.Count);
            HistValidos.Add(validos / (float)pob.Count);
            MejorFitness = pob[0].Fit;
            if (!ReferenceEquals(pob[0].G, MejorActual))
            {
                MejorActual = pob[0].G;
                Version++;
            }

            if (Generacion >= cfg.Generaciones || Cancelar) break;

            var sig = new List<Individuo>(cfg.Poblacion);
            for (int i = 0; i < cfg.Elite && i < pob.Count; i++) sig.Add(pob[i]);

            while (sig.Count < cfg.Poblacion)
            {
                Individuo p1 = Torneo(pob, cfg.Torneo, rng);
                DungeonGrid hijo;
                if (rng.NextDouble() < cfg.ProbCruce)
                {
                    Individuo p2 = Torneo(pob, cfg.Torneo, rng);
                    hijo = DungeonOperators.Cruzar(p1.G, p2.G, rng);
                }
                else hijo = p1.G.Clone();

                int m = rng.Next(cfg.MutMin, cfg.MutMax + 1);
                for (int k = 0; k < m; k++) DungeonOperators.Mutar(hijo, rng);
                DungeonOperators.Reparar(hijo, rng);
                sig.Add(Evaluar(hijo, ev));

                if (corte.ElapsedMilliseconds > PresupuestoMs)
                {
                    cpuMs += corte.ElapsedMilliseconds; TiempoMs = cpuMs;
                    yield return null;
                    corte.Restart();
                }
            }

            pob = sig;
            Generacion++;
        }

        int distMin = (int)(0.04f * semilla.Width * semilla.Height);
        foreach (var ind in pob)
        {
            if (Candidatos.Count >= cfg.Candidatos) break;
            bool distinto = true;
            foreach (var c in Candidatos)
                if (Distancia(c, ind.G) < distMin) { distinto = false; break; }
            if (distinto)
            {
                Candidatos.Add(ind.G);
                FitCandidatos.Add(ind.Fit);
            }
        }

        cpuMs += corte.ElapsedMilliseconds;
        TiempoMs = cpuMs;
        Version++;
    }

    static Individuo Torneo(List<Individuo> pob, int k, Random rng)
    {
        Individuo mejor = pob[rng.Next(pob.Count)];
        for (int i = 1; i < k; i++)
        {
            Individuo c = pob[rng.Next(pob.Count)];
            if (c.Fit > mejor.Fit) mejor = c;
        }
        return mejor;
    }

    static bool CambioFitness(FitnessEvaluator ev, float[] prev, ref float densPrev)
    {
        bool cambio = false;
        for (int i = 0; i < prev.Length; i++)
            if (Math.Abs(ev.Pesos[i] - prev[i]) > 1e-6f)
            {
                cambio = true;
                prev[i] = ev.Pesos[i];
            }
        if (Math.Abs(ev.ObjetivoDensidad - densPrev) > 1e-6f)
        {
            cambio = true;
            densPrev = ev.ObjetivoDensidad;
        }
        return cambio;
    }

    public static int Distancia(DungeonGrid a, DungeonGrid b)
    {
        int d = 0;
        for (int x = 0; x < a.Width; x++)
            for (int y = 0; y < a.Height; y++)
                if (a.Tiles[x, y] != b.Tiles[x, y]) d++;
        return d;
    }
}
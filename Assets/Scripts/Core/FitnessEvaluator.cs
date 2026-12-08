using System;
using System.Collections.Generic;

public class FitnessResult
{
    public float Total;
    public float[] Componentes;
    public ValidationResult Validacion;
}

public class FitnessEvaluator
{
    public const int J = 0, A = 1, P = 2, D = 3, S = 4, C = 5, E = 6, T = 7, K = 8;

    public static readonly string[] Nombres =
    {
        "Jugabilidad", "Alcance", "Puzle llave", "Densidad", "Salas",
        "Camino", "Enemigos", "Tesoros", "Callejones"
    };

    public float[] Pesos = { 3f, 2f, 1f, 1f, 1.5f, 1f, 1.5f, 1f, 0.5f };

    public float ObjetivoDensidad = 0.40f;
    public int ObjetivoSalas = 6;
    public int ObjetivoEnemigos = 8;
    public int ObjetivoTesoros = 4;
    public int ObjetivoCallejones = 4;
    public int ObjetivoCamino = 50;

    public FitnessResult Evaluar(DungeonGrid g)
    {
        ValidationResult v = DungeonValidator.Validar(g);
        float[] comp = new float[Nombres.Length];

        int inicios = 0, salidas = 0, llaves = 0, puertas = 0, tesoros = 0;
        var salidasPos = new List<int>();
        var enemigos = new List<int>();

        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                switch (g.Tiles[x, y])
                {
                    case TileType.Inicio: inicios++; break;
                    case TileType.Salida: salidas++; salidasPos.Add(y * g.Width + x); break;
                    case TileType.Llave: llaves++; break;
                    case TileType.PuertaBloqueada: puertas++; break;
                    case TileType.Enemigo:
                        if (v.Alcanzable[x, y]) enemigos.Add(y * g.Width + x);
                        break;
                    case TileType.Tesoro:
                        if (v.Alcanzable[x, y]) tesoros++;
                        break;
                }

        float jug = 0f;
        if (inicios == 1) jug += 0.15f;
        if (salidas >= 1) jug += 0.15f;
        if (inicios == 1 && salidas >= 1)
        {
            if (v.SalidaAlcanzable) jug += 0.7f;
            else
            {
                int dmin = g.Width + g.Height;
                for (int x = 0; x < g.Width; x++)
                    for (int y = 0; y < g.Height; y++)
                    {
                        if (!v.Alcanzable[x, y]) continue;
                        foreach (int e in salidasPos)
                        {
                            int d = Math.Abs(x - e % g.Width) + Math.Abs(y - e / g.Width);
                            if (d < dmin) dmin = d;
                        }
                    }
                jug += 0.4f * Clamp01(1f - dmin / (float)(g.Width + g.Height));
            }
        }
        comp[J] = jug;

        comp[A] = v.FraccionAlcanzable;

        if (puertas > 0 && llaves > 0)
        {
            if (!v.LlaveAlcanzable) comp[P] = 0.3f;
            else if (v.NecesitaLlave) comp[P] = 1f;
            else comp[P] = 0.6f;
        }
        else if (puertas > 0 || llaves > 0) comp[P] = 0.1f;
        else comp[P] = 0f;

        float dens = v.PasablesTotales / (float)(g.Width * g.Height);
        comp[D] = Cercania(dens, ObjetivoDensidad);

        comp[S] = Cercania(v.Salas, ObjetivoSalas);

        comp[C] = v.LargoCamino < 0 ? 0f : Clamp01(v.LargoCamino / (float)ObjetivoCamino);

        int n = enemigos.Count;
        if (n > 0)
        {
            float cantidad = Cercania(n, ObjetivoEnemigos);

            float lejania = 0f;
            if (v.Distancia != null)
            {
                int maxD = 0;
                for (int x = 0; x < g.Width; x++)
                    for (int y = 0; y < g.Height; y++)
                        if (v.Distancia[x, y] > maxD) maxD = v.Distancia[x, y];
                if (maxD > 0)
                {
                    float suma = 0f;
                    foreach (int e in enemigos)
                        suma += v.Distancia[e % g.Width, e / g.Width];
                    lejania = Clamp01((suma / n) / maxD / 0.6f);
                }
            }

            int agrupados = 0;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < n; k++)
                {
                    if (i == k) continue;
                    int d = Math.Abs(enemigos[i] % g.Width - enemigos[k] % g.Width)
                          + Math.Abs(enemigos[i] / g.Width - enemigos[k] / g.Width);
                    if (d <= 2) { agrupados++; break; }
                }
            float dispersion = 1f - agrupados / (float)n;

            comp[E] = 0.4f * cantidad + 0.3f * lejania + 0.3f * dispersion;
        }

        comp[T] = Cercania(tesoros, ObjetivoTesoros);

        comp[K] = Cercania(v.Callejones, ObjetivoCallejones);

        float sumaPesos = 0f, sumaNota = 0f;
        for (int i = 0; i < comp.Length; i++)
        {
            sumaPesos += Pesos[i];
            sumaNota += Pesos[i] * comp[i];
        }
        float total = sumaPesos > 0f ? sumaNota / sumaPesos : 0f;
        if (!v.Valido) total *= 0.5f;

        return new FitnessResult { Total = total, Componentes = comp, Validacion = v };
    }

    static float Clamp01(float x) => x < 0f ? 0f : (x > 1f ? 1f : x);

    static float Cercania(float valor, float objetivo)
    {
        if (objetivo <= 0f) return 0f;
        return Clamp01(1f - Math.Abs(valor - objetivo) / objetivo);
    }
}
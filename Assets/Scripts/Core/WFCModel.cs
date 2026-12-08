using System;
using System.Collections.Generic;

public class WFCModel
{
    public const int N = 3;                                   // tamaño del patrón
    public static readonly int[] DX = { -1, 0, 1, 0 };
    public static readonly int[] DY = { 0, 1, 0, -1 };
    public static readonly int[] Opuesto = { 2, 3, 0, 1 };

    public int P;                  // cantidad de patrones distintos
    public long[] Codigo;          // cada patrón codificado en un long (4 bits por tile)
    public double[] Peso;          // frecuencia en los ejemplos
    public int[][][] Prop;         // Prop[dir][patron] = patrones que pueden ir al lado
    public int Ejemplos;
    public bool Simetrias;

    public int Tile(int patron, int i, int j)
    {
        return (int)((Codigo[patron] >> (4 * (i + j * N))) & 0xFL);
    }

    static int Celda(long codigo, int i, int j)
    {
        return (int)((codigo >> (4 * (i + j * N))) & 0xFL);
    }

    public static WFCModel Construir(List<TileType[,]> ejemplos, bool simetrias)
    {
        var conteo = new Dictionary<long, int>();
        foreach (var ej in ejemplos)
        {
            if (simetrias)
                foreach (var v in Variantes(ej)) Extraer(v, conteo);
            else
                Extraer(ej, conteo);
        }

        var m = new WFCModel();
        m.Ejemplos = ejemplos.Count;
        m.Simetrias = simetrias;
        m.P = conteo.Count;
        m.Codigo = new long[m.P];
        m.Peso = new double[m.P];
        int k = 0;
        foreach (var kv in conteo)
        {
            m.Codigo[k] = kv.Key;
            m.Peso[k] = kv.Value;
            k++;
        }

        // Tabla de compatibilidad entre patrones, en las 4 direcciones.
        m.Prop = new int[4][][];
        var lista = new List<int>();
        for (int d = 0; d < 4; d++)
        {
            m.Prop[d] = new int[m.P][];
            for (int p = 0; p < m.P; p++)
            {
                lista.Clear();
                for (int q = 0; q < m.P; q++)
                    if (Compatible(m.Codigo[p], m.Codigo[q], DX[d], DY[d])) lista.Add(q);
                m.Prop[d][p] = lista.ToArray();
            }
        }
        return m;
    }

    // ¿Puede el patrón b ir en la posición (dx,dy) relativa al patrón a?
    static bool Compatible(long a, long b, int dx, int dy)
    {
        for (int j = Math.Max(0, dy); j < Math.Min(N, N + dy); j++)
            for (int i = Math.Max(0, dx); i < Math.Min(N, N + dx); i++)
                if (Celda(a, i, j) != Celda(b, i - dx, j - dy)) return false;
        return true;
    }

    static void Extraer(TileType[,] g, Dictionary<long, int> conteo)
    {
        int w = g.GetLength(0), h = g.GetLength(1);
        for (int y = 0; y + N <= h; y++)
            for (int x = 0; x + N <= w; x++)
            {
                long c = 0;
                for (int j = 0; j < N; j++)
                    for (int i = 0; i < N; i++)
                        c |= (long)g[x + i, y + j] << (4 * (i + j * N));
                int n;
                conteo.TryGetValue(c, out n);
                conteo[c] = n + 1;
            }
    }

    // 4 rotaciones x (normal + reflejado) = 8 variantes
    static List<TileType[,]> Variantes(TileType[,] a)
    {
        var res = new List<TileType[,]>();
        var cur = a;
        for (int r = 0; r < 4; r++)
        {
            res.Add(cur);
            res.Add(Reflejar(cur));
            cur = Rotar(cur);
        }
        return res;
    }

    static TileType[,] Rotar(TileType[,] a)
    {
        int w = a.GetLength(0), h = a.GetLength(1);
        var b = new TileType[h, w];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                b[y, w - 1 - x] = a[x, y];
        return b;
    }

    static TileType[,] Reflejar(TileType[,] a)
    {
        int w = a.GetLength(0), h = a.GetLength(1);
        var b = new TileType[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                b[w - 1 - x, y] = a[x, y];
        return b;
    }
}
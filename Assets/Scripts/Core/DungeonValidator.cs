
using System.Collections.Generic;

public static class DungeonValidator
{
    public const float UmbralAlcance = 0.9f;
    public const int MinSalas = 3;

    static readonly int[] dx = { 1, -1, 0, 0 };
    static readonly int[] dy = { 0, 0, 1, -1 };

    public static ValidationResult Validar(DungeonGrid g)
    {
        var r = new ValidationResult();
        r.Alcanzable = new bool[g.Width, g.Height];

        int inicios = 0, salidas = 0, llaves = 0, puertasBloq = 0;
        int sx = -1, sy = -1;

        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
            {
                TileType t = g.Tiles[x, y];
                if (t != TileType.Pared) r.PasablesTotales++;
                switch (t)
                {
                    case TileType.Inicio: inicios++; sx = x; sy = y; break;
                    case TileType.Salida: salidas++; break;
                    case TileType.Llave: llaves++; break;
                    case TileType.PuertaBloqueada: puertasBloq++; break;
                }
            }

        r.Salas = ContarSalas(g);

        if (inicios == 0) r.Errores.Add("No hay Inicio");
        else if (inicios > 1) r.Errores.Add("Hay más de un Inicio");
        if (salidas == 0) r.Errores.Add("No hay Salida");

        if (inicios == 1)
        {
            int[,] distSin = BFS(g, sx, sy, false);

            bool llaveAlc = false;
            for (int x = 0; x < g.Width; x++)
                for (int y = 0; y < g.Height; y++)
                    if (g.Tiles[x, y] == TileType.Llave && distSin[x, y] >= 0)
                        llaveAlc = true;

            int[,] distFin = llaveAlc ? BFS(g, sx, sy, true) : distSin;
            r.Distancia = distFin;

            int salidaSin = MinSalida(g, distSin);
            int salidaFin = MinSalida(g, distFin);

            r.LlaveAlcanzable = llaveAlc;
            r.SalidaAlcanzable = salidaFin >= 0;
            r.NecesitaLlave = salidaSin < 0 && salidaFin >= 0;

            if (salidaSin >= 0) r.LargoCamino = salidaSin;
            else if (salidaFin >= 0) r.LargoCamino = CaminoConLlave(g, distSin);

            if (salidas > 0 && !r.SalidaAlcanzable)
                r.Errores.Add("La Salida no es alcanzable desde el Inicio");

            for (int x = 0; x < g.Width; x++)
                for (int y = 0; y < g.Height; y++)
                {
                    if (distFin[x, y] >= 0)
                    {
                        r.Alcanzable[x, y] = true;
                        r.PasablesAlcanzables++;
                    }
                    else
                    {
                        TileType t = g.Tiles[x, y];
                        if (t == TileType.Enemigo || t == TileType.Tesoro ||
                            t == TileType.Trampa || t == TileType.Llave)
                            r.EntidadesInalcanzables++;
                    }
                }

            r.Callejones = ContarCallejones(g, r.Alcanzable);

            if (r.PasablesTotales > 0)
                r.FraccionAlcanzable = (float)r.PasablesAlcanzables / r.PasablesTotales;

            if (r.FraccionAlcanzable < UmbralAlcance)
                r.Avisos.Add("Más del 10% del espacio es inalcanzable");
            if (r.EntidadesInalcanzables > 0)
                r.Avisos.Add(r.EntidadesInalcanzables + " objeto(s) en zonas inalcanzables");
        }

        if (puertasBloq > 0 && llaves == 0)
            r.Avisos.Add("Hay puerta bloqueada pero ninguna Llave");
        else if (puertasBloq > 0 && inicios == 1 && !r.LlaveAlcanzable)
            r.Avisos.Add("La Llave no es alcanzable sin cruzar una puerta bloqueada");
        if (llaves > 0 && puertasBloq == 0)
            r.Avisos.Add("Hay Llave pero ninguna puerta bloqueada");
        if (r.Salas < MinSalas)
            r.Avisos.Add("Pocas salas (" + r.Salas + " de " + MinSalas + " mínimas)");

        return r;
    }

    static bool Pasable(DungeonGrid g, int x, int y, bool conLlave)
    {
        TileType t = g.Tiles[x, y];
        if (t == TileType.Pared) return false;
        if (t == TileType.PuertaBloqueada) return conLlave;
        return true;
    }

    static int[,] BFS(DungeonGrid g, int sx, int sy, bool conLlave)
    {
        var dist = new int[g.Width, g.Height];
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                dist[x, y] = -1;

        var cola = new Queue<int>();
        dist[sx, sy] = 0;
        cola.Enqueue(sy * g.Width + sx);

        while (cola.Count > 0)
        {
            int c = cola.Dequeue();
            int x = c % g.Width, y = c / g.Width;
            for (int d = 0; d < 4; d++)
            {
                int nx = x + dx[d], ny = y + dy[d];
                if (!g.InBounds(nx, ny)) continue;
                if (dist[nx, ny] != -1) continue;
                if (!Pasable(g, nx, ny, conLlave)) continue;
                dist[nx, ny] = dist[x, y] + 1;
                cola.Enqueue(ny * g.Width + nx);
            }
        }
        return dist;
    }

    static int MinSalida(DungeonGrid g, int[,] dist)
    {
        int mejor = -1;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (g.Tiles[x, y] == TileType.Salida && dist[x, y] >= 0)
                    if (mejor == -1 || dist[x, y] < mejor) mejor = dist[x, y];
        return mejor;
    }

    static int CaminoConLlave(DungeonGrid g, int[,] distSin)
    {
        int mejor = -1;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
            {
                if (g.Tiles[x, y] != TileType.Llave || distSin[x, y] < 0) continue;
                int[,] desdeLlave = BFS(g, x, y, true);
                int tramo2 = MinSalida(g, desdeLlave);
                if (tramo2 < 0) continue;
                int total = distSin[x, y] + tramo2;
                if (mejor == -1 || total < mejor) mejor = total;
            }
        return mejor;
    }

    static bool EsNucleo(DungeonGrid g, int x, int y)
    {
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                int nx = x + i, ny = y + j;
                if (!g.InBounds(nx, ny) || g.Tiles[nx, ny] == TileType.Pared) return false;
            }
        return true;
    }

    static int ContarSalas(DungeonGrid g)
    {
        var nucleo = new bool[g.Width, g.Height];
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                nucleo[x, y] = EsNucleo(g, x, y);

        var visto = new bool[g.Width, g.Height];
        var pila = new Stack<int>();
        int salas = 0;

        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
            {
                if (!nucleo[x, y] || visto[x, y]) continue;
                salas++;
                visto[x, y] = true;
                pila.Push(y * g.Width + x);
                while (pila.Count > 0)
                {
                    int c = pila.Pop();
                    int cx = c % g.Width, cy = c / g.Width;
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = cx + dx[d], ny = cy + dy[d];
                        if (!g.InBounds(nx, ny) || visto[nx, ny] || !nucleo[nx, ny]) continue;
                        visto[nx, ny] = true;
                        pila.Push(ny * g.Width + nx);
                    }
                }
            }
        return salas;
    }

    static int ContarCallejones(DungeonGrid g, bool[,] alcanzable)
    {
        int n = 0;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
            {
                if (!alcanzable[x, y] || g.Tiles[x, y] != TileType.Suelo) continue;
                int vecinos = 0;
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + dx[d], ny = y + dy[d];
                    if (g.InBounds(nx, ny) && Pasable(g, nx, ny, true)) vecinos++;
                }
                if (vecinos == 1) n++;
            }
        return n;
    }
}
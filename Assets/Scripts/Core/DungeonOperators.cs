using System;
using System.Collections.Generic;

public static class DungeonOperators
{
    static readonly Func<TileType, bool> NoPared = t => t != TileType.Pared;

    static bool Interior(DungeonGrid g, int x, int y)
    {
        return x >= 1 && y >= 1 && x < g.Width - 1 && y < g.Height - 1;
    }

    static bool Abierto(DungeonGrid g, int x, int y)
    {
        return g.InBounds(x, y) && g.Tiles[x, y] != TileType.Pared;
    }

    static bool ElegirDonde(DungeonGrid g, Random rng, Func<TileType, bool> cond,
                            out int cx, out int cy)
    {
        cx = -1; cy = -1;
        int vistos = 0;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (cond(g.Tiles[x, y]))
                {
                    vistos++;
                    if (rng.Next(vistos) == 0) { cx = x; cy = y; }
                }
        return vistos > 0;
    }

    static bool ElegirTipo(DungeonGrid g, Random rng, TileType tipo, out int cx, out int cy)
    {
        return ElegirDonde(g, rng, t => t == tipo, out cx, out cy);
    }

    static bool EsObjeto(TileType t)
    {
        return t == TileType.Enemigo || t == TileType.Tesoro ||
               t == TileType.Trampa || t == TileType.Llave;
    }

    static bool EsDecoracion(TileType t)
    {
        return t == TileType.Enemigo || t == TileType.Tesoro || t == TileType.Trampa;
    }

    public static bool Esparso(DungeonGrid g)
    {
        int n = 0;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (g.Tiles[x, y] != TileType.Pared) n++;
        return n < 0.08f * g.Width * g.Height;
    }


    public static void Mutar(DungeonGrid g, Random rng)
    {
        int r = rng.Next(100);
        int x, y;
        if (r < 18) Sala(g, rng, out x, out y);
        else if (r < 26) QuitarSala(g, rng);
        else if (r < 44) PasilloAleatorio(g, rng);
        else if (r < 52) FlipTile(g, rng);
        else if (r < 66) MoverObjeto(g, rng);
        else if (r < 78) AgregarObjeto(g, rng);
        else if (r < 83) QuitarObjeto(g, rng);
        else if (r < 90) Reubicar(g, rng);
        else if (r < 97) PuertaYLlave(g, rng);
        else QuitarPuertaOLlave(g, rng);
    }

    // Rectángulo de suelo de 3-7 x 3-6. Devuelve su centro.
    static void Sala(DungeonGrid g, Random rng, out int cx, out int cy)
    {
        int w = rng.Next(3, 8), h = rng.Next(3, 7);
        int x0 = rng.Next(1, Math.Max(2, g.Width - w - 1));
        int y0 = rng.Next(1, Math.Max(2, g.Height - h - 1));
        for (int i = 0; i < w; i++)
            for (int j = 0; j < h; j++)
            {
                int x = x0 + i, y = y0 + j;
                if (Interior(g, x, y) && g.Tiles[x, y] == TileType.Pared)
                    g.TrySet(x, y, TileType.Suelo);
            }
        cx = x0 + w / 2;
        cy = y0 + h / 2;
    }

    static void QuitarSala(DungeonGrid g, Random rng)
    {
        int w = rng.Next(2, 6), h = rng.Next(2, 5);
        int x0 = rng.Next(1, Math.Max(2, g.Width - w));
        int y0 = rng.Next(1, Math.Max(2, g.Height - h));
        for (int i = 0; i < w; i++)
            for (int j = 0; j < h; j++)
            {
                int x = x0 + i, y = y0 + j;
                if (!Interior(g, x, y)) continue;
                TileType t = g.Tiles[x, y];
                if (t == TileType.Inicio || t == TileType.Salida) continue;
                g.TrySet(x, y, TileType.Pared);
            }
    }

    static void Cavar(DungeonGrid g, int x, int y)
    {
        if (Interior(g, x, y) && g.Tiles[x, y] == TileType.Pared)
            g.TrySet(x, y, TileType.Suelo);
    }

    static void Pasillo(DungeonGrid g, int ax, int ay, int bx, int by, bool primeroH)
    {
        int x = ax, y = ay;
        if (primeroH)
        {
            while (x != bx) { x += Math.Sign(bx - x); Cavar(g, x, y); }
            while (y != by) { y += Math.Sign(by - y); Cavar(g, x, y); }
        }
        else
        {
            while (y != by) { y += Math.Sign(by - y); Cavar(g, x, y); }
            while (x != bx) { x += Math.Sign(bx - x); Cavar(g, x, y); }
        }
    }

    static void PasilloAleatorio(DungeonGrid g, Random rng)
    {
        int ax, ay, bx, by;
        if (!ElegirDonde(g, rng, NoPared, out ax, out ay)) return;
        if (!ElegirDonde(g, rng, NoPared, out bx, out by)) return;
        Pasillo(g, ax, ay, bx, by, rng.Next(2) == 0);
    }

    static void FlipTile(DungeonGrid g, Random rng)
    {
        int x = rng.Next(1, g.Width - 1), y = rng.Next(1, g.Height - 1);
        if (g.Tiles[x, y] == TileType.Pared) g.TrySet(x, y, TileType.Suelo);
        else if (g.Tiles[x, y] == TileType.Suelo) g.TrySet(x, y, TileType.Pared);
    }

    static void MoverObjeto(DungeonGrid g, Random rng)
    {
        int sx, sy, tx, ty;
        if (!ElegirDonde(g, rng, EsObjeto, out sx, out sy)) return;
        if (!ElegirTipo(g, rng, TileType.Suelo, out tx, out ty)) return;
        TileType t = g.Tiles[sx, sy];
        if (!g.TrySet(sx, sy, TileType.Suelo)) return;
        g.TrySet(tx, ty, t);
    }

    static void AgregarObjeto(DungeonGrid g, Random rng)
    {
        int r = rng.Next(10);
        TileType t = r < 5 ? TileType.Enemigo : (r < 8 ? TileType.Tesoro : TileType.Trampa);
        int x, y;
        if (ElegirTipo(g, rng, TileType.Suelo, out x, out y)) g.TrySet(x, y, t);
    }

    static void QuitarObjeto(DungeonGrid g, Random rng)
    {
        int x, y;
        if (ElegirDonde(g, rng, EsDecoracion, out x, out y))
            g.TrySet(x, y, TileType.Suelo);
    }

    static void Reubicar(DungeonGrid g, Random rng)
    {
        int x, y;
        if (!ElegirTipo(g, rng, TileType.Suelo, out x, out y)) return;

        if (rng.Next(2) == 0)
        {
            g.TrySet(x, y, TileType.Inicio);
        }
        else
        {
            int sx, sy;
            if (ElegirTipo(g, rng, TileType.Salida, out sx, out sy))
                if (!g.TrySet(sx, sy, TileType.Suelo)) return;
            g.TrySet(x, y, TileType.Salida);
        }
    }

    static void PuertaYLlave(DungeonGrid g, Random rng)
    {
        var cand = new List<int>();
        for (int x = 1; x < g.Width - 1; x++)
            for (int y = 1; y < g.Height - 1; y++)
            {
                if (g.Tiles[x, y] != TileType.Suelo) continue;
                bool h = Abierto(g, x - 1, y) && Abierto(g, x + 1, y) &&
                         !Abierto(g, x, y - 1) && !Abierto(g, x, y + 1);
                bool v = Abierto(g, x, y - 1) && Abierto(g, x, y + 1) &&
                         !Abierto(g, x - 1, y) && !Abierto(g, x + 1, y);
                if (h || v) cand.Add(y * g.Width + x);
            }
        if (cand.Count == 0) return;

        int c = cand[rng.Next(cand.Count)];
        g.TrySet(c % g.Width, c / g.Width, TileType.PuertaBloqueada);

        int kx, ky;
        if (!ElegirTipo(g, rng, TileType.Llave, out kx, out ky) &&
            ElegirTipo(g, rng, TileType.Suelo, out kx, out ky))
            g.TrySet(kx, ky, TileType.Llave);
    }

    static void QuitarPuertaOLlave(DungeonGrid g, Random rng)
    {
        int x, y;
        if (rng.Next(2) == 0 && ElegirTipo(g, rng, TileType.PuertaBloqueada, out x, out y))
            g.TrySet(x, y, TileType.Suelo);
        else if (ElegirTipo(g, rng, TileType.Llave, out x, out y))
            g.TrySet(x, y, TileType.Suelo);
    }

    public static DungeonGrid Cruzar(DungeonGrid a, DungeonGrid b, Random rng)
    {
        var hijo = a.Clone();
        if (rng.Next(2) == 0)
        {
            int corte = rng.Next(a.Width / 4, 3 * a.Width / 4 + 1);
            for (int x = corte; x < a.Width; x++)
                for (int y = 0; y < a.Height; y++)
                    if (!hijo.Locked[x, y]) hijo.Tiles[x, y] = b.Tiles[x, y];
        }
        else
        {
            int corte = rng.Next(a.Height / 4, 3 * a.Height / 4 + 1);
            for (int x = 0; x < a.Width; x++)
                for (int y = corte; y < a.Height; y++)
                    if (!hijo.Locked[x, y]) hijo.Tiles[x, y] = b.Tiles[x, y];
        }
        return hijo;
    }
    public static void Reparar(DungeonGrid g, Random rng)
    {
        ReducirAUno(g, TileType.Inicio);
        int x, y;
        if (!Existe(g, TileType.Inicio) && ElegirTipo(g, rng, TileType.Suelo, out x, out y))
            g.TrySet(x, y, TileType.Inicio);
        if (!Existe(g, TileType.Salida) && ElegirTipo(g, rng, TileType.Suelo, out x, out y))
            g.TrySet(x, y, TileType.Salida);
    }

    static bool Existe(DungeonGrid g, TileType tipo)
    {
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (g.Tiles[x, y] == tipo) return true;
        return false;
    }

    static void ReducirAUno(DungeonGrid g, TileType tipo)
    {
        int kx = -1, ky = -1, n = 0;
        bool kBloqueado = false;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (g.Tiles[x, y] == tipo)
                {
                    n++;
                    if (kx == -1 || (!kBloqueado && g.Locked[x, y]))
                    {
                        kx = x; ky = y; kBloqueado = g.Locked[x, y];
                    }
                }
        if (n <= 1) return;
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                if (g.Tiles[x, y] == tipo && !(x == kx && y == ky) && !g.Locked[x, y])
                    g.Tiles[x, y] = TileType.Suelo;
    }

    public static void InicializarEsparso(DungeonGrid g, Random rng)
    {
        int n = rng.Next(5, 9);
        var cx = new List<int>();
        var cy = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int x, y;
            Sala(g, rng, out x, out y);
            cx.Add(x); cy.Add(y);
        }
        for (int i = 1; i < n; i++)
            Pasillo(g, cx[i - 1], cy[i - 1], cx[i], cy[i], rng.Next(2) == 0);

        Reparar(g, rng);
        int objetos = rng.Next(3, 10);
        for (int i = 0; i < objetos; i++) AgregarObjeto(g, rng);
    }
}
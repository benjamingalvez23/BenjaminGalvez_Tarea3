using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

public class WFCGenerator
{
    public bool Corriendo { get; private set; }
    public bool Exito { get; private set; }
    public DungeonGrid Resultado { get; private set; }
    public int Intentos { get; private set; }
    public int Contradicciones { get; private set; }
    public long TiempoMs { get; private set; }
    public string Mensaje = "";

    public int CorridasTotales, ExitosTotales, IntentosTotales, ContradiccionesTotales;
    public long TiempoTotalMs;

    const long PresupuestoMs = 12;

    WFCModel M;
    int P, FX, FY, C;
    bool[] wave, wave0;
    int[] compat, compat0, unos, unos0;
    double[] sw, sw0, swl, swl0, wlw;
    readonly Stack<int> pila = new Stack<int>();
    bool contradiccion;

    public IEnumerator Generar(WFCModel modelo, DungeonGrid plantilla, int maxIntentos,
                               bool bordePared, Random rng)
    {
        Corriendo = true;
        Exito = false;
        Resultado = null;
        Intentos = 0;
        Contradicciones = 0;
        Mensaje = "";
        var reloj = Stopwatch.StartNew();
        long cpu = 0;

        M = modelo;
        P = M.P;
        int W = plantilla.Width, H = plantilla.Height;
        FX = W - WFCModel.N + 1;
        FY = H - WFCModel.N + 1;
        C = FX * FY;

        if (P == 0 || FX < 1 || FY < 1)
        {
            Mensaje = "No hay patrones: revisa los ejemplos.";
            Cerrar(reloj.ElapsedMilliseconds, 0);
            yield break;
        }

        wlw = new double[P];
        double tw = 0, twl = 0;
        for (int t = 0; t < P; t++)
        {
            wlw[t] = M.Peso[t] * Math.Log(M.Peso[t]);
            tw += M.Peso[t];
            twl += wlw[t];
        }

        var fijo = new int[W, H];
        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                fijo[x, y] = -1;
                if (plantilla.Locked[x, y]) fijo[x, y] = (int)plantilla.Tiles[x, y];
                else if (bordePared && (x == 0 || y == 0 || x == W - 1 || y == H - 1))
                    fijo[x, y] = (int)TileType.Pared;
            }

        wave = new bool[C * P]; wave0 = new bool[C * P];
        compat = new int[C * P * 4]; compat0 = new int[C * P * 4];
        unos = new int[C]; unos0 = new int[C];
        sw = new double[C]; sw0 = new double[C];
        swl = new double[C]; swl0 = new double[C];

        for (int i = 0; i < C; i++)
        {
            for (int t = 0; t < P; t++)
            {
                wave[i * P + t] = true;
                int b = (i * P + t) * 4;
                for (int d = 0; d < 4; d++)
                    compat[b + d] = M.Prop[WFCModel.Opuesto[d]][t].Length;
            }
            unos[i] = P;
            sw[i] = tw;
            swl[i] = twl;
        }
        contradiccion = false;
        pila.Clear();

        for (int x = 0; x < W && !contradiccion; x++)
            for (int y = 0; y < H && !contradiccion; y++)
            {
                if (fijo[x, y] < 0) continue;
                for (int cy = Math.Max(0, y - WFCModel.N + 1); cy <= Math.Min(FY - 1, y); cy++)
                    for (int cx = Math.Max(0, x - WFCModel.N + 1); cx <= Math.Min(FX - 1, x); cx++)
                    {
                        int i = cx + cy * FX;
                        for (int t = 0; t < P; t++)
                            if (wave[i * P + t] && M.Tile(t, x - cx, y - cy) != fijo[x, y])
                                Ban(i, t);
                    }
            }
        if (!contradiccion) Propagar();

        if (contradiccion)
        {
            Mensaje = "Bloqueos incompatibles con los ejemplos: desbloquea zonas o activa «Usar mapa actual».";
            Cerrar(reloj.ElapsedMilliseconds, 0);
            yield break;
        }

        Array.Copy(wave, wave0, wave.Length);
        Array.Copy(compat, compat0, compat.Length);
        Array.Copy(unos, unos0, unos.Length);
        Array.Copy(sw, sw0, sw.Length);
        Array.Copy(swl, swl0, swl.Length);

        for (int intento = 1; intento <= maxIntentos; intento++)
        {
            Intentos = intento;
            Array.Copy(wave0, wave, wave.Length);
            Array.Copy(compat0, compat, compat.Length);
            Array.Copy(unos0, unos, unos.Length);
            Array.Copy(sw0, sw, sw.Length);
            Array.Copy(swl0, swl, swl.Length);
            contradiccion = false;
            pila.Clear();

            bool ok = true;
            while (true)
            {
                int i = SiguienteCelda(rng);
                if (i == -1) break;                       // todo decidido
                if (i == -2) { ok = false; break; }       // contradicción
                Colapsar(i, rng);
                Propagar();
                if (contradiccion) { ok = false; break; }

                if (reloj.ElapsedMilliseconds > PresupuestoMs)
                {
                    cpu += reloj.ElapsedMilliseconds;
                    TiempoMs = cpu;
                    yield return null;
                    reloj.Restart();
                }
            }

            if (ok)
            {
                Resultado = Construir(plantilla);
                Exito = true;
                Mensaje = "OK en " + intento + " intento(s)";
                break;
            }
            Contradicciones++;
        }

        cpu += reloj.ElapsedMilliseconds;
        if (!Exito)
            Mensaje = "WFC no logró un mapa sin contradicciones en " + maxIntentos +
                      " intentos. Sube los intentos, activa simetrías o agrega ejemplos.";
        Cerrar(cpu, Intentos);
    }

    void Cerrar(long cpu, int intentos)
    {
        TiempoMs = cpu;
        CorridasTotales++;
        if (Exito) ExitosTotales++;
        IntentosTotales += intentos;
        ContradiccionesTotales += Contradicciones;
        TiempoTotalMs += cpu;
        Corriendo = false;
    }

    // Celda con menor entropía que aún no está decidida. -1 = terminó, -2 = contradicción.
    int SiguienteCelda(Random rng)
    {
        int mejor = -1;
        double min = double.MaxValue;
        for (int i = 0; i < C; i++)
        {
            int u = unos[i];
            if (u == 0) return -2;
            if (u == 1) continue;
            double s = sw[i];
            if (s <= 0) s = 1e-9;
            double ent = Math.Log(s) - swl[i] / s + 1e-6 * rng.NextDouble();
            if (ent < min) { min = ent; mejor = i; }
        }
        return mejor;
    }

    void Colapsar(int i, Random rng)
    {
        double total = 0;
        int ultimo = -1;
        for (int t = 0; t < P; t++)
            if (wave[i * P + t]) { total += M.Peso[t]; ultimo = t; }

        double r = rng.NextDouble() * total;
        int elegido = ultimo;
        for (int t = 0; t < P; t++)
        {
            if (!wave[i * P + t]) continue;
            r -= M.Peso[t];
            if (r <= 0) { elegido = t; break; }
        }
        for (int t = 0; t < P; t++)
            if (wave[i * P + t] && t != elegido) Ban(i, t);
    }

    void Ban(int i, int t)
    {
        int idx = i * P + t;
        if (!wave[idx]) return;
        wave[idx] = false;
        int b = idx * 4;
        compat[b] = 0; compat[b + 1] = 0; compat[b + 2] = 0; compat[b + 3] = 0;
        pila.Push(idx);
        unos[i]--;
        sw[i] -= M.Peso[t];
        swl[i] -= wlw[t];
        if (unos[i] == 0) contradiccion = true;
    }

    void Propagar()
    {
        while (pila.Count > 0 && !contradiccion)
        {
            int idx = pila.Pop();
            int i1 = idx / P, t1 = idx % P;
            int x1 = i1 % FX, y1 = i1 / FX;

            for (int d = 0; d < 4; d++)
            {
                int x2 = x1 + WFCModel.DX[d], y2 = y1 + WFCModel.DY[d];
                if (x2 < 0 || y2 < 0 || x2 >= FX || y2 >= FY) continue;
                int i2 = x2 + y2 * FX;

                int[] lista = M.Prop[d][t1];
                for (int k = 0; k < lista.Length; k++)
                {
                    int t2 = lista[k];
                    int b = (i2 * P + t2) * 4 + d;
                    compat[b]--;
                    if (compat[b] == 0) Ban(i2, t2);
                }
            }
        }
    }

    DungeonGrid Construir(DungeonGrid plantilla)
    {
        var g = plantilla.Clone();
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
            {
                if (g.Locked[x, y]) continue;
                int cx = Math.Min(x, FX - 1), cy = Math.Min(y, FY - 1);
                int i = cx + cy * FX;
                int t = 0;
                for (int k = 0; k < P; k++)
                    if (wave[i * P + k]) { t = k; break; }
                g.Tiles[x, y] = (TileType)M.Tile(t, x - cx, y - cy);
            }
        return g;
    }
}
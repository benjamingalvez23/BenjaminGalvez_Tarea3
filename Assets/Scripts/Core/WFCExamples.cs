using System.Collections.Generic;
using System.Text;
using UnityEngine;

public static class WFCExamples
{
    const string Chars = "#.DLKSEm$^";
    const string KeyN = "dforge_ej_n";
    const string KeyEj = "dforge_ej_";

    static readonly string[][] Base =
    {
        new[]
        {
            "##############################",
            "#.......#####.......####.....#",
            "#..S....#####...m...####...E.#",
            "#.......D............L.......#",
            "#.......#####..$....####.....#",
            "#.......#####...^...####.....#",
            "#############.......##########",
            "################D#############",
            "################.#############",
            "################.#############",
            "############.........#########",
            "############...K.....#########",
            "############.....m...#########",
            "##############################",
        },
        new[]
        {
            "##############################",
            "#......#######..............##",
            "#..S...#######....m.....$...##",
            "#......#######..........^.E.##",
            "#......#######..............##",
            "###.#############.############",
            "###D#############D############",
            "#.........###.........########",
            "#...m.....###.........########",
            "#..........D..........########",
            "#.....$...###..m......########",
            "#.........###.........########",
            "##############################",
            "##############################",
        },
        new[]
        {
            "##############################",
            "#.....##################.....#",
            "#..S..D................D...$.#",
            "#.....########.#########.....#",
            "###.##########L###########.###",
            "###.#######........#######.###",
            "###.#######...E....#######.###",
            "###.#######..m..$..#######.###",
            "###.#######........#######.###",
            "###.######################.###",
            "#.....##################.....#",
            "#..^..D................D...K.#",
            "#.....##################.....#",
            "##############################",
        },
    };

    public static int CantidadBase { get { return Base.Length; } }
    public static int CantidadUsuario { get { return PlayerPrefs.GetInt(KeyN, 0); } }

    public static List<TileType[,]> Cargar()
    {
        var lista = new List<TileType[,]>();
        foreach (var filas in Base) lista.Add(Parsear(filas));

        int n = CantidadUsuario;
        for (int i = 0; i < n; i++)
        {
            string s = PlayerPrefs.GetString(KeyEj + i, "");
            if (s.Length > 0) lista.Add(Parsear(s.Split('\n')));
        }
        return lista;
    }

    public static TileType[,] Copiar(DungeonGrid g)
    {
        return (TileType[,])g.Tiles.Clone();
    }

    public static void GuardarUsuario(DungeonGrid g)
    {
        int n = CantidadUsuario;
        PlayerPrefs.SetString(KeyEj + n, Serializar(g));
        PlayerPrefs.SetInt(KeyN, n + 1);
        PlayerPrefs.Save();
    }

    public static void BorrarUsuario()
    {
        int n = CantidadUsuario;
        for (int i = 0; i < n; i++) PlayerPrefs.DeleteKey(KeyEj + i);
        PlayerPrefs.SetInt(KeyN, 0);
        PlayerPrefs.Save();
    }

    // La primera fila de texto es la de arriba del mapa (y más alto).
    static TileType[,] Parsear(string[] filas)
    {
        int h = filas.Length, w = 0;
        foreach (var f in filas) w = Mathf.Max(w, f.Length);

        var r = new TileType[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                r[x, y] = TileType.Pared;

        for (int fy = 0; fy < h; fy++)
        {
            string f = filas[fy];
            int y = h - 1 - fy;
            for (int x = 0; x < f.Length; x++)
            {
                int idx = Chars.IndexOf(f[x]);
                r[x, y] = idx >= 0 ? (TileType)idx : TileType.Pared;
            }
        }
        return r;
    }

    static string Serializar(DungeonGrid g)
    {
        var sb = new StringBuilder();
        for (int y = g.Height - 1; y >= 0; y--)
        {
            for (int x = 0; x < g.Width; x++) sb.Append(Chars[(int)g.Tiles[x, y]]);
            if (y > 0) sb.Append('\n');
        }
        return sb.ToString();
    }
}
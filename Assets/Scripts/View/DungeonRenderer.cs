using UnityEngine;
using UnityEngine.Tilemaps;

public class DungeonRenderer : MonoBehaviour
{
    public Tilemap mapa;
    public Tilemap candados;
    public Tilemap alcance;

    const int S = 16;
    Tile[] tiles;
    Texture2D[] iconos;
    Tile candadoTile, alcanceTile;

    static readonly Color Crema = new Color(0.90f, 0.87f, 0.78f);
    static readonly Color Dorado = new Color(1.00f, 0.76f, 0.12f);
    static readonly Color Negro = new Color(0.08f, 0.06f, 0.06f);

    public Texture2D Icono(TileType t)
    {
        return iconos != null ? iconos[(int)t] : null;
    }

    public void MostrarCandados(bool visible)
    {
        var r = candados.GetComponent<TilemapRenderer>();
        if (r != null) r.enabled = visible;
    }

    public void Init()
    {
        int n = System.Enum.GetValues(typeof(TileType)).Length;
        iconos = new Texture2D[n];
        tiles = new Tile[n];
        for (int i = 0; i < n; i++)
        {
            iconos[i] = CrearIcono((TileType)i);
            tiles[i] = CrearTile(iconos[i]);
        }
        candadoTile = CrearTile(TexturaCandado());
        alcanceTile = CrearTile(TexturaPlana(new Color(0.2f, 1f, 0.45f, 0.20f)));
    }

    public void RenderAll(DungeonGrid g)
    {
        for (int x = 0; x < g.Width; x++)
            for (int y = 0; y < g.Height; y++)
                RenderCell(g, x, y);
    }

    public void RenderCell(DungeonGrid g, int x, int y)
    {
        var pos = new Vector3Int(x, y, 0);
        mapa.SetTile(pos, tiles[(int)g.Tiles[x, y]]);
        candados.SetTile(pos, g.Locked[x, y] ? candadoTile : null);
    }

    // Pinta de verde translúcido las celdas alcanzables.
    public void RenderAlcance(bool[,] alc, bool visible)
    {
        int w = alc.GetLength(0), h = alc.GetLength(1);
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                alcance.SetTile(new Vector3Int(x, y, 0), (visible && alc[x, y]) ? alcanceTile : null);
    }

    // ---------------- texturas ----------------

    Tile CrearTile(Texture2D tex)
    {
        var sprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), S);
        var t = ScriptableObject.CreateInstance<Tile>();
        t.sprite = sprite;
        return t;
    }

    static Texture2D Textura(Color[] px)
    {
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static Texture2D TexturaPlana(Color c)
    {
        var px = new Color[S * S];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        return Textura(px);
    }

    // Franjas amarillas con borde: se nota qué celdas están bloqueadas.
    static Texture2D TexturaCandado()
    {
        var px = new Color[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool borde = x == 0 || y == 0 || x == S - 1 || y == S - 1;
                float a = borde ? 0.85f : ((x + y) % 6 < 2 ? 0.55f : 0.16f);
                px[y * S + x] = new Color(1f, 0.82f, 0.15f, a);
            }
        return Textura(px);
    }

    static Texture2D CrearIcono(TileType t)
    {
        var px = new Color[S * S];
        switch (t)
        {
            case TileType.Pared:
                Pared(px);
                break;
            case TileType.Suelo:
                Suelo(px);
                break;
            case TileType.Puerta:
                Marco(px, new Color(0.58f, 0.37f, 0.16f), new Color(0.33f, 0.20f, 0.08f));
                for (int y = 2; y < S - 2; y++) Pix(px, 8, y, new Color(0.45f, 0.28f, 0.11f));
                Disco(px, 11.5f, 8f, 1.3f, Dorado);
                break;
            case TileType.PuertaBloqueada:
                Marco(px, new Color(0.62f, 0.14f, 0.14f), new Color(0.33f, 0.06f, 0.06f));
                Disco(px, 8f, 9.5f, 2.2f, Negro);
                Caja(px, 7, 4, 8, 8, Negro);
                break;
            case TileType.Llave:
                Suelo(px);
                Disco(px, 5f, 8f, 3.2f, Dorado);
                Disco(px, 5f, 8f, 1.5f, Crema);
                Caja(px, 8, 7, 14, 8, Dorado);
                Caja(px, 12, 5, 12, 6, Dorado);
                Caja(px, 14, 5, 14, 6, Dorado);
                break;
            case TileType.Inicio:
                Suelo(px);
                Disco(px, 8f, 8f, 6f, new Color(0.20f, 0.72f, 0.30f));
                Disco(px, 8f, 8f, 2.3f, Color.white);
                break;
            case TileType.Salida:
                Suelo(px);
                Caja(px, 2, 2, 13, 13, new Color(0.20f, 0.50f, 0.95f));
                Caja(px, 5, 5, 10, 10, Color.white);
                Caja(px, 6, 6, 9, 9, new Color(0.20f, 0.50f, 0.95f));
                break;
            case TileType.Enemigo:
                Suelo(px);
                Disco(px, 8f, 8f, 6f, new Color(0.85f, 0.20f, 0.25f));
                Caja(px, 5, 9, 6, 10, Color.white);
                Caja(px, 9, 9, 10, 10, Color.white);
                Pix(px, 6, 9, Negro);
                Pix(px, 10, 9, Negro);
                Caja(px, 6, 5, 9, 5, Negro);
                break;
            case TileType.Tesoro:
                Suelo(px);
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f;
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 5.5f)
                            px[y * S + x] = (dx < 0 && dy > 0) ? new Color(1f, 0.92f, 0.5f) : Dorado;
                    }
                break;
            case TileType.Trampa:
                Suelo(px);
                int[] centros = { 3, 8, 13 };
                foreach (int c in centros)
                    for (int y = 3; y <= 11; y++)
                    {
                        int hw = (11 - y) / 4;
                        for (int x = c - hw; x <= c + hw; x++)
                            Pix(px, x, y, y >= 10 ? new Color(0.78f, 0.55f, 0.95f) : new Color(0.55f, 0.20f, 0.80f));
                    }
                break;
        }
        return Textura(px);
    }

    static void Suelo(Color[] px)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = Crema;
                if (x == 0 || y == 0) c = new Color(0.77f, 0.73f, 0.63f);
                else if ((x * 7 + y * 13) % 17 == 0) c = new Color(0.87f, 0.84f, 0.75f);
                px[y * S + x] = c;
            }
    }

    // Pared con trama rayada, como el estilo de tu referencia.
    static void Pared(Color[] px)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                Color c = new Color(0.14f, 0.14f, 0.17f);
                if ((x + y) % 4 == 0) c = new Color(0.27f, 0.26f, 0.31f);
                if (x == 0 || y == 0) c = new Color(0.09f, 0.09f, 0.11f);
                px[y * S + x] = c;
            }
    }

    static void Marco(Color[] px, Color relleno, Color borde)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                px[y * S + x] = (x < 2 || y < 2 || x >= S - 2 || y >= S - 2) ? borde : relleno;
    }

    static void Pix(Color[] px, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < S && y < S) px[y * S + x] = c;
    }

    static void Caja(Color[] px, int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                Pix(px, x, y, c);
    }

    static void Disco(Color[] px, float cx, float cy, float r, Color c)
    {
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) px[y * S + x] = c;
            }
    }
}
public class DungeonGrid
{
    public readonly int Width, Height;
    public readonly TileType[,] Tiles;
    public readonly bool[,] Locked;

    public DungeonGrid(int width, int height)
    {
        Width = width;
        Height = height;
        Tiles = new TileType[width, height];
        Locked = new bool[width, height];
        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                Tiles[x, y] = TileType.Pared;
    }

    public bool InBounds(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height;

    public bool TrySet(int x, int y, TileType type)
    {
        if (!InBounds(x, y) || Locked[x, y]) return false;

        if (type == TileType.Inicio)
        {
            for (int i = 0; i < Width; i++)
                for (int j = 0; j < Height; j++)
                    if (Tiles[i, j] == TileType.Inicio)
                    {
                        if (Locked[i, j]) return false;
                        Tiles[i, j] = TileType.Suelo;
                    }
        }
        Tiles[x, y] = type;
        return true;
    }

    public void SetLock(int x, int y, bool value)
    {
        if (InBounds(x, y)) Locked[x, y] = value;
    }

    public DungeonGrid Clone()
    {
        var copy = new DungeonGrid(Width, Height);
        System.Array.Copy(Tiles, copy.Tiles, Tiles.Length);
        System.Array.Copy(Locked, copy.Locked, Locked.Length);
        return copy;
    }
}
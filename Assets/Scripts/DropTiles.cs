using Unity.Mathematics;

[System.Serializable]
public struct DropTiles
{
    public int2 coords;

    public int fromY;

    public DropTiles(int x, int y, int distance)
    {
        coords.x = x;
        coords.y = y;
        fromY = y + distance;
    }
}
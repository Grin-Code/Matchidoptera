using Unity.Mathematics;
using UnityEngine;

[System.Serializable]
public struct Move
{
    public MoveDirection Direction {  get; set; }

    public int2 From { get; set; }

    public int2 To { get; set; }

    public bool IsValid => Direction != MoveDirection.None;

    public Move (int2 coords, MoveDirection direction)
    {
        Direction = direction;
        From = coords;
        To = coords + direction switch
        {
            MoveDirection.Up => new int2(0, 1),
            MoveDirection.Down => new int2(0, -1),
            MoveDirection.Right => new int2(1, 0),
            _ => new int2(-1, 0)
        };
    }
}
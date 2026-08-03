using UnityEngine;

public class MonsterGrid
{
    private readonly bool[,] occupied;

    public int Width { get; }
    public int Height { get; }

    public MonsterGrid(int width, int height)
    {
        Width = Mathf.Max(1, width);
        Height = Mathf.Max(1, height);
        occupied = new bool[Width, Height];
    }

    public MonsterGrid(MonsterGrid source)
    {
        Width = source.Width;
        Height = source.Height;
        occupied = new bool[Width, Height];

        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                occupied[x, y] = source.occupied[x, y];
            }
        }
    }

    public void Clear()
    {
        for (int x = 0; x < Width; x++)
        {
            for (int y = 0; y < Height; y++)
            {
                occupied[x, y] = false;
            }
        }
    }

    // 몬스터가 지정한 칸들을 겹치지 않고 차지할 수 있는지 검사하는 함수
    public bool CanOccupy(Vector2Int position, Vector2Int size)
    {
        if (position.x < 0 || position.y < 0)
        {
            return false;
        }

        if (position.x + size.x > Width || position.y + size.y > Height)
        {
            return false;
        }

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                if (occupied[position.x + x, position.y + y])
                {
                    return false;
                }
            }
        }

        return true;
    }

    public void Occupy(Vector2Int position, Vector2Int size)
    {
        SetOccupied(position, size, true);
    }

    public void Release(Vector2Int position, Vector2Int size)
    {
        SetOccupied(position, size, false);
    }

    // 지정한 크기만큼 그리드 점유 상태를 변경하는 함수
    private void SetOccupied(Vector2Int position, Vector2Int size, bool value)
    {
        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                int targetX = position.x + x;
                int targetY = position.y + y;

                if (targetX >= 0 && targetX < Width && targetY >= 0 && targetY < Height)
                {
                    occupied[targetX, targetY] = value;
                }
            }
        }
    }
}



using UnityEngine;

public readonly struct ActiveBallStats
{
    public readonly int Damage;
    public readonly float Duration;
    public readonly int MaxStack;
    public readonly int TickDamage;
    public readonly float Chance;
    public readonly float SlowRate;
    public readonly float ExtraDamageRate;
    public readonly int AreaDamage;

    public ActiveBallStats(int damage, float duration = 0f, int maxStack = 0, int tickDamage = 0, float chance = 0f, float slowRate = 0f, float extraDamageRate = 0f, int areaDamage = 0)
    {
        Damage = damage;
        Duration = duration;
        MaxStack = maxStack;
        TickDamage = tickDamage;
        Chance = chance;
        SlowRate = slowRate;
        ExtraDamageRate = extraDamageRate;
        AreaDamage = areaDamage;
    }
}

public static class BallSkillStats
{
    public static ActiveBallStats GetActiveBallStats(BallType ballType, int level)
    {
        int value = Mathf.Clamp(level, 1, 3);

        switch (ballType)
        {
            case BallType.Fire:
                return value switch
                {
                    1 => new ActiveBallStats(21, 4f, 3, 8),
                    2 => new ActiveBallStats(24, 4.5f, 4, 10),
                    _ => new ActiveBallStats(27, 5f, 5, 12)
                };

            case BallType.Ice:
                return value switch
                {
                    1 => new ActiveBallStats(25, 5f, chance: 0.3f, slowRate: 0.1f, extraDamageRate: 0.1f),
                    2 => new ActiveBallStats(37, 6f, chance: 0.35f, slowRate: 0.15f, extraDamageRate: 0.15f),
                    _ => new ActiveBallStats(50, 7f, chance: 0.4f, slowRate: 0.2f, extraDamageRate: 0.2f)
                };

            case BallType.Laser:
                return value switch
                {
                    1 => new ActiveBallStats(11, areaDamage: 7),
                    2 => new ActiveBallStats(15, areaDamage: 11),
                    _ => new ActiveBallStats(19, areaDamage: 15)
                };

            case BallType.Ghost:
                return value switch
                {
                    1 => new ActiveBallStats(14),
                    2 => new ActiveBallStats(21),
                    _ => new ActiveBallStats(28)
                };

            case BallType.Cluster:
                return value switch
                {
                    1 => new ActiveBallStats(27, chance: 0.4f, areaDamage: 10),
                    2 => new ActiveBallStats(30, chance: 0.5f, areaDamage: 15),
                    _ => new ActiveBallStats(33, chance: 0.6f, areaDamage: 20)
                };
        }

        return new ActiveBallStats(8);
    }

    public static float GetWarmHeartRate(int level)
    {
        return Mathf.Clamp(level, 0, 3) switch
        {
            1 => 0.2f,
            2 => 0.3f,
            3 => 0.4f,
            _ => 0f
        };
    }

    public static float GetMagicMirrorRate(int level)
    {
        return Mathf.Clamp(level, 0, 3) switch
        {
            1 => 0.2f,
            2 => 0.4f,
            3 => 0.6f,
            _ => 0f
        };
    }

    public static float GetAmethystCritChance(int level)
    {
        return Mathf.Clamp(level, 0, 3) switch
        {
            1 => 0.1f,
            2 => 0.2f,
            3 => 0.3f,
            _ => 0f
        };
    }

    public static float GetEmeraldCritChance(int level)
    {
        return Mathf.Clamp(level, 0, 3) switch
        {
            1 => 0.2f,
            2 => 0.3f,
            3 => 0.4f,
            _ => 0f
        };
    }

    public static int GetLastMatchDamage(int level)
    {
        return Mathf.Clamp(level, 0, 3) switch
        {
            1 => 10,
            2 => 20,
            3 => 30,
            _ => 0
        };
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "StageWaves", menuName = "Bounce Defense/Stage Wave Table")]
public class StageWaves : ScriptableObject
{
    [SerializeField] private List<WaveConfig> waves = new();

    public int WaveCount => waves.Count;

    public WaveConfig GetWaveByIndex(int index)
    {
        if (index < 0 || index >= waves.Count)
        {
            return null;
        }

        return waves[index];
    }

    public WaveConfig GetWaveByNumber(int waveNumber)
    {
        for (int i = 0; i < waves.Count; i++)
        {
            WaveConfig wave = waves[i];

            if (wave != null && wave.WaveNumber == waveNumber)
            {
                return wave;
            }
        }

        return null;
    }

    public bool HasWaveNumber(int waveNumber)
    {
        return GetWaveByNumber(waveNumber) != null;
    }
}

[Serializable]
public class WaveConfig
{
    [SerializeField] private int waveNumber = 1;
    [SerializeField] private List<MonsterSpawnCount> monsters = new();

    public int WaveNumber => waveNumber;
    public IReadOnlyList<MonsterSpawnCount> Monsters => monsters;
}

[Serializable]
public class MonsterSpawnCount
{
    [SerializeField] private MonsterData monsterData;
    [SerializeField] private int count;

    public MonsterData MonsterData => monsterData;
    public int Count => count;
}

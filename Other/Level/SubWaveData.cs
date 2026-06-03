using System;
using System.Collections.Generic;

[Serializable]
public class SubWaveData
{
    // Ma trận [row, col] = EnemyID
    public string[,] grid;   // 3x7
}

[Serializable]
public class WaveData
{
    public List<SubWaveData> subWaves = new List<SubWaveData>();
}

[Serializable]
public class LevelData
{
    public List<WaveData> waves = new List<WaveData>();
    public int coint;
    public int gem;
    public int scale;
}

using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;

public class LevelSystem : Singleton<LevelSystem>, IInitializable
{
    [Header("References")]
    [SerializeField] TextAsset csvFile = null;
    public EnemyDatabase enemyDb;

    [Header("Grid Parent (origin reference)")]
    // Thằng cha làm gốc: mọi toạ độ grid được tính so với transform này.
    // Nếu để null thì dùng transform của object chứa script này.
    public Transform gridParent;

    [Header("Grid Settings")]
    public int rows = 4;
    public int cols = 4;
    public float spacingX = 2f;
    public float spacingY = 2f;
    // origin là offset local (so với gridParent) — ví dụ (0,0) = đúng vị trí của gridParent
    public Vector2 origin = Vector2.zero;
    public bool originTopLeft = true;

    private readonly Vector2 x = new Vector2(-0.06f, -0.245f);


    private LevelData level;
    private WaveData waveDataCurrent;
    public int currentWave{ get; private set; }
    public int currentSub{ get; private set; }
    private List<List<Enemy>> enemyWaveCurrent = new();
    public void Init()
    {
        if (LevelLoader.csvData != null) csvFile = LevelLoader.csvData;
        if(LevelLoader.mapPrefab != null) Instantiate(LevelLoader.mapPrefab);
        level = LoadFromCsv(csvFile);
        currentWave = 0;
        currentSub = 0;

        OnStartNewWave();
    }
    // ========== GRID ==========
    public Vector3 GetLocalPos(int row, int col)
    {
        // row: 0..rows-1, col: 0..cols-1
        float x = origin.x + col * spacingX;
        float y = origin.y + (originTopLeft ? -row * spacingY : row * spacingY);
        return new Vector3(x, y, 0f);
    }
    public Vector3 GetPos(int row, int col)
    {
        Vector3 localPos = GetLocalPos(row, col);
        // TransformPoint tính toán world position dựa trên parent's position/rotation/scale
        return gridParent.TransformPoint(localPos);
    }

    // ========== LOADER ==========
    public LevelData LoadFromCsv(TextAsset csv)
    {
        if (csv == null) return null;
        var lines = csv.text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length < 2) return null;

        var levelData = new LevelData();
        var temp = new Dictionary<int, WaveData>();

        for (int i = 1; i < lines.Length; i++)
        {
            var colsArr = lines[i].Split(',');

            // Đảm bảo mảng có đủ 2 + rows*cols phần tử (padding rỗng nếu thiếu)
            int expected = 2 + rows * cols;
            if (colsArr.Length < expected)
            {
                var padded = new string[expected];
                Array.Copy(colsArr, padded, colsArr.Length);
                for (int k = colsArr.Length; k < expected; k++) padded[k] = "";
                colsArr = padded;
            }

            int waveId = int.Parse(colsArr[0]);
            int subId = int.Parse(colsArr[1]);

            if (!temp.TryGetValue(waveId, out var wave))
            {
                wave = new WaveData();
                temp.Add(waveId, wave);
            }

            var sub = new SubWaveData();
            sub.grid = new string[rows, cols];

            // COLUMN-MAJOR: Cột trước → Hàng sau
            // s = 0..(rows*cols - 1)
            // col = s / rows; row = s % rows   (0-based nội bộ)
            for (int s = 0; s < rows * cols; s++)
            {
                string val = colsArr[2 + s].Trim();
                int col = s / rows;
                int row = s % rows;

                sub.grid[row, col] = string.IsNullOrWhiteSpace(val) ? "" : val;
            }

            // Chèn sub theo thứ tự
            if (wave.subWaves.Count < subId)
                wave.subWaves.Insert(subId - 1, sub);
            else if (wave.subWaves.Count == subId - 1)
                wave.subWaves.Add(sub);
            else
                wave.subWaves[subId - 1] = sub;
        }

        foreach (var kv in temp) levelData.waves.Add(kv.Value);
        return levelData;
    }

    // ========== SPAWNER ==========
    public List<Enemy> SpawnCurrentSubWave(int currentSub)
    {
        if (level == null) return null;
        if (currentWave >= level.waves.Count) return null;
        var wave = level.waves[currentWave];
        if (currentSub >= wave.subWaves.Count) return null;

        var sub = wave.subWaves[currentSub]; 
        List<Enemy> enemys = new();
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                string id = sub.grid[r, c]; print(id);
                if (string.IsNullOrEmpty(id)) continue;

                EnemyType type = EnemyDatabase.ParseId(id);
                var prefab = enemyDb.GetPrefab(type);
                if (!prefab) continue;

                GameUtils.GetFromPool_3(prefab, enemyDb.GetListEnemyByType(type), GetPos(r, c), Quaternion.identity, (e) =>
                {
                    CharacterManager.Instance.enemies.Add(e);
                    enemys.Add(e); e.InitAlive();

                    e.gameObject.SetActive(false);
                }, () => Debug.Log("run"));
            }
        }

        return enemys;
    }

    public bool OnStartNewWave()
    {
        if (currentWave >= level.waves.Count) return false;

        enemyWaveCurrent.Clear(); CharacterManager.Instance.enemies.Clear();
        waveDataCurrent = level.waves[currentWave];

        for (int i = 0; i < waveDataCurrent.subWaves.Count; i++)
        {
            enemyWaveCurrent.Add(SpawnCurrentSubWave(i));
        }

        currentWave++; currentSub = 0; return true;
    }
    public bool isWaveLast()
    {
        return currentWave == level.waves.Count;
    }
    public List<Enemy> NextSubWave()
    {
        if (currentSub <= waveDataCurrent.subWaves.Count - 1)
        {
            var wave = enemyWaveCurrent[currentSub];

            foreach (var e in wave)
            {
                e.gameObject.SetActive(true);
                GameUtils.GetFromPool(GameManager.Instance.smokeEffect, GameManager.Instance.smokeEffects, e.transform.TransformPoint(x), Quaternion.identity);
            }

            currentSub++;

            return wave;
        }

        return null;
    }
    public int GetCountWave()
    {
        return level.waves.Count;
    }
}

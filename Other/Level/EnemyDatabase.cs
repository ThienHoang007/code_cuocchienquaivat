using UnityEngine;
using System;
using System.Collections.Generic;

public enum EnemyType
{
    None,
    Orc,
    Armored,
    ArmoredSkeleton,
    Elite,
    Greatsword,
    Rider,
    Skeleton,
    Archer
}

[Serializable]
public class EnemyPrefabEntry
{
    public EnemyType type;
    public GameObject prefab;
}

public class EnemyDatabase : MonoBehaviour, IInitializable
{
    public List<EnemyPrefabEntry> entries;
    public Dictionary<EnemyType, List<GameObject>> enemyPrefabMap = new();
    private Dictionary<EnemyType, GameObject> map;

    public void Init()
    {
        map = new Dictionary<EnemyType, GameObject>();
        foreach (var e in entries)
            if (!map.ContainsKey(e.type))
                map.Add(e.type, e.prefab);
    }
    public List<GameObject> GetListEnemyByType(EnemyType type)
    {
        // Nếu chưa tồn tại type trong dictionary thì khởi tạo list mới
        if (!enemyPrefabMap.TryGetValue(type, out var list))
        {
            list = new List<GameObject>();
            enemyPrefabMap[type] = list;
        }

        return list;
    }

    public void AddEnemyToList(EnemyType type, GameObject enemy)
    {
        // Lấy list tương ứng với type (sẽ tự tạo nếu chưa có)
        var list = GetListEnemyByType(type);

        // Thêm enemy vào list
        list.Add(enemy);
    }

    public GameObject GetPrefab(EnemyType type)
    {
        return map != null && map.TryGetValue(type, out var p) ? p : null;
    }

    public static EnemyType ParseId(string id)
    {
        if (string.IsNullOrEmpty(id)) return EnemyType.None;
        return (EnemyType)Enum.Parse(typeof(EnemyType), id, true);
    }
}

using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public static class SaveSystem
{
    private const string KEYSAVE = "Save";
    // Dùng để lấy dữ liệu đã lưu hoặc khởi tạo nếu lần đầu
    public static void SaveData(Data data)
    {
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(KEYSAVE, json);
        PlayerPrefs.Save();
    }
    public static Data LoadData()
    {
        if (PlayerPrefs.HasKey(KEYSAVE))
        {
            string json = PlayerPrefs.GetString(KEYSAVE);
            return JsonUtility.FromJson<Data>(json);
        }

        // Nếu chưa có dữ liệu thì tạo Data mặc định
        Data defaultData = new Data();
        // có thể gán giá trị mặc định ở đây, ví dụ:
        // defaultData.gold = 0;
        // defaultData.level = 1;

        SaveData(defaultData);  // lưu lại luôn để lần sau có
        return defaultData;
    }
    public static Data.IslandProgress GetIslandByType(TypeIsland type, List<Data.IslandProgress> islandProgresses)
    {
        foreach (Data.IslandProgress i in islandProgresses)
        {
            if (type == i.islandName) return i;
        }
        return null;
    }
}

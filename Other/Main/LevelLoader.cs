using UnityEngine;

public static class LevelLoader
{
    public static TypeIsland islandName;
    public static int levelIndex;
    public static TextAsset csvData;
    public static GameObject mapPrefab;

    public static RewardData reward;

    [System.Serializable]
    public struct RewardData
    {
        public int coin;
        public int gem;
        public int potion;
        public CharacterStatsTable characterReward; // null nếu không có nhân vật
    }

    // Hàm hỗ trợ reset (khi bắt đầu level mới)
    public static void ClearReward()
    {
        reward = new RewardData();
    }
}

using System;
using System.Collections.Generic;

[Serializable]
public class Data
{
    public int coin = 100;
    public int gem = 0;
    public int tocken = 10;
    public bool isIinitDataHero = true;
    public bool isFirstUnlockBossMode = true;
    public bool isRemoveAds = false;
    public List<CharacterData> characterDatas = new();

    public List<IslandProgress> islands = new();

    // ===============================
    // ====== LỚP CON ================
    // ===============================
    [Serializable]
    public class BossMode
    {
        public bool isUnlocked;            // Mở vĩnh viễn sau khi set true
        public long nextAvailableUnix = 0; // Thời điểm UTC được chơi lại (0 = sẵn sàng)
    }
    public BossMode boss = new BossMode();

    [Serializable]
    public class CharacterData
    {
        public int id;                 // ID của nhân vật (theo ScriptableObject)
        public int level;              // Cấp độ hiện tại
        public float attack;           // Chỉ số tấn công hiện tại
        public float defense;          // Chỉ số phòng thủ hiện tại
        public float hp;               // Máu hiện tại
        public bool isUnlocked;        // Đã mở khóa chưa

        public CharacterData(int id, int level, float attack, float defense, float hp)
        {
            this.id = id;
            this.level = level;
            this.isUnlocked = true;
            this.attack = attack;
            this.defense = defense;
            this.hp = hp;
        }
    }

    [Serializable]
    public class IslandProgress
    {
        public TypeIsland islandName;
        public int currentLevel;
        public bool isCompleted;
        public bool currentIsland;
        public int totalLevel;

        public IslandProgress(TypeIsland islandName, int totalLevel)
        {
            this.islandName = islandName;
            this.currentLevel = 1;
            this.isCompleted = false;
            this.currentIsland = true;
            this.totalLevel = totalLevel;
        }

        public bool isLastLevel()
        {
            return currentLevel == totalLevel;
        }
        public void OnComplateIsland()
        {
            this.isCompleted = true;
            this.currentIsland = false;
        }
    }
}

    
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

public static class GameUtils
{
    /// <summary>
    /// Kiểm tra một điểm có nằm trong Bounds theo X và Y (bỏ qua Z)
    /// </summary>
    public static bool Contains2D(Bounds bounds, Vector3 point)
    {
        return point.x >= bounds.min.x && point.x <= bounds.max.x &&
               point.y >= bounds.min.y && point.y <= bounds.max.y;
    }
    public static GameObject GetFromPool(GameObject prefab, List<GameObject> pool, Vector3 position, Quaternion rotation, Action<GameObject> onCreate = null, Transform parent = null)
    {
        foreach (GameObject obj in pool)
        {
            if (!obj.activeInHierarchy)
            {
                obj.transform.SetPositionAndRotation(position, rotation);
                obj.transform.SetParent(parent);
                onCreate?.Invoke(obj);
                obj.SetActive(true);
                return obj;
            }
        }
        GameObject newObj = GameObject.Instantiate(prefab, position, rotation, parent);
        pool.Add(newObj);
        onCreate?.Invoke(newObj);

        return newObj;
    }
    public static GameObject GetFromPool_2(GameObject prefab, List<GameObject> pool, Action<GameObject> onCreate = null, Transform parent = null)
    {
        foreach (GameObject obj in pool)
        {
            if (!obj.activeInHierarchy)
            {
                obj.SetActive(true);
                obj.transform.SetParent(parent);
                onCreate?.Invoke(obj);
                return obj;
            }
        }
        GameObject newObj = GameObject.Instantiate(prefab, parent);
        pool.Add(newObj);
        onCreate?.Invoke(newObj);

        return newObj;
    }
    public static GameObject GetFromPool_3(GameObject prefab, List<GameObject> pool, Vector3 position, Quaternion rotation, Action<Enemy> onCreate = null, Action debug = null)
    {
        foreach (GameObject obj in pool)
        {
            Enemy e = obj.GetComponent<Enemy>();
            if (!obj.activeInHierarchy && e.CanInstantiate)
            {
                debug?.Invoke();
                obj.transform.SetPositionAndRotation(position, rotation);
                obj.transform.SetParent(null);
                onCreate?.Invoke(e);

                e.CanInstantiate = false;
                return obj;
            }
        }
        GameObject newObj = GameObject.Instantiate(prefab, position, rotation, null);
        Enemy e_2 = newObj.GetComponent<Enemy>();
        pool.Add(newObj);
        onCreate?.Invoke(e_2);

        return newObj;
    }
    /// <summary>
    /// Tính damage sau khi trừ giáp (armor).
    /// Giáp càng cao thì damage giảm càng nhiều (tuyến tính).
    /// </summary>
    /// <param name="rawDamage">Sát thương gốc</param>
    /// <param name="armor">Chỉ số giáp</param>
    /// <param name="armorCoefficient">
    /// Hệ số giảm (ví dụ: 0.05 nghĩa là mỗi 1 giáp giảm 5% damage cơ bản)
    /// </param>
    /// <returns>Sát thương cuối cùng sau khi trừ giáp (không nhỏ hơn 0)</returns>
    // Giáp vô hạn nhưng giảm damage tiệm cận 60%
    public static float CalculateDamage(float rawDamage, float armor, float k = 100f, float maxReduction = 0.3f)
    {
        float reduction = maxReduction * (armor / (armor + k)); // tiệm cận 40%
        float finalDamage = rawDamage * (1f - reduction);
        return finalDamage;
    }

    public static void CleanNullsInPlace<T>(List<T> source) where T : UnityEngine.Object
    {
        source.RemoveAll(x => x == null);
    }
    public static T GetLeader<T>(List<T> list, System.Func<T, bool> isDead) where T : class
    {
        while (list.Count > 0 && (list[0] == null || isDead(list[0])))
        {
            list.RemoveAt(0);
        }
        return list.Count > 0 ? list[0] : null;
    }
    
    // =================== CẤU HÌNH ===================
    private const float baseCoin = 100f;         // vàng cấp 1
    private const float coinMultiplier = 1.35f;  // hệ số tăng vàng

    private const float basePotion = 10f;        // potion cấp 1
    private const float potionMultiplier = 1.15f;// hệ số tăng potion (tăng chậm hơn)

    // =================== HÀM CHÍNH ===================
    /// <summary>
    /// Trả về giá trị coin và potion cần cho level cụ thể.
    /// </summary>
    public static (int coin, int potion) GetUpgradeCost(int level)
    {
        if (level < 1) level = 1;

        // Hàm mũ cho vàng
        // 100 * (1.35)^(level - 1)
        int coinCost = Mathf.RoundToInt(baseCoin * Mathf.Pow(coinMultiplier, level - 1));

        // Hàm mũ cho potion
        // 10 * (1.15)^(level - 1)
        int potionCost = Mathf.RoundToInt(basePotion * Mathf.Pow(potionMultiplier, level - 1));

        return (coinCost, potionCost);
    }

    // =================== NÂNG CẤP & REWARD ===================
    /*Thiếu coin → tăng wCoinSlope (độ dốc) hoặc tăng wCoinFirst.

    Thiếu potion → tăng wPotSlope hoặc wPotFirst.

    Early game yếu → tăng wCoinBase, wPotBase.

    Cuối game vọt quá → hạ wCoinSlope/wPotSlope hoặc hạ coinMax/potMax*/

    // === 1. Tính vàng & potion thưởng mỗi màn chơi ===
    public static (int coin, int potion) GetLevelReward(int level, bool isNewLevel = true)
    {
        if (level < 1) level = 1;

        // ---- Trọng số tuyến tính (ví dụ) ----
        float wCoinBase = 200f, wCoinSlope = 180f, coinMin = 200f, coinMax = 20000f;
        float wPotBase = 20f, wPotSlope = 1.45f, potMin = 1f, potMax = 200f;

        // chơi lại giảm 60% => factor = 1.0 (first) hoặc 0.4 (replay)
        float clearFactor = isNewLevel ? 1.0f : 0.4f;

        float coinF = (wCoinBase + wCoinSlope * level) * clearFactor;
        coinF = Mathf.Clamp(coinF, coinMin, coinMax);

        float potionF = (wPotBase + wPotSlope * level) * clearFactor;
        potionF = Mathf.Clamp(potionF, potMin, potMax);

        return (Mathf.RoundToInt(coinF), Mathf.RoundToInt(potionF));
    }
    public static int GetLevelSystemIsland(TypeIsland typeIsland)
    {
        switch(typeIsland)
        {
            case TypeIsland.Lora: return 0;
            case TypeIsland.Veka: return 5;
            case TypeIsland.Niru: return 5 + 8 * 1;
            case TypeIsland.Sora: return 5 + 8 * 2;
            case TypeIsland.Tiru: return 5 + 8 * 3;
            case TypeIsland.Thap: return 5 + 8 * 4; 
            default: return 0;
        }
    }
    // === 2. Tính chỉ số sau khi nâng cấp ===
    public static Stats GetStatsAfterUpgrade(Stats stats, int level)
    {
        float multiplier = .07f;
        float finalHP = stats.baseHP * multiplier * level;
        float finalDamage = stats.baseAttack * multiplier * level;
        float finalArmor = stats.baseDefense * multiplier * level;

        return new Stats(finalDamage, finalHP, finalArmor);
    }

    // === 3. Tính “power” tổng hợp của hero (tuỳ chọn để debug/cân bằng) ===
    public static float GetHeroPower(Stats stats)
    {
        // Damage và HP ảnh hưởng lớn, Armor ảnh hưởng nhỏ
        return stats.baseAttack * 1.5f + stats.baseHP * 0.3f + stats.baseDefense * 10f;
    }

    /// <summary>
    /// Nhận thưởng kết thúc màn. Nếu watchedAd = true: coin/gem/potion x2 (character không nhân đôi).
    /// Gọi hàm này từ callback "đã xem quảng cáo thành công" hoặc khi người chơi chọn nhận thưởng thường.
    /// </summary>
    public static void ClaimLevelReward(bool watchedAd)
    {
        // 1) Load data hiện tại
        Data data = SaveSystem.LoadData();
        if (data == null)
        {
            Debug.LogError("[RewardManager] Data null! Không thể nhận thưởng.");
            return;
        }

        // 2) Lấy reward từ LevelLoader
        var r = LevelLoader.reward;

        int coinToAdd   = r.coin;
        int gemToAdd    = r.gem;
        int potionToAdd = r.potion; // Lưu ý: tạm map vào 'tocken' trong Data (xem chú thích bên dưới)

        if (watchedAd)
        {
            coinToAdd   *= 2;
            gemToAdd    *= 2;
            potionToAdd *= 2;
        }

        // 3) Cộng tài nguyên (NOTE: Data hiện có 'tocken' nhưng không có 'potion'
        // => tạm thời map potion -> tocken. Nếu bạn có trường potion riêng trong Data, hãy thay thế dòng này.)
        data.coin   += coinToAdd;
        data.gem    += gemToAdd;
        data.tocken += potionToAdd;

        // 4) Xử lý thưởng nhân vật (không nhân đôi)
        int  grantedCharacterId = -1;

        if (LevelLoader.reward.characterReward != null)
        {
            // Giả định CharacterStatsTable có field 'id' (int). Nếu khác, thay theo field bạn đang dùng.
            int charId = LevelLoader.reward.characterReward.id;
            grantedCharacterId = charId;

            var already = data.characterDatas.FirstOrDefault(c => c.id == charId);
            if (already == null)
            {
                // Nếu bạn có base stat trong CharacterStatsTable (vd: baseAtk/baseDef/baseHP) thì set vào đây.
                // Ở đây mình để level=1, chỉ số = 0 cho an toàn (bạn có thể đồng bộ lại ở nơi khác).
                var newChar = new Data.CharacterData(
                    id: charId,
                    level: 1,
                    attack: LevelLoader.reward.characterReward.damageDefaul,
                    defense: LevelLoader.reward.characterReward.amorDefaul,
                    hp: LevelLoader.reward.characterReward.hpDefaul
                );
                data.characterDatas.Add(newChar);
            }
            // else: đã sở hữu -> bỏ qua (không cộng gì thêm)
        }

        // 5) Lưu & dọn reward tạm
        SaveSystem.SaveData(data);
        LevelLoader.ClearReward();
    }

    /// <summary> Tiện ích: nhận thưởng thường (không xem quảng cáo) </summary>
    public static void ClaimNormal() => ClaimLevelReward(false);

    /// <summary> Tiện ích: nhận thưởng x2 (đã xem quảng cáo) </summary>
    public static void ClaimDouble() => ClaimLevelReward(true);

    private const string KEY_COUNT = "WatchAds_Count";
    private const string KEY_DATE  = "WatchAds_Date";
    public  const int DAILY_LIMIT  = 4; // cho phép xem 3 lần/ngày

    /// Gọi mỗi lần mở popup hoặc trước khi kiểm tra
    public static void EnsureToday()
    {
        string today = DateTime.Now.ToString("yyyyMMdd");
        string saved = PlayerPrefs.GetString(KEY_DATE, string.Empty);
        if (saved != today)
        {
            PlayerPrefs.SetString(KEY_DATE, today);
            PlayerPrefs.SetInt(KEY_COUNT, 0);
            PlayerPrefs.Save();
        }
    }

    public static bool CanWatch()
    {
        EnsureToday();
        int c = PlayerPrefs.GetInt(KEY_COUNT, 0);
        return c < DAILY_LIMIT;
    }

    public static int Increment() // trả về số lần đã xem sau khi cộng
    {
        EnsureToday();
        int c = PlayerPrefs.GetInt(KEY_COUNT, 0) + 1;
        PlayerPrefs.SetInt(KEY_COUNT, c);
        PlayerPrefs.Save();
        return c;
    }
    public static int CountWatch()
    {
        return PlayerPrefs.GetInt(KEY_COUNT);
    }
    public static int CountToday()
    {
        EnsureToday();
        return PlayerPrefs.GetInt(KEY_COUNT, 0);
    }

    public static TimeSpan TimeUntilReset()
    {
        DateTime now = DateTime.Now;
        DateTime tomorrow0h = now.Date.AddDays(1);
        return tomorrow0h - now;
    }
}

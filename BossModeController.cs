using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using TMPro;

public class BossModeController : MonoBehaviour,IInitializable
{
    public static BossModeController Instance { get; private set; }

    [Header("Refs")]
    public Button playBossButton;
    public GameObject iconlock;
    public TextMeshProUGUI countdownText;

    [Header("Config")]
    public int secondsCooldown = 86400; // 24h

    private Data _data;
    private Coroutine _tickRoutine;

    private const string SAVE_KEY = "SaveData_JSON";

    public void Init()
    {
        Instance = this;

        _data = LoadDataOrCreate();
        RefreshUIOnce();

        if (_tickRoutine != null) StopCoroutine(_tickRoutine);
        _tickRoutine = StartCoroutine(TickCountdown());
    }

    /// <summary>Mở Boss vĩnh viễn (idempotent)</summary>
    public void ForceUnlockBoss(bool playImmediately = true)
    {
        if (!_data.boss.isUnlocked)
            _data.boss.isUnlocked = true;

        if (playImmediately)
            _data.boss.nextAvailableUnix = 0; // sẵn sàng
        SaveData(_data);
        RefreshUIOnce();
    }

    /// <summary>Khóa Boss (nếu cần trong dev)</summary>
    public void LockBoss()
    {
        _data.boss.isUnlocked = false;
        SaveData(_data);
        RefreshUIOnce();
    }

    /// <summary>Xóa cooldown, cho chơi ngay</summary>
    public void ResetBossCooldown()
    {
        _data.boss.nextAvailableUnix = 0;
        SaveData(_data);
        RefreshUIOnce();
    }

    // ====== UI & Play ======

    public void OnClickPlayBoss()
    {
        if (!_data.boss.isUnlocked)
        {
            Ping(countdownText);
            return;
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (now < _data.boss.nextAvailableUnix)
        {
            Ping(countdownText);
            return;
        }

        // Set cooldown
        _data.boss.nextAvailableUnix = now + secondsCooldown;
        SaveData(_data);

        string path = $"Boss/Boss";
        TextAsset textAsset = Resources.Load<TextAsset>(path);
        if (textAsset == null)
        {
            Debug.LogError($"[Play] Không tìm thấy file: Resources/{path}.txt");
            return;
        }

        LevelLoader.csvData = textAsset;
        LevelLoader.mapPrefab = null;

        LevelLoader.reward = new LevelLoader.RewardData
        {
            coin = 100,
            potion = 0,
            gem = 7,
            characterReward = null
        };
        
        // Load scene / bật gameplay boss
        LoadingManager.Instance.LoadSceneAsync("Boss");

        RefreshUIOnce();

        if (playBossButton)
        {
            playBossButton.interactable = false;
            DOVirtual.DelayedCall(0.5f, () => playBossButton.interactable = true);
        }
    }

    private IEnumerator TickCountdown()
    {
        var wait = new WaitForSecondsRealtime(0.2f);
        while (true)
        {
            RefreshUIOnce();
            yield return wait;
        }
    }

    private void RefreshUIOnce()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (!_data.boss.isUnlocked)
        {
            if (countdownText) countdownText.gameObject.SetActive(false);
            if (iconlock) iconlock.SetActive(true);
            if (playBossButton) playBossButton.interactable = false;
            return;
        }

        // Boss đã mở
        if (_data.boss.nextAvailableUnix == 0 || now >= _data.boss.nextAvailableUnix)
        {
            if (countdownText)
            {
                countdownText.gameObject.SetActive(true);
                countdownText.text = string.Empty;
            }
            if (iconlock) iconlock.SetActive(false);
            if (playBossButton) playBossButton.interactable = true;
        }
        else
        {
            long remain = _data.boss.nextAvailableUnix - now;
            if (countdownText) countdownText.text = FormatHMS(remain);
            if (iconlock) iconlock.SetActive(false);
            if (playBossButton) playBossButton.interactable = false;
        }
    }

    private static string FormatHMS(long seconds)
    {
        long h = seconds / 3600;
        long m = (seconds % 3600) / 60;
        long s = seconds % 60;
        return $"{h:00}h:{m:00}p:{s:00}s";
    }

    private static void Ping(Behaviour b)
    {
        if (b == null) return;
        var tr = (b as Component).transform;
        tr.DOKill();
        tr.localScale = Vector3.one;
        tr.DOPunchScale(new Vector3(0.1f, 0.1f, 0f), 0.2f, 10, 0.8f);
    }

    // ====== Save/Load demo bằng PlayerPrefs (thay bằng SaveSystem của bạn nếu có) ======
    private static Data LoadDataOrCreate()
    {
        if (PlayerPrefs.HasKey(SAVE_KEY))
        {
            string json = PlayerPrefs.GetString(SAVE_KEY);
            if (!string.IsNullOrEmpty(json))
            {
                try { return JsonUtility.FromJson<Data>(json); }
                catch { }
            }
        }
        return new Data();
    }

    private static void SaveData(Data d)
    {
        string json = JsonUtility.ToJson(d);
        PlayerPrefs.SetString(SAVE_KEY, json);
        PlayerPrefs.Save();
    }
}

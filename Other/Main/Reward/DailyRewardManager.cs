using System;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class DailyRewardManager : Singleton<DailyRewardManager>
{
    [Header("Config")]
    public TextAsset csvFile;              // file CSV import vào Inspector
    public GameObject rewardPrefab;        // prefab Reward
    public Transform rewardParent;         // grid layout chứa reward item
    public TextMeshProUGUI timerText;      // hiển thị giờ phút còn lại
    public GameObject focus;
    public GameObject obj_ParentReward;

    private List<Reward> rewardList = new();
    private int currentDay;
    private DateTime lastClaimDate;
    private void Start()
    {
        // Load dữ liệu ngày
        currentDay = PlayerPrefs.GetInt("DailyReward_LastClaimDay", 1);

        string lastClaimStr = PlayerPrefs.GetString("DailyReward_LastClaimDate", "");
        if (string.IsNullOrEmpty(lastClaimStr))
        {
            // Nếu lần đầu tiên → set hôm qua
            lastClaimDate = DateTime.Now.Date.AddDays(-1);
            PlayerPrefs.SetString("DailyReward_LastClaimDate", lastClaimDate.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();
        }
        else
        {
            lastClaimDate = DateTime.Parse(lastClaimStr);
        }

        LoadDataFromCSV();

        if(CanClaimToday())
        {
            if (PlayerPrefs.GetInt("TUTORIAL_DONE_V1", 0) != 1) return;
            UIManager.Instance.OpenPopup(PopupType.DailyReward);
        }
    }

    /// <summary>
    /// Kiểm tra có thể claim không
    /// </summary>
    public bool CanClaimToday()
    {
        DateTime today = DateTime.Now.Date;

        if (today == lastClaimDate)
            return false; // hôm nay đã nhận rồi
        if (today > lastClaimDate)
            return true;  // sang ngày mới, có thể claim
        return false;     // hôm nay < lastClaimDate (người chơi chỉnh giờ) → không cho nhận
    }

    private void Update()
    {
        DateTime today = DateTime.Now.Date;

        if (today == lastClaimDate)
        {
            // Đã nhận hôm nay → hiển thị countdown tới ngày mai
            DateTime nextDay = lastClaimDate.AddDays(1);
            TimeSpan remain = nextDay - DateTime.Now;

            timerText.text = $"Next: {remain.Hours:D2}h {remain.Minutes:D2}m";
        }
        else
        {
            // Chưa nhận hôm nay → Ready
            timerText.text = "Ready!";
        }
    }


    private void LoadDataFromCSV()
    {
        rewardList.Clear();

        string[] lines = csvFile.text.Split('\n');
        for (int i = 1; i < lines.Length; i++) // bỏ dòng header
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;

            string[] cols = lines[i].Split(',');
            int day = int.Parse(cols[0]);
            string typeStr = cols[1].Trim();
            int amount = int.Parse(cols[2]);

            Reward.TypeReward type = Enum.Parse<Reward.TypeReward>(typeStr);

            GameObject go = Instantiate(rewardPrefab, rewardParent);
            Reward reward = go.GetComponent<Reward>();

            bool isClaimed = (day < currentDay);
            bool isCurrentDay = (day == currentDay);

            reward.focus = focus;
            reward.Init(day, type, amount, isClaimed, isCurrentDay: day == currentDay);

            rewardList.Add(reward);
        }
    }

    private void CreateRewardUI()
    {
        // Đã xử lý trong LoadDataFromCSV
    }
}

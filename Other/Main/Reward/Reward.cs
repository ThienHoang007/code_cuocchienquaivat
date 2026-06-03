using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class Reward : MonoBehaviour
{
    public enum TypeReward { Gold, Gem, Potion }

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI amountText;
    [SerializeField] private TextMeshProUGUI dayText;   // text ngày "Day X"
    [SerializeField] private Image iconReward;
    [SerializeField] private Button btnReward;
    [HideInInspector] public GameObject focus;
    public GameObject check;           
    public Transform parentFocus;      

    // Sprite gán ngoài Inspector
    public Sprite goldSprite;
    public Sprite gemSprite;
    public Sprite potionSprite;

    // Lưu state nội bộ
    private TypeReward rewardType;
    private int rewardAmount;
    private int myDay;                 // <-- thêm biến lưu số ngày
    private bool isClaimed;
    private bool isCurrentDay;
    private Data data;

    public void Init(int day, TypeReward type, int amount, bool isClaimed, bool isCurrentDay)
    {
        myDay = day;
        rewardType = type;
        rewardAmount = amount;
        this.isClaimed = isClaimed;
        this.isCurrentDay = isCurrentDay;

        // Set text số lượng
        amountText.text = amount.ToString();

        // Set text ngày
        dayText.text = $"Day {day}";

        // Gán icon theo type
        switch (type)
        {
            case TypeReward.Gold: iconReward.sprite = goldSprite; break;
            case TypeReward.Gem: iconReward.sprite = gemSprite; break;
            case TypeReward.Potion: iconReward.sprite = potionSprite; break;
        }

        // Check state
        check.SetActive(isClaimed);

        // Focus state
        if (isCurrentDay && DailyRewardManager.Instance.CanClaimToday())
        {
            focus.SetActive(true);
            focus.transform.SetParent(parentFocus);
            focus.transform.localPosition = Vector3.zero;
        }

        // Button click
        btnReward.onClick.RemoveAllListeners();
        btnReward.onClick.AddListener(() =>
        {
            if (!isClaimed && isCurrentDay)
            {
                Claim();
            }
        });

        data = SaveSystem.LoadData();
    }


    private void Claim()
    {
        if (!DailyRewardManager.Instance.CanClaimToday())
        {
            Debug.Log("Hôm nay đã nhận rồi!");
            return;
        }
        Debug.Log($"Nhận {rewardAmount} {rewardType}");
        UIManager.Instance.UpdateCoin(rewardAmount, rewardType, this.data);
        SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_Button);

        check.SetActive(true);
        focus.SetActive(false);
        isClaimed = true;

        // Update PlayerPrefs
        var today = System.DateTime.Now.Date;
        PlayerPrefs.SetInt("DailyReward_LastClaimDay", myDay + 1);
        PlayerPrefs.SetString("DailyReward_LastClaimDate", today.ToString("yyyy-MM-dd"));
        PlayerPrefs.Save();
    }
}

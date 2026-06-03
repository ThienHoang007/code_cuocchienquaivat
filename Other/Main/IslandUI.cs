using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class IslandUI : MonoBehaviour, IInitializable
{
    public TypeIsland typeIsland;
    public Transform parentGridLevel;
    public TextMeshProUGUI text_Level;
    public Button button_Play;
    public Button button_eixt;

    [Header("Reward Config")]
    public CharacterStatsTable characterReward;
    public int amountGemReward;
    public float scaleCoinAndPotion = 1f;

    private Vector2 sizeDefalut = new Vector2(128, 128);
    private Vector2 sizeScale = new Vector2(625, 625);

    // 0 = coin, 1 = potion, 2 = gem, 3 = character
    public Sprite[] sprites = new Sprite[3];

    [System.Serializable]
    public class RewardIsland
    {
        public Image iconReward;
        public TextMeshProUGUI amount;
    }

    private int selectedLevel;
    public RewardIsland[] rewardIslands = new RewardIsland[2];
    [HideInInspector] public Data.IslandProgress island = null;
    private Data data;

    [HideInInspector] public Vector3 originScale;
    [HideInInspector] public CanvasGroup canvasGroup;
    void OnEnable()
    {
        if (selectedLevel == parentGridLevel.transform.childCount && !island.isCompleted)
        {
            UpdateUIRewardEnd();
        }
        else
        {
            UpdateUIReward(selectedLevel);
        }
    }
    public void OnActive()
    {
                if (island.currentLevel == parentGridLevel.transform.childCount && !this.island.isCompleted)
            {
selectedLevel = island.currentLevel;
                    text_Level.text = "Level " + island.currentLevel;
                    UpdateUIRewardEnd(); // cuối đảo
            }
            else
            {
selectedLevel = island.currentLevel;
                    text_Level.text = "Level " + island.currentLevel;
                    UpdateUIReward(this.island.currentLevel); // level thường
            }
    }
    // =====================================================
    public void Init()
    {
        canvasGroup = this.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = this.AddComponent<CanvasGroup>();
        }
        originScale = this.transform.localScale;

        data = SaveSystem.LoadData();
        island = SaveSystem.GetIslandByType(typeIsland, data.islands);

        // Nếu là đảo đầu tiên và chưa có tiến độ -> tạo mới
        if (island == null && this.typeIsland == TypeIsland.Lora)
        {
            Data.IslandProgress islandProgressCurrent = GetIslandCurrent();
            if (islandProgressCurrent != null) islandProgressCurrent.currentIsland = false;

            Data.IslandProgress islandProgress = new Data.IslandProgress(this.typeIsland, parentGridLevel.transform.childCount);
            data.islands.Add(islandProgress);

            SaveSystem.SaveData(data);

            island = SaveSystem.GetIslandByType(typeIsland, data.islands);
        }

        if (island == null) return;

        InitCellLevel();
        button_Play.onClick.AddListener(OnClickButton);
        button_eixt.onClick.AddListener(DisiableObj);
    }
    public void DisiableObj()
    {
        // Hiệu ứng thu nhỏ + mờ dần
        DG.Tweening.Sequence seq = DOTween.Sequence();
        seq.Join(this.transform.DOScale(this.originScale * 0.8f, 0.25f).SetEase(Ease.InBack));
        seq.Join(this.canvasGroup.DOFade(0f, 0.25f));

        // Sau khi hiệu ứng xong -> tắt gameObject
        seq.OnComplete(() =>
        {
            this.gameObject.SetActive(false);
            // Reset lại scale để lần sau Show() không bị nhỏ
            this.transform.localScale = this.originScale;
        });

        LevelLoader.ClearReward();
        SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_ButtonExit);
    }
    
    // =====================================================
    private void InitCellLevel()
    {
        for (int i = 0; i < parentGridLevel.transform.childCount; i++)
        {
            LevelCell levelCell = parentGridLevel.GetChild(i).GetComponent<LevelCell>();

            if (i == parentGridLevel.transform.childCount - 1 && !this.island.isCompleted)
            {
                levelCell.Setup(i + 1, island.currentLevel, (x) =>
                {
                    selectedLevel = x;
                    text_Level.text = "Level " + x;
                    UpdateUIRewardEnd(); // cuối đảo
                });
            }
            else
            {
                levelCell.Setup(i + 1, island.currentLevel, (x) =>
                {
                    selectedLevel = x;
                    text_Level.text = "Level " + x;
                    UpdateUIReward(x); // level thường
                });
            }
        }
    }

    // =====================================================
    private void UpdateUIReward(int level)
    {
        var reward = GameUtils.GetLevelReward(level + GameUtils.GetLevelSystemIsland(island.islandName), level == island.currentLevel);

        // Cập nhật UI
        rewardIslands[0].iconReward.sprite = sprites[0]; // coin
        rewardIslands[0].amount.text = reward.coin.ToString();

        rewardIslands[1].iconReward.sprite = sprites[1]; // potion
        rewardIslands[1].iconReward.GetComponent<RectTransform>().sizeDelta = sizeDefalut;
        rewardIslands[1].amount.text = reward.potion.ToString();

        // 🔹 Gán phần thưởng vào LevelLoader
        LevelLoader.reward = new LevelLoader.RewardData
        {
            coin = reward.coin,
            potion = reward.potion,
            gem = 0,
            characterReward = null
        };
    }

    private void UpdateUIRewardEnd()
    {
        // UI phần thưởng cuối đảo
        rewardIslands[0].iconReward.sprite = sprites[2]; // gem
        rewardIslands[0].amount.text = amountGemReward.ToString();

        rewardIslands[1].iconReward.sprite = characterReward.sprite; // nhân vật
        rewardIslands[1].iconReward.GetComponent<RectTransform>().sizeDelta = sizeScale;
        rewardIslands[1].amount.text = "1";

        // 🔹 Gán phần thưởng cuối đảo vào LevelLoader
        LevelLoader.reward = new LevelLoader.RewardData
        {
            coin = 0,
            potion = 0,
            gem = amountGemReward,
            characterReward = characterReward
        };
    }

    private void OnClickButton()
    {
        string path = $"{typeIsland}/level_{selectedLevel}";
        TextAsset textAsset = Resources.Load<TextAsset>(path);
        if (textAsset == null)
        {
            Debug.LogError($"[Play] Không tìm thấy file: Resources/{path}.txt");
            return;
        }

        // Load map prefab
        string mapPath = $"Maps/{typeIsland}";
        GameObject mapPrefab = Resources.Load<GameObject>(mapPath);
        if (mapPrefab == null)
        {
            Debug.LogError($"[Play] Không tìm thấy prefab map: Resources/{mapPath}.prefab");
        }

        // 🔹 Lưu dữ liệu vào LevelLoader
        LevelLoader.islandName = typeIsland;
        LevelLoader.levelIndex = selectedLevel;
        LevelLoader.csvData = textAsset;
        LevelLoader.mapPrefab = mapPrefab;

        // 🔹 Reward đã được gán sẵn từ UpdateUIReward()

        // Gọi loading scene
        LoadingManager.Instance.LoadSceneAsync("Level");
    }

    private (int coin, int potion) GetCoinAndPotionByLevel(int level)
    {
        // Ví dụ công thức đơn giản (bạn có thể sửa)
        int coin = Mathf.RoundToInt(level * 100 * scaleCoinAndPotion);
        int potion = Mathf.RoundToInt(level * 1 * scaleCoinAndPotion);
        return (coin, potion);
    }
    private Data.IslandProgress GetIslandCurrent()
    {
        foreach (var i in data.islands)
        {
            if (i.currentIsland) return i;
        }
        return null;
    }
}

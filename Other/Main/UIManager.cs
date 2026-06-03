using UnityEngine;
using System.Collections.Generic;
using TMPro;
using System.Collections;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [SerializeField] private List<BasePopup> allPopups = new();

    [Header("Text Coin")]
    [SerializeField] private TextMeshProUGUI text_coin;
    [SerializeField] private TextMeshProUGUI text_gem;
    [SerializeField] private TextMeshProUGUI text_potion;

    [Header("Setting")]
    [SerializeField] private SettingsManager settingsManager;

    [SerializeField] private Island[] islands = new Island[6];
    public GameObject obj_npc;

    private Dictionary<PopupType, BasePopup> popupDict = new();
    public BasePopup currentPopup{ get; private set; }
    private Data data;

    public AudioClip UI_Button;
    public AudioClip UI_ButtonExit;
    public AudioClip Background;
    public AudioClip ButtonClick_2;

    public GameObject PopupWatchAds;

    public GameObject PopupRemoveAds;
    public GameObject PopupRemoveAds_Sub;

    public BossModeController bossModeController;
    public HeroPopupController heroPopupController;
    public CameraController cameraController;
    public TutorialTypewriterOnceDW tutorialTypewriterOnceDW;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        foreach (var popup in allPopups)
        {
            popupDict[popup.popupType] = popup;

            // Gắn sự kiện closeButton nếu có
            if (popup.closeButton != null)
            {
                popup.closeButton.onClick.RemoveAllListeners();
                popup.closeButton.onClick.AddListener(() =>
                {
                    OpenPopup(popup.popupType);
                });
            }
        }

        cameraController.Init();
        tutorialTypewriterOnceDW.Init();
        heroPopupController.Init();
        bossModeController.Init();

        for (int i = 0; i < islands.Length; i++) // init island
        {
            islands[i].islandUI.Init();
            islands[i].Init();
        }
        settingsManager.Init();

        if (!GameUtils.CanWatch())
        {
            PopupWatchAds.gameObject.SetActive(false);
            var remain = GameUtils.TimeUntilReset();
        }
        data = SaveSystem.LoadData();

        if(data.boss.isUnlocked && data.isFirstUnlockBossMode)
        {
            BossModeController.Instance.ForceUnlockBoss();
            data.isFirstUnlockBossMode = false;
            SaveSystem.SaveData(data);
        }

        if(data.isRemoveAds)
        {
             Destroy(PopupRemoveAds);
             Destroy(PopupRemoveAds_Sub);
        }
    }

    void Start()
    {
        UpdateCoin(0, TypeCoin.Coin, this.data);
        UpdateCoin(0, TypeCoin.Gem, this.data);
        UpdateCoin(0, TypeCoin.Potion, this.data);

        SimpleAudio.Instance.PlayMusic(Background, true);

        if (LoadingManager.Instance.CountAdsCuurent == LoadingManager.Instance.CountAds)
        {
            StartCoroutine(StarPlayAdsAfterTime(.5f));
        }
        else LoadingManager.Instance.CountAdsCuurent++;

        TypeIsland type = GetDataIslandByIslandCurrent();
        Island island = null;

        foreach (var i in this.islands)
        {
            if (i.islandName == type) island = i;
        }

        if (island.canvas != null)
        {
            CameraController.Instance.MoveCameraToCanvas(island.canvas);
        }
    }
    private IEnumerator StarPlayAdsAfterTime(float time)
    {
        yield return new WaitForSeconds(time);
        AdsBuffer.Instance.ShowInterstitial((x) =>
        {
            if(x)
            {
                LoadingManager.Instance.CountAdsCuurent = 0;
            }
        });
    }
    public void OpenPopup(PopupType type)
    {
        if (currentPopup != null)
            currentPopup.Hide();

        popupDict[type].Show();
        currentPopup = popupDict[type];
        CameraController.Instance.isDrag = false;

        SimpleAudio.Instance.PlaySFX(UI_Button);
    }
    public void OpenPopupShop()
    {
        if (currentPopup != null)
            currentPopup.Hide();

        popupDict[PopupType.Shop].Show();
        currentPopup = popupDict[PopupType.Shop];
        CameraController.Instance.isDrag = true;

        SimpleAudio.Instance.PlaySFX(UI_Button);
    }
    public void CloseCurrent()
    {
        if (currentPopup != null)
        {
            currentPopup.Hide();
            currentPopup = null;
            CameraController.Instance.isDrag = true;

            SimpleAudio.Instance.PlaySFX(UI_ButtonExit);
        }
    }
    public void UpdateCoin(int amount, Reward.TypeReward type, Data data)
    {
        switch (type)
        {
            case Reward.TypeReward.Gold:
                data.coin += amount;
                text_coin.text = data.coin.ToString();
                break;
            case Reward.TypeReward.Gem:
                data.gem += amount;
                text_gem.text = data.gem.ToString();
                break;
            case Reward.TypeReward.Potion:
                data.tocken += amount;
                text_potion.text = data.tocken.ToString();
                break;
        }
        SaveSystem.SaveData(data);
    }
    public void UpdateCoin(int amount, TypeCoin type, Data dataUPdate)
    {
        switch (type)
        {
            case TypeCoin.Coin:
                dataUPdate.coin += amount;
                text_coin.text = dataUPdate.coin.ToString();
                SaveSystem.SaveData(dataUPdate);
                break;
            case TypeCoin.Gem:
                dataUPdate.gem += amount;
                text_gem.text = dataUPdate.gem.ToString();
                SaveSystem.SaveData(dataUPdate);
                break;
            case TypeCoin.Potion:
                dataUPdate.tocken += amount;
                text_potion.text = dataUPdate.tocken.ToString();
                SaveSystem.SaveData(dataUPdate);
                break;
        }
    }
    public void OnClickPlay()
    {
        TypeIsland type = GetDataIslandByIslandCurrent();
        Island island = null;

        foreach (var i in this.islands)
        {
            if (i.islandName == type) island = i;
        }

        if (island.canvas != null)
        {
            CameraController.Instance.MoveCameraToCanvas(island.canvas);
            island.Show();
        }

        SimpleAudio.Instance.PlaySFX(ButtonClick_2);
    }
    
    private TypeIsland GetDataIslandByIslandCurrent()
    {
        foreach (var i in data.islands)
        {
            if (i.currentIsland) return i.islandName;
        }
        return TypeIsland.Lora;
    }

    #region Ads
    public void WatchAds()
    {
        AdsBuffer.Instance.ShowRewarded(() =>
        {
            UpdateCoin(10, TypeCoin.Gem, this.data);

            int used = GameUtils.Increment(); // đã xem bao nhiêu sau lần này

            if (used >= GameUtils.DAILY_LIMIT)
            {
                PopupWatchAds.gameObject.SetActive(false);
            }

            CloseCurrent();
        });
    }
    #endregion

    #region IAP
    public void OnRemoveAds()
    {
        data.isRemoveAds = true;
        SaveSystem.SaveData(data);

        AdsBuffer.Instance.ActivateRemoveAdsFromPurchase();

        Destroy(PopupRemoveAds);
        Destroy(PopupRemoveAds_Sub);
    }

    public void OnBuyWinzard()
    {
         Data.CharacterData characterData = new Data.CharacterData(11, 1, 1, 100, 1700);
            data.characterDatas.Add(characterData);

            SaveSystem.SaveData(data);

            heroPopupController.ReData();
            heroPopupController.ShowHero(heroPopupController.currentIndex);
    }
    #endregion
}
public enum TypeCoin
{
    Coin, Gem, Potion
}

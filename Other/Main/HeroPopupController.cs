using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening; // <-- thêm
using System.Collections.Generic;
using System.Collections;
public class HeroPopupController : MonoBehaviour,IInitializable
{
    [Header("UI References")]
    public TextMeshProUGUI nameText;
    public Image roleIcon;
    public TextMeshProUGUI powerText;
    public TextMeshProUGUI attackText, defenseText, hpText;
    public TextMeshProUGUI desc1Text, desc2Text, desc3Text;

    [Header("Upgrade UI")]
    public TextMeshProUGUI coinText;
    public TextMeshProUGUI potionText;
    public Button upgradeButton;

    [Header("Button Type")]
    public Button lookButton;
    public Button unlockButton;
    public Button buyGemButton;
    public Button buyMoneyButton;

    [Header("Navigation")]
    public Button leftArrow;
    public Button rightArrow;

    [Header("Configs")]
    public List<CharacterStatsTable> allCharacters; 
    public List<Sprite> roleSprites;
    public GameObject[] stars = new GameObject[5];

    [Header("Animator")]
    public Animator heroAnimator; // gán Animator của popup vào đây

    [Header("Upgrade Hint Arrow")]
    public GameObject upgradeHintArrow;      // <-- kéo mũi tên vào đây
    public float arrowFloatDistance = 10f;   // khoảng dao động theo trục Y (UI)
    public float arrowFloatDuration = 0.8f;  // thời gian 1 nhịp lên/xuống

    public int currentIndex{get;private set;} = 0;
    private Data data;
    private string lastAnimParam = "";

    public AudioClip Button_Upgrate;

    private const int MAX_LEVEL = 20; // <= THÊM DÒNG NÀY

    public void Init()
    {
        // đảm bảo animator giữ state khi bị disable/enable (nếu version hỗ trợ)
        if (heroAnimator != null)
        {
#if UNITY_2021_3_OR_NEWER
            heroAnimator.keepAnimatorStateOnDisable = true;
#endif
        }

        data = SaveSystem.LoadData();

        InitDataHero(data.isIinitDataHero);
    }

    private void OnEnable()
    {
        if (allCharacters != null && allCharacters.Count > 0)
        {
            // delay 1 frame để chắc chắn Animator đã awake
            StartCoroutine(ApplyHeroAnimationNextFrame());
        }

        if (upgradeHintArrow != null && upgradeHintArrow.activeSelf)
        {
            StartArrowFloatTween();
        }
    }
    public void ReData() => this.data = SaveSystem.LoadData();
    private IEnumerator ApplyHeroAnimationNextFrame()
    {
        yield return null; // đợi 1 frame
        ApplyHeroAnimation(allCharacters[currentIndex], forcePlay: true);
    }


    private void OnDisable()
    {
        // Dọn tween của mũi tên
        if (upgradeHintArrow != null)
        {
            var rt = upgradeHintArrow.GetComponent<RectTransform>();
            if (rt != null) DOTween.Kill(rt);
        }
    }

    private void Start()
    {
        leftArrow.onClick.AddListener(() =>
        {
            ChangeHero(-1);
            SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_Button);
        });
        rightArrow.onClick.AddListener(() =>
        {
            ChangeHero(1);
            SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_Button);
        });
        upgradeButton.onClick.AddListener(OnClickUpgradeHero);

        ShowHero(currentIndex);
    }

    void ChangeHero(int dir)
    {
        currentIndex += dir;
        if (currentIndex < 0) currentIndex = allCharacters.Count - 1;
        if (currentIndex >= allCharacters.Count) currentIndex = 0;

        ShowHero(currentIndex);
    }
    void InitDataHero(bool isInit)
    {
        if (!isInit) return;
        foreach (var c in allCharacters)
        {
            if (c.typeButton == TypeButton.Unlook)
            {
                Data.CharacterData character = new Data.CharacterData(c.id, 1, c.damageDefaul, c.amorDefaul, c.hpDefaul);
                if (data.characterDatas.Contains(character)) continue;
                data.characterDatas.Add(character);
                SaveSystem.SaveData(data);
            }
        }

        data.isIinitDataHero = false;
        SaveSystem.SaveData(data);
    }
    public void ShowHero(int index)
    {
        var c = allCharacters[index];

        Data.CharacterData characterData = GetDataCharacterById(c.id);

        // Button state
        lookButton.gameObject.SetActive(false);
        unlockButton.gameObject.SetActive(false);
        buyGemButton.gameObject.SetActive(false);
        buyMoneyButton.gameObject.SetActive(false);

        if (characterData == null)
        {
            if (c.typeButton == TypeButton.Unlook)
            {
                Data.CharacterData character = new Data.CharacterData(c.id, 1, c.damageDefaul, c.amorDefaul, c.hpDefaul);
                data.characterDatas.Add(character);
                SaveSystem.SaveData(data);

                ShowHero(index);
            }
            else
            {
                switch (c.typeButton)
                {
                    case TypeButton.Look: lookButton.gameObject.SetActive(true); break;
                    case TypeButton.BuyGem: buyGemButton.gameObject.SetActive(true); break;
                    case TypeButton.BuyMoney: buyMoneyButton.gameObject.SetActive(true); break;
                }
            }
        }
        else
        {
            unlockButton.gameObject.SetActive(true);

            // ====== THÊM: Khóa nâng cấp khi đạt MAX_LEVEL ======
            if (characterData.level >= MAX_LEVEL)
            {
                // Gợi ý hiển thị: MAX bằng vàng chanh #FDFF2E cho rõ
                coinText.text = "<color=#FDFF2E>MAX</color>";
                potionText.text = "<color=#FDFF2E>MAX</color>";

                upgradeButton.interactable = false;
                if (upgradeHintArrow != null) upgradeHintArrow.SetActive(false);
            }
            else
            {
                int coin = GameUtils.GetUpgradeCost(characterData.level).coin;
                int potion = GameUtils.GetUpgradeCost(characterData.level).potion;

                if (data.coin >= coin)
                    coinText.text = $"<color=#00FF00>{data.coin}</color> / {coin}";
                else
                    coinText.text = $"<color=#FF0000>{data.coin}</color> / {coin}";

                if (data.tocken >= potion)
                    potionText.text = $"<color=#00FF00>{data.tocken}</color> / {potion}";
                else
                    potionText.text = $"<color=#FF0000>{data.tocken}</color> / {potion}";

                bool canUpgrade = (data.coin >= coin && data.tocken >= potion);
                upgradeButton.interactable = canUpgrade;
                if (upgradeHintArrow != null) upgradeHintArrow.SetActive(canUpgrade);
            }
        }
        // UI
        nameText.text = c.nameCharacter;
        roleIcon.sprite = roleSprites[(int)c.role];

        if (characterData != null)
        {
            attackText.text = characterData.attack.ToString("F0");
            defenseText.text = characterData.defense.ToString("F0");
            hpText.text = characterData.hp.ToString("F0");

            int power = Mathf.RoundToInt(characterData.attack + characterData.defense + characterData.hp);
            powerText.text = power.ToString();
        }
        else
        {
            attackText.text = c.damageDefaul.ToString("F0");
            defenseText.text = c.amorDefaul.ToString("F0");
            hpText.text = c.hpDefaul.ToString("F0");

            int power = Mathf.RoundToInt(c.damageDefaul + c.amorDefaul + c.hpDefaul);
            powerText.text = power.ToString();
        }

        desc1Text.text = c.descriptionCharacter_1;
        desc2Text.text = c.descriptionCharacter_2;
        desc3Text.text = c.descriptionCharacter_3;

        UpdateStar(c.countStar);

        // ----- Animator: set hero đúng ngay khi đổi -----
        ApplyHeroAnimation(c, forcePlay: true);
    }
    public void OnBuyLancer()
    {
        data = SaveSystem.LoadData();
        if(data.gem < 300) return;

         Data.CharacterData characterData = new Data.CharacterData(8, 1, 100, 35, 1400);
            data.characterDatas.Add(characterData);

            SaveSystem.SaveData(data);

        ShowHero(this.currentIndex);
    }
    private Data.CharacterData GetDataCharacterById(int id)
    {
        return data.characterDatas.Find(c => c.id == id);
    }
    private void StartArrowFloatTween()
    {
        var rt = upgradeHintArrow.GetComponent<RectTransform>();
        if (rt == null) return;

        // Bắt đầu từ vị trí hiện tại, dao động lên/xuống theo anchoredPosition.y
        float baseY = rt.anchoredPosition.y;
        rt.DOAnchorPosY(baseY + arrowFloatDistance, arrowFloatDuration)
          .SetEase(Ease.InOutSine)
          .SetLoops(-1, LoopType.Yoyo)
          .SetTarget(rt);
    }

    private void ApplyHeroAnimation(CharacterStatsTable c, bool forcePlay)
    {
        if (heroAnimator == null || c == null) return;

        // 1) Tắt param cũ (nếu bạn chỉ dùng duy nhất 1 bool đang bật)
        if (!string.IsNullOrEmpty(lastAnimParam))
            heroAnimator.SetBool(lastAnimParam, false);

        // 2) Hoặc tắt tất cả bool-type params để chắc chắn sạch sẽ:
        // (an toàn hơn nếu controller có nhiều state/param)
        foreach (var p in heroAnimator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool)
                heroAnimator.SetBool(p.name, false);
        }

        // 3) Bật param trùng tên nhân vật
        string animParam = c.nameCharacter;
        heroAnimator.SetBool(animParam, true);
        lastAnimParam = animParam;

        // 4) Ép phát lại state tương ứng khi mở/đổi (tránh rơi vào default)
        if (forcePlay)
        {
            // Nếu state trong Animator có tên TRÙNG với tên param/nhân vật:
            // Dùng CrossFade để bảo đảm vào đúng clip, tránh state mặc định.
            heroAnimator.CrossFade(animParam, 0f, 0, 0f);
        }

        // Cập nhật ngay frame này để tránh nháy state cũ
        heroAnimator.Update(0f);
    }

    private void UpdateStar(int count)
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].SetActive(i < count);
        }
    }

    void OnClickUpgradeHero()
    {
        var c = allCharacters[currentIndex];
        Data.CharacterData characterData = GetDataCharacterById(c.id);
        if (characterData == null) return;

        // ====== THÊM: Chặn nâng cấp nếu đã MAX ======
        if (characterData.level >= MAX_LEVEL)
            return;

        // Lấy chi phí nâng cấp theo level hiện tại
        var cost = GameUtils.GetUpgradeCost(characterData.level);
        int coinCost = cost.coin;
        int potionCost = cost.potion;

        // Kiểm tra đủ tài nguyên
        if (data.coin < coinCost || data.tocken < potionCost)
        {
            return;
        }

        // Trừ tài nguyên
        UIManager.Instance.UpdateCoin(-coinCost, TypeCoin.Coin, this.data);
        UIManager.Instance.UpdateCoin(-potionCost, TypeCoin.Potion, this.data);

        // Cập nhật level
        characterData.level++;
        if (characterData.level > MAX_LEVEL) characterData.level = MAX_LEVEL; // an toàn

        // ==== CÔNG THỨC TĂNG CHỈ SỐ (giữ nguyên) ====
        Stats stats = new Stats(c.damageDefaul, c.hpDefaul, c.amorDefaul);
        Stats stats1 = GameUtils.GetStatsAfterUpgrade(stats, characterData.level);

        characterData.attack = stats1.baseAttack;
        characterData.defense = stats1.baseDefense;
        characterData.hp = stats1.baseHP;

        SaveSystem.SaveData(data);

        Debug.Log($"Nâng cấp {c.nameCharacter} lên level {characterData.level}!");

        ShowHero(currentIndex);

        SimpleAudio.Instance.PlaySFX(Button_Upgrate);
    }
}

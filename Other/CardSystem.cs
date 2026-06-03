using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine.UI;
using Random = UnityEngine.Random;

public enum CardEffectType
{
    DamageUp,
    DefenseUp,
    HPUp,
    Lifesteal,
    DamageReduction,
    GoldPerKill,
    GoldAfterWave,
    AddUnit
}

[Serializable]
public class CardProgress
{
    public int dmgLvl, defLvl, hpLvl, lifestealLvl, reduceLvl, goldKillLvl, goldWaveLvl, addUnitLvl;
}

public struct ChosenCard
{
    public CardEffectType type;
    public int price;
    public string title;
    public string desc;
    public int gemCount;
}

public class CardSystem : MonoBehaviour, IInitializable
{
    public static CardSystem Instance { get; private set; }

    [Header("UI Slots")]
    public Card_UI[] slots;

    [Header("Controller (hàm event đã có)")]
    public CardSystemController controller;
    public GameObject blockRay;

    [Header("Nút xác nhận")]
    public Button confirmButton;
    public TextMeshProUGUI confirmText;    // "Mua (80)" hoặc "Bỏ qua"

    [Header("Confirm Button Anim (DOTween, không CanvasGroup)")]
    public RectTransform confirmRect;      // kéo chính GameObject chứa Button
    public float btnEnterOffsetY = -80f;   // trượt lên từ dưới
    public float btnExitOffsetY  = -80f;   // trượt xuống để ẩn
    public float btnEnterDur     = 0.25f;
    public float btnExitDur      = 0.20f;
    public Ease  btnEnterEase    = Ease.OutBack;
    public Ease  btnExitEase     = Ease.InBack;
    public Vector3 btnStartScale = new Vector3(0.7f, 0.7f, 0.7f);
    private Vector2 _btnBasePos;
    private Tween _btnTween;

    [Header("Số thẻ mỗi lần roll")]
    public int cardsPerRoll = 5;

    [Header("Giới hạn & %/level")]
    public int maxLevelPerk = 5;

    private float priceGrowth = 2f;
    private int basePrice_Damage = 30;
    private int basePrice_Defense = 30;
    private int basePrice_HP = 30;
    private int basePrice_Lifesteal = 40;
    private int basePrice_DamageReduction = 40;
    private int basePrice_GoldPerKill = 40;
    private int basePrice_GoldAfterWave = 40;
    private int basePrice_AddUnit = 40;

    [Header("Stagger")]
    public float showStagger = 0.18f;
    public float hideStagger = 0.10f;

    public CardProgress Prog { get; private set; } = new CardProgress();
    public event Action OnBuffsChanged;

    [Header("Sound")]
    [SerializeField] private AudioClip Sound_ShowCard;

    [Header("Xác suất xuất hiện (Trọng số) 0 = tắt")]
    [Min(0)] public int w_DamageUp        = 1;
    [Min(0)] public int w_DefenseUp       = 1;
    [Min(0)] public int w_HPUp            = 1;
    [Min(0)] public int w_Lifesteal       = 1;
    [Min(0)] public int w_DamageReduction = 1;
    [Min(0)] public int w_GoldPerKill     = 1;
    [Min(0)] public int w_GoldAfterWave   = 1;
    [Min(0)] public int w_AddUnit         = 1;

    // ====== Multi-select state ======
    private readonly HashSet<Card_UI> selected = new HashSet<Card_UI>();
    private int selectedSum = 0;

    public void Init()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (confirmButton != null)
        {
            if (confirmRect == null) confirmRect = confirmButton.GetComponent<RectTransform>();
            if (confirmRect != null) _btnBasePos = confirmRect.anchoredPosition;

            // button ban đầu tắt
            confirmButton.gameObject.SetActive(false);

            confirmButton.onClick.RemoveAllListeners();
            confirmButton.onClick.AddListener(() =>
            {
                if (!confirmButton.interactable) return;

                // 1) Ẩn nút bằng tween (không CanvasGroup)
                HideConfirmButton(null);

                // 2) Đồng thời chạy action xác nhận (apply/hide cards)
                ConfirmSelection();
            });
        }
    }

    // ========== Roll & Hiển thị ==========
    public void RollAndShow()
    {
        StartCoroutine(RollAndShowRoutine());
        if (blockRay) blockRay.gameObject.SetActive(true);
        if (Sound_ShowCard) SimpleAudio.Instance.PlaySFX(Sound_ShowCard);
    }

    private IEnumerator RollAndShowRoutine()
    {
        ClearSelection(true); // reset mọi chọn trước đó + UI confirm

        // Bật đúng số slot
        for (int i = 0; i < slots.Length; i++)
            if (slots[i]) slots[i].gameObject.SetActive(i < cardsPerRoll);

        // Random danh sách card (có trọng số)
        var pool = BuildAvailablePool();
        var chosen = new List<ChosenCard>(cardsPerRoll);

        for (int i = 0; i < cardsPerRoll; i++)
        {
            var type = PickEffectWeighted(pool, chosen);
            int level = GetCurrentLevel(type);
            int price = CalcPrice(type, level);
            var (title, desc, gems) = BuildTexts(type, level);

            chosen.Add(new ChosenCard
            {
                type = type,
                price = price,
                title = title,
                desc = desc,
                gemCount = gems
            });
        }

        // Bind UI
        for (int i = 0; i < chosen.Count; i++)
        {
            var c = chosen[i];
            var slot = slots[i];

            slot.UpdateUI(c.title, c.price, c.desc, null);  // onBuy không dùng nữa
            slot.BindData(c.type, c.price);
            slot.UpdateGem(c.gemCount);
            slot.SetupSelectMode(TryToggleSelect);          // <-- bật chế độ multi-select
            slot.PrepareForShow();                          // đặt scale/alpha ban đầu
        }

        // Scale-in theo stagger
        float d = 0f;
        for (int i = 0; i < chosen.Count; i++)
        {
            slots[i].PlayEnterScale(d);
            d += showStagger;
        }

        // Show confirm button sau khi card đã bật
        int count = chosen.Count;
        float firstEnter = (slots != null && slots.Length > 0) ? (slots[0]?.enterDuration ?? 0f) : 0f;
        float btnDelay = Mathf.Max(0f, (count - 1) * showStagger + firstEnter * 0.6f);
        ShowConfirmButton(btnDelay);

        yield break;
    }

    // ========== Ẩn tất cả ==========
    public void HideAllCardsAnimated(Action onAllHidden = null)
    {
        // Ẩn nút confirm nếu đang hiện
        HideConfirmButton(null);

        int total = 0, done = 0;
        for (int i = 0; i < cardsPerRoll && i < slots.Length; i++)
            if (slots[i] && slots[i].gameObject.activeSelf) total++;

        if (total == 0)
        {
            onAllHidden?.Invoke();
            if (blockRay) blockRay.gameObject.SetActive(false);
            return;
        }

        float d = 0f;
        for (int i = 0; i < cardsPerRoll && i < slots.Length; i++)
        {
            var s = slots[i];
            if (!s || !s.gameObject.activeSelf) continue;

            s.PlayExitScale(d, () =>
            {
                if (s) s.gameObject.SetActive(false);
                if (++done >= total)
                {
                    onAllHidden?.Invoke();
                    if (blockRay) blockRay.gameObject.SetActive(false);
                }
            });
            d += hideStagger;
        }
    }

    // ========== Multi-select: Try toggle ==========
    // wantSelected = true -> muốn chọn thêm; false -> bỏ chọn
    private bool TryToggleSelect(Card_UI slot, bool wantSelected)
    {
        if (slot == null) return false;

        if (wantSelected)
        {
            int projected = selectedSum + slot.Price;
            if (projected > GoldManager.Instance.CurrentGold)
            {
                // Không đủ "ngân sách giả định" -> từ chối
                return false;
            }
            if (selected.Add(slot))
                selectedSum += slot.Price;
        }
        else
        {
            if (selected.Remove(slot))
                selectedSum -= slot.Price;
        }

        UpdateConfirmUI();
        return true;
    }

    private void UpdateConfirmUI()
    {
        if (confirmText == null) return;

        if (selectedSum > 0)
            confirmText.text = selectedSum.ToString();
        else
            confirmText.text = "Bỏ qua";
    }

    private void ClearSelection(bool updateUi)
    {
        selected.Clear();
        selectedSum = 0;
        if (updateUi) UpdateConfirmUI();

        // tắt focus ở tất cả slot đang bật
        for (int i = 0; i < cardsPerRoll && i < slots.Length; i++)
        {
            var s = slots[i];
            if (s != null && s.gameObject.activeSelf) s.SetSelected(false);
        }
    }

    // ========== Xác nhận mua ==========
    private void ConfirmSelection()
    {
        if (selected.Count == 0)
        {
            // Không chọn gì -> chỉ ẩn card
            HideAllCardsAnimated();
            GameManager.Instance.OnShowButtonPlaying();
            return;
        }

        // Trừ vàng một lần (phòng trường hợp vàng thay đổi giữa lúc chọn và lúc bấm)
        if (!GoldManager.Instance.SpendGold(selectedSum))
        {
            // Không đủ thật sự -> rung tất cả card đã chọn để báo lỗi
            foreach (var s in selected) s.DenyFeedback();
            return;
        }

        // Apply effects theo từng card đã chọn
        foreach (var s in selected)
        {
            ApplyPurchase(s.Type);
        }

        OnBuffsChanged?.Invoke();
        SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);

        // Ẩn toàn bộ card sau khi mua
        HideAllCardsAnimated();
        GameManager.Instance.OnShowButtonPlaying();

        // Reset lựa chọn cho lần sau
        ClearSelection(true);
    }

    // ========== Tween show/hide cho confirm button ==========
    private void ShowConfirmButton(float delay = 0f)
    {
        if (confirmButton == null || confirmRect == null) return;

        confirmButton.gameObject.SetActive(true);
        confirmButton.interactable = false;

        confirmRect.DOKill(true);
        confirmRect.localScale = btnStartScale;
        confirmRect.anchoredPosition = _btnBasePos + Vector2.up * btnEnterOffsetY;

        DOVirtual.DelayedCall(delay, () =>
        {
            _btnTween = DOTween.Sequence().SetUpdate(true).SetRecyclable(true)
                .Join(confirmRect.DOScale(1f, btnEnterDur).SetEase(btnEnterEase))
                .Join(confirmRect.DOAnchorPos(_btnBasePos, btnEnterDur).SetEase(btnEnterEase))
                .OnComplete(() => confirmButton.interactable = true);
        }, true);
    }

    private void HideConfirmButton(Action onHidden)
    {
        if (confirmButton == null || confirmRect == null)
        {
            onHidden?.Invoke();
            return;
        }

        if (!confirmButton.gameObject.activeSelf)
        {
            onHidden?.Invoke();
            return;
        }

        confirmButton.interactable = false;
        confirmRect.DOKill(true);

        _btnTween = DOTween.Sequence().SetUpdate(true).SetRecyclable(true)
            .Join(confirmRect.DOScale(btnStartScale, btnExitDur).SetEase(btnExitEase))
            .Join(confirmRect.DOAnchorPos(_btnBasePos + Vector2.up * btnExitOffsetY, btnExitDur).SetEase(btnExitEase))
            .OnComplete(() =>
            {
                confirmButton.gameObject.SetActive(false);
                onHidden?.Invoke();
            });
    }

    // ========== Mua từng effect ==========
    private bool ApplyPurchase(CardEffectType type)
    {
        switch (type)
        {
            case CardEffectType.DamageUp:
                if (Prog.dmgLvl >= maxLevelPerk) return false;
                Prog.dmgLvl++; controller?.AddScaleDamageAllUnit(); break;

            case CardEffectType.DefenseUp:
                if (Prog.defLvl >= maxLevelPerk) return false;
                Prog.defLvl++; controller?.AddScaleDefAllUnit(); break;

            case CardEffectType.HPUp:
                if (Prog.hpLvl >= maxLevelPerk) return false;
                Prog.hpLvl++; controller?.AddScaleHpAllUnit(); break;

            case CardEffectType.Lifesteal:
                if (Prog.lifestealLvl >= maxLevelPerk) return false;
                Prog.lifestealLvl++; controller?.OnHeal(); break;

            case CardEffectType.DamageReduction:
                if (Prog.reduceLvl >= maxLevelPerk) return false;
                Prog.reduceLvl++; controller?.OnReduceDamage(); break;

            case CardEffectType.GoldPerKill:
                if (Prog.goldKillLvl >= maxLevelPerk) return false;
                Prog.goldKillLvl++; controller?.OnGoldRewardKill(); break;

            case CardEffectType.GoldAfterWave:
                if (Prog.goldWaveLvl >= maxLevelPerk) return false;
                Prog.goldWaveLvl++; controller?.OnGoldRewardWave(); break;

            case CardEffectType.AddUnit:
                if (Prog.addUnitLvl >= maxLevelPerk) return false;
                Prog.addUnitLvl++; controller?.OnAddUnit(); break;
        }
        return true;
    }

    // ========== Text/Price/Random ==========
    private (string title, string desc, int gems) BuildTexts(CardEffectType t, int level)
    {
        string lvStr = $"(Lv {level}/{maxLevelPerk})";
        switch (t)
        {
            case CardEffectType.DamageUp:
            {
                return ("Tăng Damage", $"Tăng +{CardSystemController.Instance.scaleDamageUnit * 100 + 5}% Damage toàn đội", level);
            }
            case CardEffectType.DefenseUp:
            {
                return ("Tăng Giáp", $"Tăng +{CardSystemController.Instance.scaleDefUnit * 100 + 5}% Giáp toàn đội", level);
            }
            case CardEffectType.HPUp:
            {
                return ("Tăng Máu", $"Tăng +{CardSystemController.Instance.scaleHpUnit * 100 + 5}% Máu toàn đội", level);
            }
            case CardEffectType.Lifesteal:
            {
                return ("Hút Máu", $"Tăng +{CardSystemController.Instance.takeHeal * 100 + 5}% hút máu cho toàn đội", level);
            }
            case CardEffectType.DamageReduction:
            {
                return ("Miễn Thương", $"Tăng +{CardSystemController.Instance.reducaDamage * 100 + 5}% miễn thương cho toàn đội", level);
            }
            case CardEffectType.GoldPerKill:
            {
                return ("Vàng Khi Giết Quái", $"+{PlayerProgress.Instance.goldReward * 2} vàng khi giết được một quái vật", level);
            }
            case CardEffectType.GoldAfterWave:
            {
                return ("Vàng Sau Wave", $"+{PlayerProgress.Instance.goldRewardWave + 15} vàng sau mỗi wave.", level);
            }
            case CardEffectType.AddUnit:
            {
                return ("Mở Rộng Đội", $"+1 số lượng tướng trên bàn cờ", level);
            }
        }
        return ("Card", "", level);
    }

    private int CalcPrice(CardEffectType type, int currentLevel)
    {
        int basePrice = type switch
        {
            CardEffectType.DamageUp        => basePrice_Damage,
            CardEffectType.DefenseUp       => basePrice_Defense,
            CardEffectType.HPUp            => basePrice_HP,
            CardEffectType.Lifesteal       => basePrice_Lifesteal,
            CardEffectType.DamageReduction => basePrice_DamageReduction,
            CardEffectType.GoldPerKill     => basePrice_GoldPerKill,
            CardEffectType.GoldAfterWave   => basePrice_GoldAfterWave,
            CardEffectType.AddUnit         => basePrice_AddUnit,
            _ => 100
        };
        float f = basePrice * Mathf.Pow(priceGrowth, currentLevel);
        return Mathf.Max(1, Mathf.RoundToInt(f));
    }

    private List<CardEffectType> BuildAvailablePool()
    {
        var pool = new List<CardEffectType>(8);
        if (Prog.dmgLvl       < maxLevelPerk) pool.Add(CardEffectType.DamageUp);
        if (Prog.defLvl       < maxLevelPerk) pool.Add(CardEffectType.DefenseUp);
        if (Prog.hpLvl        < maxLevelPerk) pool.Add(CardEffectType.HPUp);
        if (Prog.lifestealLvl < maxLevelPerk) pool.Add(CardEffectType.Lifesteal);
        if (Prog.reduceLvl    < maxLevelPerk) pool.Add(CardEffectType.DamageReduction);
        if (Prog.goldKillLvl  < maxLevelPerk) pool.Add(CardEffectType.GoldPerKill);
        if (Prog.goldWaveLvl  < maxLevelPerk) pool.Add(CardEffectType.GoldAfterWave);
        if (Prog.addUnitLvl   < maxLevelPerk) pool.Add(CardEffectType.AddUnit);
        if (pool.Count == 0) pool.Add(CardEffectType.GoldAfterWave);
        return pool;
    }

    private CardEffectType PickEffectWeighted(List<CardEffectType> pool, List<ChosenCard> already)
    {
        var candidates = new List<CardEffectType>(pool);
        foreach (var c in already) candidates.Remove(c.type);
        if (candidates.Count == 0) candidates = pool;

        int totalW = 0;
        for (int i = 0; i < candidates.Count; i++)
            totalW += Mathf.Max(0, GetWeight(candidates[i]));

        if (totalW <= 0)
            return candidates[Random.Range(0, candidates.Count)];

        int r = Random.Range(1, totalW + 1);
        for (int i = 0; i < candidates.Count; i++)
        {
            int w = Mathf.Max(0, GetWeight(candidates[i]));
            if (w <= 0) continue;
            r -= w;
            if (r <= 0) return candidates[i];
        }
        return candidates[candidates.Count - 1];
    }

    private int GetWeight(CardEffectType t)
    {
        return t switch
        {
            CardEffectType.DamageUp        => w_DamageUp,
            CardEffectType.DefenseUp       => w_DefenseUp,
            CardEffectType.HPUp            => w_HPUp,
            CardEffectType.Lifesteal       => w_Lifesteal,
            CardEffectType.DamageReduction => w_DamageReduction,
            CardEffectType.GoldPerKill     => w_GoldPerKill,
            CardEffectType.GoldAfterWave   => w_GoldAfterWave,
            CardEffectType.AddUnit         => w_AddUnit,
            _ => 1
        };
    }

    private int GetCurrentLevel(CardEffectType t)
    {
        return t switch
        {
            CardEffectType.DamageUp        => Prog.dmgLvl,
            CardEffectType.DefenseUp       => Prog.defLvl,
            CardEffectType.HPUp            => Prog.hpLvl,
            CardEffectType.Lifesteal       => Prog.lifestealLvl,
            CardEffectType.DamageReduction => Prog.reduceLvl,
            CardEffectType.GoldPerKill     => Prog.goldKillLvl,
            CardEffectType.GoldAfterWave   => Prog.goldWaveLvl,
            CardEffectType.AddUnit         => Prog.addUnitLvl,
            _ => 0
        };
    }
}

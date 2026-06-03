using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class PlayerProgress : Singleton<PlayerProgress>
{
    [HideInInspector] public int unit { get; private set; } = 1;
    [HideInInspector] public int goldReward { get; private set; } = 2;
    [HideInInspector] public int goldRewardWave { get; private set; } = 30;

    [Header("UI - EXP & Level")]
    public Slider expSlider;
    public TextMeshProUGUI expText;               // currentExp/required
    public TextMeshProUGUI levelText;

    [Header("Coin animation")]
    public RectTransform CoinAnimaiton;
    public CanvasGroup canvasGroupCoinAnimaiton;

    // ngay dưới phần [Header("Coin animation")]
    [Header("Hero animation")]
    public RectTransform HeroAnimaiton;                 // gán trong Inspector
    public CanvasGroup canvasGroupHeroAnimaiton;        // gán trong Inspector
    [Range(0f, 2f)] public float heroDelay = 0.4f;      // delay 0.4s rồi mới show hero

    // ... giữ biến coinSeq như cũ, thêm:
    private Sequence heroDelaySeq;
    private Sequence heroSeq;

    public AudioClip Sound_LevelUP;
    private int exCurrent = 0;
    private int levelCurrent = 1;
    private int maxEx = 3;

    [Header("UI - Units")]
    public TextMeshProUGUI currentUnitsText;

    [Header("Units Text Animation")]
    [Tooltip("Thời gian fade-in khi gọi ShowTextUnits")]
    public float unitsFadeInDuration = 0.25f;
    [Tooltip("Alpha thấp nhất khi loop mờ↔đậm (0..1)")]
    [Range(0f, 1f)] public float unitsLoopMinAlpha = 0.35f;
    [Tooltip("Thời gian 1 pha fade trong loop")]
    public float unitsLoopDuration = 0.8f;

    [Header("EXP Anim")]
    [Tooltip("Thời gian tween slider khi cộng exp bình thường")]
    public float expTweenDuration = 0.3f;
    [Tooltip("Thời gian đẩy slider tới max khi lên level")]
    public float expToMaxDuration = 0.25f;
    [Tooltip("Scale đỉnh cho expText khi pop")]
    public float expPopScale = 1.2f;
    [Tooltip("Scale đỉnh cho levelText khi pop (khi lên level)")]
    public float levelPopScale = 1.25f;
    [Tooltip("Thời gian scale lên")]
    public float popUpDuration = 0.09f;
    [Tooltip("Thời gian thu nhỏ lại")]
    public float popDownDuration = 0.12f;

    private Tween unitsLoopTween;  

    protected override void Awake()
    {
        base.Awake();

        expText.text = $"{0} / {maxEx}";

        EnsureUnitsCanvasGroup();      // đảm bảo có CanvasGroup
        if (unitsCG != null)
        {
            unitsCG.alpha = 0f;
            if (currentUnitsText) currentUnitsText.gameObject.SetActive(false);
        }
    }

    void Start()
    {
        expSlider.maxValue = maxEx;
        expSlider.value = 0;
        if (levelText) levelText.text = levelCurrent.ToString();
    }

    // ========= Nâng cấp chỉ số =========
    public void UpgrateUnits()
    {
        unit++;
        OnUpdateTextunit();
    }
    public void UpgrateGoldReward()     { goldReward *= 2; }
    public void UpgrateGoldRewardWave() { goldRewardWave += 15; }

    // ========= Units UI & Animation =========
    public CanvasGroup unitsCG;
    private Sequence unitsSeq;  // sequence điều khiển fade-in + loop

    private void EnsureUnitsCanvasGroup()
    {
        if (!currentUnitsText) return;
        if (!unitsCG)
        {
            unitsCG = currentUnitsText.GetComponent<CanvasGroup>();
            if (!unitsCG) unitsCG = currentUnitsText.gameObject.AddComponent<CanvasGroup>();
        }
    }

    /// <summary>
    /// Hiển thị Units text: fade-in -> loop mờ↔đậm (mượt, không tắt hẳn).
    /// </summary>
public void ShowTextUnits()
    {
        if (!currentUnitsText) return;
        EnsureUnitsCanvasGroup();

        currentUnitsText.text = $"{CharacterManager.Instance.GetCountCharacter()}/{unit}";
        currentUnitsText.gameObject.SetActive(true);

        // Kill sạch mọi tween cũ
        unitsSeq?.Kill();
        unitsLoopTween?.Kill();
        DOTween.Kill(unitsCG); // (tùy chọn) kill mọi tween target = unitsCG

        unitsCG.alpha = 0f;

        // 1) Fade-in HỮU HẠN trong Sequence
        unitsSeq = DOTween.Sequence();
        unitsSeq.Append(unitsCG.DOFade(1f, unitsFadeInDuration).SetEase(Ease.OutQuad))
                .OnComplete(StartUnitsPulse); // 2) Sau khi vào xong mới chạy loop
    }

    private void StartUnitsPulse()
    {
        float safeMin = Mathf.Clamp(unitsLoopMinAlpha, 0.05f, 1f);

        // Tween lặp vô hạn chạy ĐỘC LẬP (không nằm trong Sequence)
        unitsLoopTween = unitsCG
            .DOFade(safeMin, unitsLoopDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true) // dùng unscaled nếu lúc load bạn để timeScale=0
            .SetLink(unitsCG.gameObject, LinkBehaviour.KillOnDestroy); // auto kill khi object bị destroy
    }

    public void OnUpdateTextunit()
    {
        if (currentUnitsText)
        {
            CharacterManager.Instance.CleanListCharacter();
            currentUnitsText.text = $"{CharacterManager.Instance.GetCountCharacter()}/{unit}";
        }
    }
    /// <summary>
    /// Tắt loop và ẩn text Units bằng fade-out chuẩn.
    /// </summary>
public void HideUnitsText(float fadeOutDuration = 0.25f)
    {
        if (!currentUnitsText) return;
        EnsureUnitsCanvasGroup();
        if (!unitsCG) return;

        // Kill mọi tween đang chạy liên quan
        unitsLoopTween?.Kill();     // quan trọng: dừng tween lặp vô hạn
        unitsLoopTween = null;

        unitsSeq?.Kill();
        DOTween.Kill(unitsCG);      // kill mọi tween target = unitsCG

        // Nếu đã ẩn/alpha=0 thì thoát sớm
        if (!currentUnitsText.gameObject.activeInHierarchy || unitsCG.alpha <= 0.001f)
        {
            currentUnitsText.gameObject.SetActive(false);
            return;
        }

        // Tránh chặn input khi đang fade out
        unitsCG.blocksRaycasts = false;
        unitsCG.interactable   = false;

        // Fade out hữu hạn, có fallback OnKill (phòng đổi scene/Destroy giữa chừng)
        unitsSeq = DOTween.Sequence();
        unitsSeq.Append(
            unitsCG.DOFade(0f, Mathf.Max(0f, fadeOutDuration))
                   .SetEase(Ease.OutQuad)
                   .SetUpdate(true) // unscaled time để không bị kẹt khi timeScale=0
        )
        .OnComplete(() =>
        {
            if (currentUnitsText) currentUnitsText.gameObject.SetActive(false);
        })
        .OnKill(() =>
        {
            if (currentUnitsText) currentUnitsText.gameObject.SetActive(false);
        })
        .SetLink(unitsCG.gameObject, LinkBehaviour.KillOnDestroy); // auto-kill nếu object bị Destroy
    }

    // ========= EXP / Level & Animation =========
    public void OnRewardCompalte()
    {
        exCurrent++;

        // Pop expText mỗi lần nhận thưởng
        PopTMP(expText, expPopScale);

        if (exCurrent >= maxEx)
        {
            var s = DOTween.Sequence();
            s.Append(expSlider.DOValue(maxEx, expToMaxDuration).SetEase(Ease.OutCubic));
            s.AppendCallback(() =>
            {
                exCurrent = 0;
                levelCurrent++;
                if (levelText) levelText.text = levelCurrent.ToString();

                // Pop levelText khi lên level
                PopTMP(levelText, levelPopScale);

                GoldManager.Instance.AddGold(100);

                // 1) Coin như cũ
                ShowAnimationCoin();

                UpgrateUnits();

                maxEx = maxEx * 2;
                expSlider.maxValue = maxEx;

                expSlider.value = 0;
                expText.text = $"{exCurrent} / {maxEx}";
            });

            SimpleAudio.Instance.PlaySFX(this.Sound_LevelUP);
        }
        else
        {
            expSlider.DOValue(exCurrent, expTweenDuration).SetEase(Ease.OutCubic);
            expText.text = $"{exCurrent} / {maxEx}";
        }
    }

    // ========= Pop helper =========
    private Tween popTweenExp;
    private Tween popTweenLevel;

    private void PopTMP(TextMeshProUGUI tmp, float peakScale)
    {
        if (!tmp) return;
        var rt = tmp.rectTransform;
        if (!rt) return;

        float targetScale = Mathf.Max(peakScale, 1.18f);

        if (tmp == expText && popTweenExp != null && popTweenExp.IsActive()) popTweenExp.Kill();
        if (tmp == levelText && popTweenLevel != null && popTweenLevel.IsActive()) popTweenLevel.Kill();

        rt.localScale = Vector3.one;

        var seq = DOTween.Sequence();
        seq.Append(rt.DOScale(targetScale, popUpDuration).SetEase(Ease.OutBack, 2.2f))
           .Append(rt.DOScale(1f, popDownDuration).SetEase(Ease.InOutSine));

        if (tmp == expText)  popTweenExp  = seq;
        if (tmp == levelText) popTweenLevel = seq;
    }

    // ========= Generic fly-up & fade helper (NEW) =========
    [Header("FlyUp/Fade Settings (Coin/Hero)")]
    public float flyY = 80f;
    public float fadeInDur = 0.2f;
    public float moveDur = 0.8f;
    public float holdDur = 0.3f;
    public float fadeOutDur = 0.4f;
    public float endScale = 0.7f;
    public Ease flyEase = Ease.OutQuad;

    private Sequence PlayFlyUpFade(RectTransform rt, CanvasGroup cg, float extraDelay = 0f)
    {
        if (!rt || !cg) return null;

        // Kill tweens cũ gắn vào rt/cg để tránh đè
        rt.DOKill();
        cg.DOKill();

        // Reset trạng thái ban đầu
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
        cg.alpha = 0f;
        rt.gameObject.SetActive(true);

        // Build sequence
        var seq = DOTween.Sequence();
        if (extraDelay > 0f) seq.AppendInterval(extraDelay);

        seq.Join(cg.DOFade(1f, fadeInDur));
        seq.Join(rt.DOLocalMoveY(flyY, moveDur).SetEase(flyEase));
        seq.Join(rt.DOScale(endScale, moveDur).SetEase(flyEase));
        seq.AppendInterval(holdDur);
        seq.Append(cg.DOFade(0f, fadeOutDur));
        seq.OnComplete(() => { if (rt) rt.gameObject.SetActive(false); });

        return seq;
    }

    // ========= Coin animation (refactor dùng helper) =========
    private Sequence coinSeq;

    private void ShowAnimationCoin()
    {
        // Kill các seq cũ liên quan
        if (coinSeq != null && coinSeq.IsActive()) coinSeq.Kill();
        if (heroDelaySeq != null && heroDelaySeq.IsActive()) heroDelaySeq.Kill();
        if (heroSeq != null && heroSeq.IsActive()) heroSeq.Kill();

        // Bảo vệ thiếu tham chiếu
        if (!CoinAnimaiton || !canvasGroupCoinAnimaiton) return;

        // 1) Coin: bay lên + mờ dần như cũ (dùng helper PlayFlyUpFade bạn đã có)
        coinSeq = PlayFlyUpFade(CoinAnimaiton, canvasGroupCoinAnimaiton, 0f);

        // 2) Sau heroDelay giây, mới show Hero
        if (HeroAnimaiton && canvasGroupHeroAnimaiton)
        {
            heroDelaySeq = DOTween.Sequence()
                .AppendInterval(heroDelay)
                .AppendCallback(() =>
                {
                    // chạy hero animation (bay lên + mờ dần)
                    heroSeq = PlayFlyUpFade(HeroAnimaiton, canvasGroupHeroAnimaiton, 0f);
                });
        }
    }

    private void OnDisable()
    {
        coinSeq?.Kill();
        heroDelaySeq?.Kill();
        heroSeq?.Kill();

        unitsSeq?.Kill();
        DOTween.Kill(unitsCG);
        popTweenExp?.Kill();
        popTweenLevel?.Kill();
    }
}

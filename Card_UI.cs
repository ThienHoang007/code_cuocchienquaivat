using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using DG.Tweening;

[RequireComponent(typeof(RectTransform))]
public class Card_UI : MonoBehaviour
{
    [Header("Refs")]
    public TextMeshProUGUI text_title;
    public TextMeshProUGUI text_coin;
    public TextMeshProUGUI text_description;
    public Button btn_card;

    [Header("Gem level bulbs")]
    public GameObject[] gems = new GameObject[5];

    [Header("Focus border (bật khi được chọn)")]
    public GameObject focusBorder;

    [Header("Tween")]
    public CanvasGroup canvasGroup;           // sẽ tự add nếu trống
    [Tooltip("Thời gian scale khi hiện")]
    public float enterDuration = 0.35f;
    [Tooltip("Thời gian scale khi ẩn")]
    public float exitDuration  = 0.25f;
    [Tooltip("Scale bắt đầu khi hiện")]
    public float startScale    = 0.6f;
    [Tooltip("Scale khi ẩn")]
    public float hideScale     = 0.6f;
    [Tooltip("Ease khi hiện")]
    public Ease  enterEase     = Ease.OutBack;
    [Tooltip("Ease khi ẩn")]
    public Ease  exitEase      = Ease.InBack;

    [Header("Press feedback")]
    public float pressDownScale = 0.92f;
    public float pressTime      = 0.08f;

    [SerializeField] private RectTransform _rect;
    private bool _interactable = true;

    // --- Multi-select data/state ---
    public CardEffectType Type { get; private set; }
    public int Price { get; private set; }
    public bool IsSelected { get; private set; }

    // muốn chọn hay bỏ chọn -> bool wantSelected
    private Func<Card_UI, bool, bool> _tryToggleSelect;

    void Awake()
    {
        if (_rect == null) _rect = GetComponent<RectTransform>();
        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        if (focusBorder) focusBorder.SetActive(false);
    }

    void OnDisable()
    {
        // bảo đảm không để tween lơ lửng khi tắt
        _rect.DOKill(true);
        canvasGroup.DOKill(true);
        _rect.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
        SetSelected(false);
    }

    // ---------- UI binding ----------
    // Giữ nguyên chữ ký cũ để không phá code cũ (onBuy giờ không dùng)
    public void UpdateUI(string title, int price, string desc, Func<bool> onBuy)
    {
        text_title.text = title;
        text_coin.text = price.ToString();
        text_description.text = desc;

        // Lấy vàng hiện tại (đổi tên thuộc tính cho khớp với GoldManager của bạn)
        int currentGold = GoldManager.Instance.CurrentGold;

        // Màu theo yêu cầu trước đây (giữ nguyên logic bạn đang dùng)
        Color32 canNotAfford = new Color32(0xFD, 0xFF, 0x2E, 0xFF); // #FDFF2E
        Color32 afford       = new Color32(0xFF, 0x00, 0x00, 0xFF); // đỏ
        text_coin.color = (price < currentGold) ? canNotAfford : afford;
    }

    public void BindData(CardEffectType type, int price)
    {
        Type = type;
        Price = price;
        SetSelected(false);
    }

    public void SetupSelectMode(Func<Card_UI, bool, bool> tryToggleSelect)
    {
        _tryToggleSelect = tryToggleSelect;
        InitEventBtn_SelectToggle();
    }

    public void UpdateGem(int count)
    {
        for (int i = 0; i < gems.Length; i++)
            if (gems[i]) gems[i].SetActive(i < count);
    }

    private void InitEventBtn_SelectToggle()
    {
        btn_card.onClick.RemoveAllListeners();
        btn_card.onClick.AddListener(() =>
        {
            if (!_interactable) return;

            // press feedback (unscaled)
            _rect.DOKill(true);
            DOTween.Sequence().SetUpdate(true).SetRecyclable(true)
                .Append(_rect.DOScale(pressDownScale, pressTime))
                .Append(_rect.DOScale(1f, pressTime))
                .OnComplete(() =>
                {
                    bool wantSelected = !IsSelected;

                    // hỏi CardSystem xem có cho phép toggle không (kiểm tra "giả vờ trừ trước")
                    bool ok = _tryToggleSelect == null ? true : _tryToggleSelect(this, wantSelected);
                    if (!ok)
                    {
                        DenyFeedback();
                        return;
                    }

                    SetSelected(wantSelected);
                });
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);
        });
    }

    public void DenyFeedback()
    {
        _rect.DOPunchScale(new Vector3(0.08f, 0.08f, 0), 0.2f, 10, 1f)
             .SetUpdate(true).SetRecyclable(true);
    }

    public void SetSelected(bool on)
    {
        IsSelected = on;
        if (focusBorder) focusBorder.SetActive(on);
    }

    // ---------- Animations ----------
    public void PrepareForShow()  // gọi trước khi show
    {
        _rect.DOKill(true);
        canvasGroup.DOKill(true);
        _rect.localScale = Vector3.one * startScale;
        canvasGroup.alpha = 0f;
        SetSelected(false);
    }

    public void PlayEnterScale(float delay)
    {
        // dùng DelayedCall unscaled để stagger luôn thấy rõ
        DOVirtual.DelayedCall(delay, () =>
        {
            DOTween.Sequence().SetUpdate(true).SetRecyclable(true)
                .Join(_rect.DOScale(1f, enterDuration).SetEase(enterEase))
                .Join(canvasGroup.DOFade(1f, enterDuration * 0.9f));
        }, true);
    }

    public void PlayExitScale(float delay, Action onComplete = null)
    {
        DOVirtual.DelayedCall(delay, () =>
        {
            DOTween.Sequence().SetUpdate(true).SetRecyclable(true)
                .Join(_rect.DOScale(hideScale, exitDuration).SetEase(exitEase))
                .Join(canvasGroup.DOFade(0f,    exitDuration * 0.9f))
                .OnComplete(() => onComplete?.Invoke());
        }, true);
    }
}

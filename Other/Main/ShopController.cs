using UnityEngine.UI;
using DG.Tweening;
using UnityEngine;
using TMPro;
using System;
using UnityEngine.Purchasing; // cho Product ở Purchase Complete

public class ShopController : Singleton<ShopController>
{
    [Header("UI References (Popup Confirm)")]
    public CanvasGroup canvasGroup;
    public RectTransform window;
    public Button btnYes;
    public Button btnNo;
    public TextMeshProUGUI messageText;
    private const string _textMes = "Are you sure?";

    private Action _onConfirm; // callback YES
    private Data playerData = null;

    // ====== IAP Product IDs (kéo đúng ID trong Inspector) ======
    [Header("IAP Product IDs (kéo đúng ID từ IAP Catalog)")]
    [SerializeField] private string pid_gem_50;
    [SerializeField] private string pid_gem_120;
    [SerializeField] private string pid_gem_250;
    [SerializeField] private string pid_gem_1000;
    [SerializeField] private string pid_gem_100;   // gói có dấu x2 trên hình
    [SerializeField] private string pid_gem_400;   // gói có dấu x2 trên hình

    protected override void Awake()
    {
        base.Awake();
        window.gameObject.SetActive(false);
        btnYes.onClick.AddListener(OnYes);
        btnNo.onClick.AddListener(OnNo);
        playerData = SaveSystem.LoadData();
    }

    // ========== POPUP ==========
    public void Show(string message, Action onConfirm)
    {
        _onConfirm = onConfirm;
        messageText.text = message;
        window.gameObject.SetActive(true);

        canvasGroup.alpha = 0;
        window.localScale = Vector3.zero;

        Sequence s = DOTween.Sequence();
        s.Append(canvasGroup.DOFade(1, 0.25f));
        s.Join(window.DOScale(1f, 0.35f).SetEase(Ease.OutBack));
    }
    private void OnYes() { Hide(); _onConfirm?.Invoke(); }
    public void OnNo()  { Hide(); }
    private void Hide()
    {
        Sequence s = DOTween.Sequence();
        s.Append(window.DOScale(0f, 0.25f).SetEase(Ease.InBack));
        s.Join(canvasGroup.DOFade(0f, 0.25f));
        s.OnComplete(() => window.gameObject.SetActive(false));
    }

    // ====== HELPER ======
    private bool HasEnoughGem(int gemCost)
    {
        // Đọc fresh để tránh cache cũ
        var d = SaveSystem.LoadData();
        return d.gem >= gemCost;  // <-- Sửa so với code bạn (đủ gem mới true)
    }

    private void ConfirmGemPurchase(int gemCost, TypeCoin rewardType, int rewardAmount)
    {
        if (!HasEnoughGem(gemCost)) return; // không đủ → không làm gì cả

        Show(_textMes, () =>
        {
            UIManager.Instance.UpdateCoin(-gemCost, TypeCoin.Gem, playerData);    // trừ gem
            UIManager.Instance.UpdateCoin(rewardAmount, rewardType, playerData);  // cộng reward
            playerData = SaveSystem.LoadData(); // refresh bộ nhớ cục bộ
        });
    }

    // =========================
    //   CÁC SỰ KIỆN BUTTON – GEMS
    // =========================

    // Potion (gems → potion)
    public void On_BuyPotion_200() { ConfirmGemPurchase(100, TypeCoin.Potion, 200); } // 100💎 → 200 potion
    public void On_BuyPotion_500() { ConfirmGemPurchase(200, TypeCoin.Potion, 500); } // 200💎 → 500 potion

    // Coins (gems → coins) top hàng đỏ
    public void On_BuyCoin_1000()  { ConfirmGemPurchase( 50, TypeCoin.Coin,  1000); }
    public void On_BuyCoin_3000()  { ConfirmGemPurchase(120, TypeCoin.Coin,  3000); }
    public void On_BuyCoin_6000()  { ConfirmGemPurchase(250, TypeCoin.Coin,  6000); }
    public void On_BuyCoin_8000()  { ConfirmGemPurchase(300, TypeCoin.Coin,  8000); }
    public void On_BuyCoin_10000() { ConfirmGemPurchase(400, TypeCoin.Coin, 10000); }
    public void On_BuyCoin_20000() { ConfirmGemPurchase(700, TypeCoin.Coin, 20000); }

    // =========================
    //   CÁC SỰ KIỆN BUTTON – IAP (tiền thật)
    //   Không hiện confirm, gọi mua thẳng. Nhận thưởng ở Purchase Complete.
    // =========================

    // =========================
    //    PURCHASE COMPLETE (IAP Button -> On Purchase Complete)
    //    Gắn 1 hàm này cho tất cả nút IAP
    // =========================
    public void OnIAP_PurchaseComplete(Product product)
    {
        if (product == null) return;
        string id = product.definition.id;

        // cấp thưởng theo ID (hiển thị trên thẻ)
        if      (id == pid_gem_50)   UIManager.Instance.UpdateCoin(  50, TypeCoin.Gem, playerData);
        else if (id == pid_gem_120)  UIManager.Instance.UpdateCoin( 120, TypeCoin.Gem, playerData);
        else if (id == pid_gem_250)  UIManager.Instance.UpdateCoin( 250, TypeCoin.Gem, playerData);
        else if (id == pid_gem_1000) UIManager.Instance.UpdateCoin(1000, TypeCoin.Gem, playerData);
        else if (id == pid_gem_100)  UIManager.Instance.UpdateCoin( 100, TypeCoin.Gem, playerData); // (nếu có x2 logic bạn thêm ở đây)
        else if (id == pid_gem_400)  UIManager.Instance.UpdateCoin( 400, TypeCoin.Gem, playerData);
        else Debug.LogWarning($"[IAP] Không map được productId: {id}");
    }

    public void OnIAP_PurchaseFailed(Product product, PurchaseFailureReason reason)
    {
        Debug.LogWarning($"[IAP] Failed: {product?.definition?.id} - {reason}");
    }
}

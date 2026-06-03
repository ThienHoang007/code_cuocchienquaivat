using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
public class ShopItemManager : BasePopupLevel
{
    [Header("References")]
    [SerializeField] private Transform parent_ItemSlot;
    [SerializeField] private GameObject shopItem;
    [SerializeField] private Transform poshow;

    [Space(10)]
    [SerializeField] private Image image_Item;
    [SerializeField] private TextMeshProUGUI nameItem;
    [SerializeField] private TextMeshProUGUI descriptionItem;     // text hiển thị chỉ số
    [SerializeField] private TextMeshProUGUI text_PriceItem;
    [SerializeField] private Button btn_BuyItem;
    [SerializeField] private Button btn_ShowShop;

    [Header("UI Border")]
    [SerializeField] private GameObject borderPrefab;             // viền chọn item

    [Header("Cấu hình Scale")]
    public float startScale = 0f;        // scale bắt đầu
    public float endScale = 1f;          // scale kết thúc
    public float duration = 0.4f;        // thời gian animation
    public Ease easeType = Ease.OutBack; // hiệu ứng
    public Ease easeHide = Ease.InBack;  // ease khi ẩn

    [HideInInspector] public ItemSlot[] itemSlots;

    private ItemSlot currentSlot;
    private GameObject borderInstance;

    private void Awake()
    {
        InitItemSlot();

        // Tạo border (ẩn mặc định)
        if (borderPrefab != null)
        {
            borderInstance = Instantiate(borderPrefab, transform);
            borderInstance.SetActive(false);
        }

        btn_BuyItem.onClick.AddListener(OnBuyItem);
        btn_ShowShop.onClick.AddListener(Show);
    }
    private void InitItemSlot()
    {
        int count = parent_ItemSlot.childCount;
        itemSlots = new ItemSlot[count];

        for (int i = 0; i < count; i++)
        {
            ItemSlot slot = parent_ItemSlot.GetChild(i).GetComponent<ItemSlot>();
            if (slot != null)
            {
                if (slot.data != null)
                {
                    slot.data.icon = slot.icon.sprite;
                }

                itemSlots[i] = slot;
                slot.btn_Item.onClick.AddListener(() => OnSelectItem(slot));
            }
        }
    }
    /// <summary> Scale từ nhỏ -> lớn (hiện) </summary>
    public void PlayScaleIn(GameObject g)
    {
        if (g.activeSelf) return;
        
        RectTransform rt = g.GetComponent<RectTransform>();
        if (rt == null) return;

        if (!g.activeSelf) g.SetActive(true);

        DOTween.Kill(rt);
        rt.localScale = Vector3.one * startScale;
        rt.DOScale(endScale, duration)
          .SetEase(easeType)
          .SetTarget(rt);
    }

    /// <summary> Scale từ lớn -> nhỏ (ẩn) </summary>
    public void PlayScaleOut(GameObject g, bool deactivateOnEnd = true)
    {
        RectTransform rt = g.GetComponent<RectTransform>();
        if (rt == null) return;

        DOTween.Kill(rt);
        rt.DOScale(startScale, duration)
          .SetEase(easeHide)
          .OnComplete(() =>
          {
              if (deactivateOnEnd) g.SetActive(false);
          })
          .SetTarget(rt);
    }
    /// <summary>
    /// Khi click vào một ItemSlot
    /// </summary>
    private void OnSelectItem(ItemSlot slot)
    {
        currentSlot = slot;
        DataItem data = slot.data;
        if (data == null) return;

        // Cập nhật UI cơ bản
        image_Item.sprite = data.icon;
        //nameItem.text = data.itemName; // language
        text_PriceItem.text = data.price.ToString();

        // Tạo danh sách chỉ số
        List<string> stats = new List<string>();
        if (data.AttackModifier != 0) stats.Add($"Công +{data.AttackModifier}%");
        if (data.HPModifier != 0) stats.Add($"Máu +{data.HPModifier}%");
        if (data.DefenseModifier != 0) stats.Add($"Giáp +{data.DefenseModifier}%");
        if (data.TimeAttackModifier != 0) stats.Add($"TimeAtk {data.TimeAttackModifier}s");

        descriptionItem.text = string.Join("\n", stats);
        nameItem.text = data.itemNameKey;

        // Kiểm tra đủ vàng
        btn_BuyItem.interactable = GoldManager.Instance.CurrentGold >= data.price;

        // Hiển thị border
        if (borderInstance != null)
        {
            borderInstance.transform.SetParent(slot.transform);
            borderInstance.transform.localPosition = Vector3.zero;
            borderInstance.transform.localScale = Vector3.one;
            borderInstance.SetActive(true);
        }
    }

    /// <summary>
    /// Mua item hiện tại
    /// </summary>
    private void OnBuyItem()
    {
        if (currentSlot == null || currentSlot.data == null) return;
        DataItem data = currentSlot.data;
        if (GoldManager.Instance.CurrentGold < data.price) return;

        if (InventoryManager.Instance.AddItem(data) && GoldManager.Instance.SpendGold(data.price))
        {
            // TODO: thêm logic nhận item vào inventory
            UpdateNotifyIcons();   // cập nhật lại icon thông báo sau khi mua
            btn_BuyItem.interactable = GoldManager.Instance.CurrentGold >= data.price;
        }
        else PopupTextManager.Instance.Show("Item Đã Đầy !");
    }

    /// <summary>
    /// Duyệt toàn bộ slot, bật iconNotify nếu GoldManager.Instance.CurrentGold đủ mua
    /// </summary>
    public void UpdateNotifyIcons()
    {
        foreach (var slot in itemSlots)
        {
            if (slot != null && slot.data != null && slot.iconNotify != null)
            {
                slot.iconNotify.SetActive(GoldManager.Instance.CurrentGold >= slot.data.price);
            }
        }
    }

    /// <summary>
    /// Gọi hàm này khi vàng người chơi thay đổi
    /// </summary>
    public void OnGoldChange()
    {
        UpdateNotifyIcons();

        // cập nhật trạng thái button nếu đang chọn item
        if (currentSlot != null && currentSlot.data != null)
        {
            btn_BuyItem.interactable = GoldManager.Instance.CurrentGold >= currentSlot.data.price;
        }
    }
    /// <summary>
    /// Bật popup shop, giữ nguyên item đã chọn nếu có
    /// </summary>
    public void Show()
    {
        if (!PopupManager.Instance.isShowPopups) return;
        shopItem.transform.position = poshow.position;

        btn_ShowShop.onClick.RemoveAllListeners();
        btn_ShowShop.onClick.AddListener(Hide);

        PlayScaleIn(shopItem);
        UpdateNotifyIcons();

        // Nếu chưa chọn item nào -> reset UI
        if (currentSlot == null)
        {
            OnSelectItem(parent_ItemSlot.GetChild(0).GetComponent<ItemSlot>());
        }
        else
        {
            // Cập nhật lại trạng thái button theo vàng hiện tại
            btn_BuyItem.interactable = GoldManager.Instance.CurrentGold >= currentSlot.data.price;
        }

        PopupManager.Instance.Open(this);
        SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_Button);
    }
    /// <summary>
    /// Tắt popup shop
    /// </summary>

    public override void Hide()
    {
        btn_ShowShop.onClick.RemoveAllListeners();
        btn_ShowShop.onClick.AddListener(Show);

        PlayScaleOut(shopItem);
    }
}

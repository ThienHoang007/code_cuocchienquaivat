using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class InfoCard : MonoBehaviour
{
    public Sprite starYellow, starBlack;
    public Button btn_Card;
    public Image img_Card;
    public Image icon_TypeCharacter;
    public TextMeshProUGUI txt_price, txt_level;
    public TextMeshProUGUI txt_NameCard;
    public TextMeshProUGUI txt_DescriptionCard;
    public GameObject contentCard;
    public GameObject watchAds;
    public Image[] imageStar = new Image[5];

    [Header("Animation settings")]
    public float pressScale = 0.92f;
    public float pressDur = 0.08f;
    public float releaseDur = 0.10f;
    public float popScale = 1.05f;
    public float popDur = 0.10f;
    public float shrinkScale = 0.7f;
    public float shrinkDur = 0.25f;
    public float showFromZeroDur = 0.35f;

    public Vector3 originalScale { get; private set; }
    private CanvasGroup canvasGroup;

    [SerializeField] private AudioClip Sound_ButtonCard;

    private int price;

    private void Awake()
    {
        originalScale = new Vector3(1, 1, 1);
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Không add OnCardClicked ở đây để tránh double subscription.
        // OnCardClicked sẽ được add trong UpdateCard (sau RemoveAllListeners).
    }

    private void OnEnable()
    {
        if (contentCard != null && !contentCard.activeSelf)
            contentCard.SetActive(true);

        GoldManager.Instance.OnGoldChanged += RefreshPriceColor;
        RefreshPriceColor(GoldManager.Instance.CurrentGold);
    }

    void OnDisable()
    {
        GoldManager.Instance.OnGoldChanged -= RefreshPriceColor;
    }

    private bool _isAdsCard = false; // ADD

    public void RefreshPriceColor(int currentGold)
    {
        if (_isAdsCard) { txt_price.color = Color.white; return; } // ADD: ads card không tô đỏ
        txt_price.color = (price <= currentGold) ? Color.white : Color.red;
    }

    public void UpdateCard(Sprite sprite, string nameCard, string descriptionCard,
        string price, string level, int countStar, Func<bool> event_butCard)
    {
        _isAdsCard = false; // ADD
        img_Card.sprite = sprite;
        txt_NameCard.text = nameCard;
        this.price = int.Parse(price);
        txt_price.text = this.price.ToString();
        RefreshPriceColor(GoldManager.Instance.CurrentGold);
        txt_DescriptionCard.text = descriptionCard;
        txt_level.text = level;
        watchAds.SetActive(false);

        InitEventBtn_Card(event_butCard);
        UpdateStarCard(countStar);
    }

    public void UpdateCardAds(Sprite sprite, string nameCard,
        string price, string level, int countStar, Func<bool> event_butCard)
    {
        _isAdsCard = true; // ADD
        img_Card.sprite = sprite;
        txt_NameCard.text = nameCard;
        this.price = int.Parse(price);
        txt_price.text = this.price.ToString();
        RefreshPriceColor(GoldManager.Instance.CurrentGold);
        txt_DescriptionCard.text = string.Empty;
        txt_level.text = level;
        watchAds.SetActive(true);

        InitEventBtn_Card(event_butCard);
        UpdateStarCard(countStar);
    }

    public void InitEventBtn_Card(Func<bool> event_BtnCard)
    {
        btn_Card.onClick.RemoveAllListeners();
        if (event_BtnCard != null) btn_Card.onClick.AddListener(() =>
        {
            if (!_isAdsCard)
            {
                // Thẻ thường: mua bằng vàng
                if (!GoldManager.Instance.SpendGold(this.price)) return;
                if (!event_BtnCard()) return;

                this.gameObject.SetActive(false);
                SimpleAudio.Instance.PlaySFX(Sound_ButtonCard);
            }
            else
            {
                // Thẻ quảng cáo: KHÔNG trừ vàng, callback có thể async
                bool shouldHideNow = event_BtnCard(); // thường sẽ trả false và tự ẩn sau khi xem xong quảng cáo
                if (shouldHideNow)
                {
                    this.gameObject.SetActive(false);
                    SimpleAudio.Instance.PlaySFX(Sound_ButtonCard);
                }
            }
        });
    }
    private void UpdateStarCard(int count)
    {
        for (int i = 0; i < imageStar.Length; i++)
            imageStar[i].sprite = (i < count) ? starYellow : starBlack;
    }

    // gọi khi cần hiện thẻ từ trạng thái ẩn/scale = 0
    public void PlayShowAnimation()
    {
        transform.DOKill();
        canvasGroup.DOKill();

        gameObject.SetActive(true);
        transform.localScale = Vector3.zero;
        canvasGroup.alpha = 1f;

        transform.DOScale(originalScale, showFromZeroDur).SetEase(Ease.OutBack);
    }

    public void SetCardIsFalse() => gameObject.SetActive(false);
}

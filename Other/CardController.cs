using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;
using System.Linq;

public class CardController : BasePopupLevel
{
    [Header("Data nhân vật")]
    private List<CharacterStatsTable> allCharacters;

    [Header("UI Card")]
    public GameObject cardPanel; // panel chứa cả 3 card
    public GameObject blockRayCast;
    public InfoCard[] cardUIs;   // mảng chứa 3 card UI

    [Header("Nút chức năng")]
    public Button rerollButton; // nút đổi card
    public Button exitButton;

    [Header("Animation settings")]
    public float showScaleDuration = 0.35f;
    public Ease showScaleEase = Ease.OutBack;
    public float cardStagger = 0.3f;   // delay giữa các card

    public float showDuration = 0.5f;
    public Ease showEase = Ease.OutBack;

    [Header("Refs")]
    public RectTransform title;
    public RectTransform button;

    [Header("Sound")]
    [SerializeField] private AudioClip Sound_ShowCard;
    [SerializeField] private AudioClip Sound_FlipCard;

    private int goldRerollCard = 5;
    [HideInInspector] public List<GameObject> characterInstantiate = new();

    // ADD: cache danh sách đủ điều kiện để tránh cấp phát lại
    private readonly List<CharacterStatsTable> _eligible = new List<CharacterStatsTable>(16);

    [Header("Ads Offer")]
    [Range(0f, 1f)] public float adOfferChance = 0.07f; // tỉ lệ xuất hiện thẻ quảng cáo
    public CharacterStatsTable _designatedAdCharacter = null; // nhân vật quảng cáo được chỉ định
    private bool _adCardOfferedThisRoll = false;               // đảm bảo mỗi lần roll chỉ 1 thẻ ads

    // ====================== CLICK EFFECT (ADD) ======================
    [Header("Click Effect")]
    public GameObject clickEffectPrefab;                            // GÁN prefab effect (UI) ở Inspector
    [Range(0.6f, 2.0f)] public float clickEffectDuration = 1.2f;    // 1.0–1.5s
    [Range(1.02f, 1.5f)] public float clickEffectScaleTo = 1.15f;   // scale to nhẹ
    private readonly List<GameObject> _clickEffectPool = new();     // pool cho effect
    private Vector3 _clickEffectBaseScale = Vector3.one;
    private const float ALPHA_MAX_130 = 130f;                        // alpha gốc = 130

    [Header("Effect Layer (không bị tắt khi card bị ẩn)")]
    public RectTransform effectLayer;                                // GÁN 1 RectTransform ổn định (overlay) cùng Canvas
    public Canvas rootCanvas;                                        // (optional) auto-find nếu bỏ trống
    public Camera uiCamera;                                          // (optional) auto-detect theo canvas
    // =================================================================

    private bool isFrist = true;
    private List<int> cardChosseLast = new();

    void OnEnable()
    {
        ShowCards();
        PopupManager.Instance.Open(this);
    }

    public void InitCardController()
    {
        InitButton();
        this.allCharacters = GameManager.Instance.allCharacters;

        // Lưu base scale của prefab (nếu có)
        if (clickEffectPrefab != null)
            _clickEffectBaseScale = clickEffectPrefab.transform.localScale;

        EnsureCanvasAndCamera();
        EnsureEffectLayerFallback();
        FilterOwnedCharacters();
    }

    // Gán nhân vật quảng cáo bằng ID (tiện dụng)
    public void SetAdsOfferCharacterById(int id)
    {
        _designatedAdCharacter = GameManager.Instance.allCharacters.FirstOrDefault(c => c.id == id);
    }

    // Hoặc gán trực tiếp bằng reference
    public void SetAdsOfferCharacter(CharacterStatsTable c)
    {
        _designatedAdCharacter = c;
    }

    private bool IsOwned(int id)
    {
        return GameManager.Instance.playerData.characterDatas.Any(cd => cd.id == id);
    }

    // Trả về (nhân vật, có phải thẻ ads hay không)
    private (CharacterStatsTable c, bool isAds) RandomCardOrAds()
    {
        if (!_adCardOfferedThisRoll
            && _designatedAdCharacter != null
            && !IsOwned(_designatedAdCharacter.id)
            && UnityEngine.Random.value < adOfferChance)
        {
            _adCardOfferedThisRoll = true;
            return (_designatedAdCharacter, true);
        }
        return (RandomCard(), false);
    }

    // Click vào thẻ quảng cáo → show rewarded; Earned → Spawn nhân vật + ẩn thẻ
    private bool OnClickAdsCard(InfoCard ui, CharacterStatsTable data, int index)
    {
        AdsBuffer.Instance.ShowRewarded(
            onEarned: () =>
            {
                bool ok = SpawnCharacter(data, index);
                if (ok)
                {
                    ui.SetCardIsFalse(); // ẩn thẻ sau khi đã cho nhân vật
                    SimpleAudio.Instance.PlaySFX(Sound_FlipCard);
                }
            },
            onShown: (success) =>
            {
                if (!success)
                {
                    // có thể hiện popup báo lỗi ads
                }
            }
        );
        return false;
    }

    // Hàm lọc nhân vật mà người chơi có
    public void FilterOwnedCharacters()
    {
        HashSet<int> ownedIds = new HashSet<int>(GameManager.Instance.playerData.characterDatas.Select(c => c.id));

        allCharacters = allCharacters
            .Where(c => ownedIds.Contains(c.id))
            .ToList();

        Debug.Log($"Đã lọc danh sách: còn lại {allCharacters.Count} nhân vật mà người chơi sở hữu");
    }

    /// <summary>
    /// Bật UI chọn card + animation bay lên
    /// </summary>
    public void ShowCards()
    {
        blockRayCast.SetActive(true);
        cardPanel.SetActive(true);

        _adCardOfferedThisRoll = false; // RESET: mỗi lần show lại, cho phép 1 thẻ ads tối đa

        for (int i = 0; i < cardUIs.Length; i++)
        {
            if (cardChosseLast.Contains(i)) continue;
            var infoCard = cardUIs[i];

            if(isFrist)
            {
                var pick = RandomCardOrAds();
                var c = pick.c;
                var index = i;

                if (pick.isAds)
                {
                    infoCard.UpdateCardAds(
                        c.sprite, c.nameCharacter,
                        c.price_Coin, "Level." + 1, c.countStar,
                        () =>
                        {
                            PlayCardClickEffect(infoCard.GetComponent<RectTransform>());  // ADD: spawn theo toạ độ
                            return OnClickAdsCard(infoCard, c, index);
                        }
                    );
                }
                else
                {
                    infoCard.UpdateCard(
                        c.sprite, c.nameCharacter, c.descriptionCharacter,
                        c.price_Coin, "Level." + GameManager.Instance.CharacterLevel[c.id], c.countStar,
                        () =>
                        {
                            PlayCardClickEffect(infoCard.GetComponent<RectTransform>());  // ADD: spawn theo toạ độ
                            return SpawnCharacter(c, index);
                        }
                    );
                }
            }

            var rt = infoCard.GetComponent<RectTransform>();

            infoCard.btn_Card.interactable = false;
            rt.DOKill();
            infoCard.transform.DOKill();

            infoCard.gameObject.SetActive(true);
            infoCard.transform.localScale = Vector3.zero;

            var tween = infoCard.transform
                .DOScale(1f, showScaleDuration)
                .SetEase(showScaleEase)
                .SetDelay(i * cardStagger);

            tween.OnComplete(() => infoCard.btn_Card.interactable = true);
        }

        ShowTitleAndButton();
        SimpleAudio.Instance.PlaySFX(this.Sound_ShowCard);

        isFrist = false;
    }

    /// <summary>
    /// Hiện title và button với animation
    /// </summary>
    public void ShowTitleAndButton()
    {
        Vector2 titleEndPos = title.anchoredPosition;
        title.anchoredPosition = titleEndPos + new Vector2(0,  Screen.height * 0.5f);
        title.gameObject.SetActive(true);

        title.DOAnchorPos(titleEndPos, showDuration)
             .SetEase(showEase);

        Vector2 btnEndPos = button.anchoredPosition;
        button.anchoredPosition = btnEndPos + new Vector2(Screen.width * 0.5f, 0);
        button.gameObject.SetActive(true);

        button.DOAnchorPos(btnEndPos, showDuration)
              .SetEase(showEase);
    }

    /// <summary>
    /// Tắt UI chọn card
    /// </summary>
    public void HideCards()
    {
        if (CharacterManager.Instance.GetCountCharacter() <= 0)
        {
            return;
        }
        ActivateWithDelay();
        cardPanel.SetActive(false);
        blockRayCast.SetActive(false);

        if (GameManager.Instance.isShowButtonPlaying)
        {
            GameManager.Instance.OnShowButtonPlaying();
            GameManager.Instance.isShowButtonPlaying = false;
        }
    }

    private void ActivateWithDelay()
    {
        Sequence seq = DOTween.Sequence();

        foreach (var go in characterInstantiate)
        {
            if (go == null) continue;
            seq.AppendCallback(() =>
            {
                go.SetActive(true);
                GameUtils.GetFromPool(
                    GameManager.Instance.effectLevelUp,
                    GameManager.Instance.effectLevelUps,
                    go.transform.position,
                    Quaternion.identity,
                    (g) =>
                    {
                        ParticleSystem p = g.GetComponent<ParticleSystem>();
                        p.Clear(true); p.Play(true);
                    }
                );
            });
            SimpleAudio.Instance.PlaySFX(GameManager.Instance.Sound_CharacterActive);
            seq.AppendInterval(.15f);
        }

        seq.OnComplete(() => characterInstantiate.Clear());
    }

    // REPLACE: chỉ random trong tập nhân vật có giá <= vàng hiện tại
    CharacterStatsTable RandomCard()
    {
        _eligible.Clear();
        int currGold = GoldManager.Instance.CurrentGold;

        for (int i = 0; i < allCharacters.Count; i++)
        {
            var c = allCharacters[i];
            if (int.Parse(c.price_Coin) <= currGold)
                _eligible.Add(c);
        }

        if (_eligible.Count == 0)
        {
            CharacterStatsTable cheapest = allCharacters[0];
            for (int i = 1; i < allCharacters.Count; i++)
            {
                if (int.Parse(allCharacters[i].price_Coin) < int.Parse(cheapest.price_Coin))
                    cheapest = allCharacters[i];
            }
            return cheapest;
        }

        float totalWeight = 0f;
        for (int i = 0; i < _eligible.Count; i++)
            totalWeight += _eligible[i].baseWeight;

        if (totalWeight <= 0f)
            return _eligible[Random.Range(0, _eligible.Count)];

        float pick = Random.Range(0f, totalWeight);
        float acc = 0f;
        for (int i = 0; i < _eligible.Count; i++)
        {
            acc += _eligible[i].baseWeight;
            if (pick <= acc)
                return _eligible[i];
        }
        return _eligible[_eligible.Count - 1];
    }

    public void RerollCards()
    {
        if (!GoldManager.Instance.SpendGold(goldRerollCard))
        {
            return;
        }

        _adCardOfferedThisRoll = false; // RESET cho lượt reroll mới

        for (int i = 0; i < cardUIs.Length; i++)
        {
            var ui = cardUIs[i];
            bool wasInactive = !ui.gameObject.activeSelf;

            var pick = RandomCardOrAds();
            var c = pick.c;
            var index = i;

            if (pick.isAds)
            {
                ui.UpdateCardAds(
                    c.sprite, c.nameCharacter,
                    c.price_Coin, "Level." + 1, c.countStar,
                    () =>
                    {
                        PlayCardClickEffect(ui.GetComponent<RectTransform>());     // ADD
                        return OnClickAdsCard(ui, c, index);
                    }
                );
            }
            else
            {
                ui.UpdateCard(
                    c.sprite, c.nameCharacter, c.descriptionCharacter,
                    c.price_Coin, "Level." + GameManager.Instance.CharacterLevel[c.id], c.countStar,
                    () =>
                    {
                        PlayCardClickEffect(ui.GetComponent<RectTransform>());     // ADD
                        return SpawnCharacter(c, index);
                    }
                );
            }

            if (wasInactive) ui.PlayShowAnimation();
        }

        SimpleAudio.Instance.PlaySFX(this.Sound_FlipCard);
        ResetCarsChosse();
    }

    void InitButton()
    {
        rerollButton.onClick.RemoveAllListeners();
        exitButton.onClick.RemoveAllListeners();

        rerollButton.onClick.AddListener(RerollCards);
        exitButton.onClick.AddListener(HideCards);
    }

    private bool SpawnCharacter(CharacterStatsTable data, int index)
    {
        if (GameManager.Instance.isPlaying && InventoryManager.Instance.AddCharacter(data))
        {
            SetCardChosse(index);
            return true;
        }
        Slot slot;
        if (CharacterManager.Instance.characters.Count(c => c != null) >= PlayerProgress.Instance.unit)
            slot = null;
        else if (data.typeCharacter == TypeCharacter.Melle)
            slot = SlotManager.Instance.GetMeleeSlot();
        else
            slot = SlotManager.Instance.GetRangedSlot();

        if (slot != null)
        {
            GameObject g = Instantiate(data.character);
            Character character = g.GetComponent<Character>();

            g.SetActive(false); characterInstantiate.Add(g);
            slot.character = character;
            character.transform.position = slot.slotTransform.position;
            CharacterManager.Instance.characters.Add(character);
            PlayerProgress.Instance.OnUpdateTextunit();
            SetCardChosse(index);
            return true;
        }
        else
        {
            if (InventoryManager.Instance.AddCharacter(data))
            {
                SetCardChosse(index);
                return true;
            }

            PopupTextManager.Instance.Show("Slot Đã Full !"); return false;
        }
    }
    private void SetCardChosse(int indexCard)
    {
        if (cardChosseLast.Contains(indexCard)) return;
        cardChosseLast.Add(indexCard);
        Debug.LogError("Set card is " + indexCard);
    }
    private void ResetCarsChosse()
    {
        cardChosseLast.Clear();
    }
    public override void Hide() => HideCards();

    // ====================== CLICK EFFECT POOLING & POSITION (ADD) ======================
    private void EnsureCanvasAndCamera()
    {
        if (!rootCanvas)
            rootCanvas = cardPanel ? cardPanel.GetComponentInParent<Canvas>(true) : GetComponentInParent<Canvas>(true);

        if (!uiCamera)
        {
            if (rootCanvas && rootCanvas.renderMode == RenderMode.ScreenSpaceCamera)
                uiCamera = rootCanvas.worldCamera;
            else
                uiCamera = null; // overlay mode => RectTransformUtility nhận null
        }
    }

    private void EnsureEffectLayerFallback()
    {
        if (!effectLayer)
        {
            // Nếu chưa gán, lấy parent canvas làm layer (an toàn, không bị tắt cùng cardPanel)
            if (rootCanvas) effectLayer = rootCanvas.transform as RectTransform;
            else effectLayer = cardPanel.transform.parent as RectTransform;
        }
    }

    private GameObject GetClickEffectInstance()
    {
        // Tìm object rảnh trong pool
        for (int i = 0; i < _clickEffectPool.Count; i++)
        {
            var e = _clickEffectPool[i];
            if (e != null && !e.activeSelf)
                return e;
        }
        // Không có -> tạo mới (parent về effectLayer)
        var inst = Instantiate(clickEffectPrefab, effectLayer, false);
        _clickEffectPool.Add(inst);
        return inst;
    }

    private Vector2 GetAnchoredPosInEffectLayer(RectTransform cardRt)
    {
        // Lấy tâm của card trong thế giới
        Vector3 worldCenter = cardRt.TransformPoint(cardRt.rect.center);
        // Chuyển sang screen point (camera tuỳ theo render mode)
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, worldCenter);
        // Đổi sang local point của effectLayer
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            effectLayer, screenPoint, uiCamera, out Vector2 local);
        return local;
    }

    private void PlayCardClickEffect(RectTransform cardRt)
    {
        if (!clickEffectPrefab || cardRt == null) return;

        EnsureCanvasAndCamera();
        EnsureEffectLayerFallback();

        var go = GetClickEffectInstance();
        if (!go) return;

        // Bảo đảm có CanvasGroup để tween alpha (0..1)
        var cg = go.GetComponent<CanvasGroup>();
        if (!cg) cg = go.AddComponent<CanvasGroup>();

        // Reset tween
        go.transform.DOKill();
        cg.DOKill();

        // Kích hoạt & đưa về effectLayer
        go.SetActive(true);
        var rtEffect = go.transform as RectTransform;
        rtEffect.SetParent(effectLayer, false);

        // Đặt đúng vị trí bằng toạ độ convert
        rtEffect.anchoredPosition = GetAnchoredPosInEffectLayer(cardRt);
        rtEffect.localRotation = Quaternion.identity;

        // Scale gốc của prefab (không lệ thuộc card)
        rtEffect.localScale = _clickEffectBaseScale;

        // Alpha gốc 130 -> chuẩn hoá về 1.0 trên CanvasGroup
        cg.alpha = 130f / ALPHA_MAX_130; // = 1f

        // Tween: scale to nhẹ + fade-out trọn duration
        Sequence seq = DOTween.Sequence();
        seq.Join(rtEffect
            .DOScale(_clickEffectBaseScale * clickEffectScaleTo, clickEffectDuration)
            .SetEase(Ease.OutCubic));
        seq.Join(cg
            .DOFade(0f, clickEffectDuration)
            .SetEase(Ease.InQuad));
        seq.OnComplete(() =>
        {
            go.SetActive(false); // trả về pool
        });
    }
    // =======================================================================
}

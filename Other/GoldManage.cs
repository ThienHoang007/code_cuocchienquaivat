using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DG.Tweening;

public class GoldManager : Singleton<GoldManager>
{
    public event Action<int> OnGoldChanged;
    public event Action<int> OnGoldMergaChanged;

    [Header("Gold UI")]
    public TextMeshProUGUI text;          // UI vàng thường
    public TextMeshProUGUI mergaText;     // UI Gold Merga
    public int CurrentGold { get; private set; }
    public int CurrentGoldMerga { get; private set; }

    [Header("Popup (+Gold)")]
    public TextMeshProUGUI popupPrefab;   // Prefab +gold
    public RectTransform popupParent;     // Parent cho popup +gold
    [Range(10f, 200f)] public float popupDistance = 60f;
    [Range(0.2f, 2f)] public float popupDuration = 0.8f;
    public int prewarmCount = 6;
    private readonly List<GameObject> _popupPool = new();

    [Header("Popup (-Gold / -Merga)")]
    public TextMeshProUGUI spendPopupPrefab;       // Prefab text bay lên khi trừ
    public RectTransform spendPopupParent;         // Parent riêng cho popup trừ
    public int spendPrewarmCount = 6;
    [Range(-200f, 200f)] public float spendPopupStartOffsetY = 20f; // nâng cao vị trí spawn
    private readonly List<GameObject> _spendPopupPool = new();

    // ======================================================

    protected override void Awake()
    {
        base.Awake();

        Init(100);    // vàng thường
        InitMerga(0); // gold merga

        // Prewarm pool +gold
        if (popupPrefab != null)
        {
            var parent = GetPopupParent();
            if (parent != null)
            {
                for (int i = 0; i < prewarmCount; i++)
                {
                    var go = GameUtils.GetFromPool(
                        popupPrefab.gameObject,
                        _popupPool,
                        Vector3.zero,
                        Quaternion.identity,
                        obj =>
                        {
                            obj.name = $"GoldPlusPopup_{i:D2}";
                            obj.SetActive(false);
                        },
                        parent
                    );
                    go.SetActive(false);
                }
            }
        }

        // Prewarm pool -gold / -merga
        if (spendPopupPrefab != null)
        {
            var parent = GetSpendPopupParent();
            if (parent != null)
            {
                for (int i = 0; i < spendPrewarmCount; i++)
                {
                    var go = GameUtils.GetFromPool(
                        spendPopupPrefab.gameObject,
                        _spendPopupPool,
                        Vector3.zero,
                        Quaternion.identity,
                        obj =>
                        {
                            obj.name = $"GoldSpendPopup_{i:D2}";
                            obj.SetActive(false);
                        },
                        parent
                    );
                    go.SetActive(false);
                }
            }
        }
    }

    // ================== INIT ==================

    public void Init(int startAmount)
    {
        SetGoldInternal(Mathf.Max(0, startAmount));
        if (text != null) text.text = CurrentGold.ToString();
    }

    public void InitMerga(int startAmount)
    {
        SetGoldMergaInternal(Mathf.Max(0, startAmount));
        if (mergaText != null) mergaText.text = CurrentGoldMerga.ToString();
    }

    // ================== GOLD THƯỜNG ==================

    public void AddGold(int amount)
    {
        if (amount <= 0) return;

        SetGoldInternal(checked(CurrentGold + amount));
        if (text != null) text.text = CurrentGold.ToString();

        ShowAddGoldPopup(amount);
    }

    /// <summary>Giảm vàng (KHÔNG hiệu ứng)</summary>
    public bool SpendGold(int amount)
    {
        if (amount <= 0) return true;
        if (CurrentGold < amount)
        {
            Debug.LogWarning("Không đủ vàng!");
            return false;
        }

        SetGoldInternal(CurrentGold - amount);
        if (text != null) text.text = CurrentGold.ToString();
        return true;
    }

    /// <summary>Giảm vàng CÓ hiệu ứng popup tại worldPosition.</summary>
    public bool SpendGold(int amount, Vector3 worldPosition)
    {
        if (amount <= 0) return true;
        if (CurrentGold < amount)
        {
            Debug.LogWarning("Không đủ vàng!");
            return false;
        }

        SetGoldInternal(CurrentGold - amount);
        if (text != null) text.text = CurrentGold.ToString();

        ShowSpendPopup(amount, worldPosition, isMerga: false);
        return true;
    }

    public void SetGold(int value)
    {
        SetGoldInternal(Mathf.Max(0, value));
        if (text != null) text.text = CurrentGold.ToString();
    }

    private void SetGoldInternal(int newValue)
    {
        if (newValue == CurrentGold) return;
        CurrentGold = newValue;
        OnGoldChanged?.Invoke(CurrentGold);
    }

    // ================== GOLD MERGA ==================

    public void AddGoldMerga(int amount)
    {
        if (amount <= 0) return;

        SetGoldMergaInternal(checked(CurrentGoldMerga + amount));
        if (mergaText != null) mergaText.text = CurrentGoldMerga.ToString();
    }

    public bool SpendGoldMerga(int amount, Vector3 worldPosition)
    {
        if (amount <= 0) return true;
        if (CurrentGoldMerga < amount)
        {
            Debug.LogWarning("Không đủ Gold Merga!");
            PopupTextManager.Instance.Show("Không Đủ Kiếm Đẻ Kết Hợp !");
            return false;
        }

        SetGoldMergaInternal(CurrentGoldMerga - amount);
        if (mergaText != null) mergaText.text = CurrentGoldMerga.ToString();

        ShowSpendPopup(amount, worldPosition, isMerga: true);
        return true;
    }

    private void SetGoldMergaInternal(int newValue)
    {
        if (newValue == CurrentGoldMerga) return;
        CurrentGoldMerga = newValue;
        OnGoldMergaChanged?.Invoke(CurrentGoldMerga);
    }

    // ================== POPUP PARENT HELPERS ==================

    private RectTransform GetPopupParent()
    {
        if (popupParent != null) return popupParent;
        return text != null ? text.rectTransform.parent as RectTransform : null;
    }

    private RectTransform GetSpendPopupParent()
    {
        if (spendPopupParent != null) return spendPopupParent;
        if (popupParent != null) return popupParent;
        if (text != null) return text.rectTransform.parent as RectTransform;
        return null;
    }

    // ================== POPUP +GOLD ==================

    private void ShowAddGoldPopup(int amount)
    {
        if (popupPrefab == null || text == null) return;

        RectTransform parent = GetPopupParent();
        if (parent == null) return;

        GameObject go = GameUtils.GetFromPool(
            popupPrefab.gameObject,
            _popupPool,
            Vector3.zero,
            Quaternion.identity,
            obj =>
            {
                obj.transform.localScale = Vector3.one;
                var tmp = obj.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    var c = tmp.color;
                    c.a = 1f;
                    tmp.color = c;
                }
            },
            parent
        );

        var rect = go.GetComponent<RectTransform>();
        var tmpText = go.GetComponent<TextMeshProUGUI>();

        rect.DOKill(true);
        tmpText.DOKill(true);

        tmpText.text = $"+{amount:n0}";

        Vector2 start = text.rectTransform.anchoredPosition;
        rect.anchoredPosition = start;
        rect.localScale = Vector3.one;

        Sequence seq = DOTween.Sequence();
        seq.Join(rect.DOAnchorPosY(start.y + popupDistance, popupDuration).SetEase(Ease.OutQuad));
        seq.Join(tmpText.DOFade(0f, popupDuration).SetEase(Ease.InQuad));
        seq.Join(rect.DOScale(1.15f, popupDuration * 0.35f).SetEase(Ease.OutBack));

        float driftX = UnityEngine.Random.Range(-8f, 8f);
        seq.Join(rect.DOAnchorPosX(start.x + driftX, popupDuration).SetEase(Ease.OutSine));

        seq.OnComplete(() =>
        {
            rect.localScale = Vector3.one;
            go.SetActive(false);
        });
    }

    // ================== POPUP -GOLD / -MERGA ==================

    // worldPosition: vị trí trong WORLD (vd: enemyTransform.position)
    // Canvas: Screen Space - Camera → dùng canvas.worldCamera để convert
    private void ShowSpendPopup(int amount, Vector3 worldPosition, bool isMerga)
    {
        if (spendPopupPrefab == null || worldPosition == Vector3.zero) return;

        RectTransform parent = GetSpendPopupParent();
        if (parent == null)
        {
            Debug.LogError("GoldManager: spendPopupParent / popupParent chưa được gán.");
            return;
        }

        Canvas canvas = parent.GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("GoldManager: Không tìm thấy Canvas ở cha của spendPopupParent.");
            return;
        }

        Camera cam = canvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, worldPosition);

        Vector2 localPoint;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent,
                screenPoint,
                cam,
                out localPoint))
        {
            localPoint = Vector2.zero;
        }

        // nâng cao vị trí spawn lên theo Y
        localPoint.y += spendPopupStartOffsetY;

        GameObject go = GameUtils.GetFromPool(
            spendPopupPrefab.gameObject,
            _spendPopupPool,
            Vector3.zero,
            Quaternion.identity,
            obj =>
            {
                obj.transform.localScale = Vector3.one;
                var tmp0 = obj.GetComponent<TextMeshProUGUI>();
                if (tmp0 != null)
                {
                    var c0 = tmp0.color;
                    c0.a = 1f;    // reset alpha, giữ nguyên màu
                    tmp0.color = c0;
                }
            },
            parent
        );

        var rect = go.GetComponent<RectTransform>();
        var tmpText = go.GetComponent<TextMeshProUGUI>();

        rect.DOKill(true);
        tmpText.DOKill(true);

        tmpText.text = $"-{amount:n0}";
        rect.anchoredPosition = localPoint;
        rect.localScale = Vector3.one;

        Vector2 start = rect.anchoredPosition;

        Sequence seq = DOTween.Sequence();
        seq.Join(rect.DOAnchorPosY(start.y + popupDistance, popupDuration).SetEase(Ease.OutQuad));
        seq.Join(tmpText.DOFade(0f, popupDuration).SetEase(Ease.InQuad));
        seq.Join(rect.DOScale(1.05f, popupDuration * 0.35f).SetEase(Ease.OutBack));

        float driftX = UnityEngine.Random.Range(-5f, 5f);
        seq.Join(rect.DOAnchorPosX(start.x + driftX, popupDuration).SetEase(Ease.OutSine));

        seq.OnComplete(() =>
        {
            rect.localScale = Vector3.one;
            go.SetActive(false);
        });
    }
}

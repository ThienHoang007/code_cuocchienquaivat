using UnityEngine;
using DG.Tweening;
using TMPro;

public class PopupText : MonoBehaviour
{
    [Header("Refs")]
    public TextMeshProUGUI label;

    [Header("Animation")]
    public float upDistance = 120f;            // bay lên bao xa
    public float duration = 1.2f;              // thời gian bay
    public Ease moveEase = Ease.OutQuad;
    public Ease fadeEase = Ease.InQuad;

    [Header("Pop Effect")]
    [Tooltip("Biên độ punch theo TỶ LỆ của baseScale (0.12 = 12%)")]
    public float popScale = 0.12f;             // biên độ punch theo tỉ lệ
    public float popDur = 0.15f;               // thời gian punch

    [Header("Scale")]
    [Tooltip("Nếu bật, lấy localScale từ prefab làm scale gốc")]
    public bool usePrefabScale = false;
    public Vector3 baseScale = new Vector3(.7f, .7f, .7f);

    private RectTransform rect;
    private CanvasGroup cg;
    private Sequence seq;
    private PopupTextManager owner;

    public void Init(PopupTextManager owner)
    {
        this.owner = owner;
        rect = GetComponent<RectTransform>();
        cg = GetComponent<CanvasGroup>();
        if (label == null) label = GetComponentInChildren<TextMeshProUGUI>();

        if (usePrefabScale) baseScale = rect.localScale; // lấy scale gốc từ prefab nếu cần
    }

    private void OnDisable()
    {
        seq?.Kill();
        seq = null;
    }

    /// <summary>
    /// Chạy hiệu ứng: hiện -> pop nhẹ -> bay lên & mờ dần -> trả về pool
    /// </summary>
    public void Play(string msg, Vector2 anchoredStart)
    {
        seq?.Kill();

        if (label != null) label.text = msg;
        rect.anchoredPosition = anchoredStart;
        rect.localScale = baseScale;   // GIỮ scale gốc .7 .7 .7
        cg.alpha = 0f;

        // Punch theo tỷ lệ baseScale: 12% của 0.7 = 0.084 (mềm và đúng tỉ lệ)
        Vector3 punchDelta = new Vector3(
            baseScale.x * popScale,
            baseScale.y * popScale,
            baseScale.z * popScale
        );

        seq = DOTween.Sequence()
            .SetUpdate(true) // chạy cả khi Time.timeScale = 0
            .Append(cg.DOFade(1f, 0.08f))
            .Join(rect.DOPunchScale(punchDelta, popDur, 8, 0.9f))
            .Append(rect.DOAnchorPosY(anchoredStart.y + upDistance, duration).SetEase(moveEase))
            .Join(cg.DOFade(0f, duration * 0.85f).SetEase(fadeEase))
            .OnComplete(() => owner.Recycle(this));
    }
}

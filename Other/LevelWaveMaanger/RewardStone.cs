using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;

public enum RewardType { XP, Gold }

[RequireComponent(typeof(RectTransform))]
public class RewardStone : MonoBehaviour
{
    [Header("Refs")]
    public RectTransform rect;
    public Image icon;

    [Header("Flight Ease")]
    public Ease flyEase = Ease.InOutCubic; // ease cho pha bay thẳng về icon

    [Header("Phase A: Pop & Fall (bật lên rồi rơi)")]
    [SerializeField] private float popRadius   = 60f;
    [SerializeField] private float popHeight   = 90f;
    [SerializeField] private float popDuration = 0.55f;
    [SerializeField] private int   popJumps    = 1;

    [Header("Phase B: Ground Hold (nằm chờ trên đất)")]
    [SerializeField] private float groundHold  = 1.0f;

    [Header("Phase C: Fly To Target (thẳng về icon)")]
    [SerializeField] private float flyTargetDuration = 0.9f;
    [SerializeField] private float targetJitter     = 10f;   // tránh overlap khi chạm icon

    [Header("Gold spin (XP không xoay)")]
    [SerializeField] private float goldSpinDegPerSec = 300f; // tốc độ xoay Y (độ/giây)

    private Action<RewardType> onArrived;
    private RewardType rewardType;
    private Sequence seq;
    private Tween spinLoop;
    private Vector3 initScale = new Vector3(.7f, .7f, .7f);

    // Landing override để Spawner ép 2 điểm rơi cách nhau tối thiểu
    private bool   hasLandingOverride = false;
    private Vector2 landingOverride;

    public void SetLandingOverride(Vector2 landing)
    {
        hasLandingOverride   = true;
        landingOverride      = landing;
    }

    private void OnDisable()
    {
        seq?.Kill();
        spinLoop?.Kill();
        spinLoop = null;
        hasLandingOverride = false; // reset cho lần pool sau
    }

    /// <summary>
    /// anchoredStart/anchoredTarget: local trong Canvas.
    /// Gold xoay Y suốt; XP không xoay.
    /// Hiệu ứng: Pop(A) -> Hold(B) -> FlyToTarget thẳng (C) -> callback.
    /// </summary>
    public void Init(Vector2 anchoredStart, Vector2 anchoredTarget, RewardType type, Sprite sprite, Action<RewardType> callback)
    {
        // dọn cũ
        seq?.Kill();
        spinLoop?.Kill();
        spinLoop = null;

        rewardType = type;
        onArrived  = callback;

        if (icon && sprite) icon.sprite = sprite;

        // reset transform
        rect.anchoredPosition = anchoredStart;
        rect.localEulerAngles = Vector3.zero;
        transform.localScale  = initScale;

        if (icon)
        {
            var c = icon.color; c.a = 1f; icon.color = c;
        }

        // GOLD: xoay liên tục suốt quá trình
        if (rewardType == RewardType.Gold)
        {
            float revDuration = 360f / Mathf.Max(60f, goldSpinDegPerSec); // an toàn tránh chia 0
            spinLoop = rect
                .DOLocalRotate(new Vector3(0f, 360f, 0f), revDuration, RotateMode.FastBeyond360)
                .SetEase(Ease.Linear)
                .SetLoops(-1, LoopType.Incremental);
        }

        // điểm rơi (landing)
        Vector2 landing;
        if (hasLandingOverride)
        {
            landing = landingOverride;
        }
        else
        {
            Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
            float   r   = UnityEngine.Random.Range(popRadius * 0.4f, popRadius);
            landing     = anchoredStart + dir * r;
        }

        // điểm target có jitter nhỏ
        Vector2 finalTarget = anchoredTarget + UnityEngine.Random.insideUnitCircle * targetJitter;

        seq = DOTween.Sequence();

        // === Phase A: bật lên rồi rơi xuống tại chỗ ===
        seq.Append(rect.DOJumpAnchorPos(landing, popHeight, popJumps, popDuration)
                    .SetEase(Ease.OutQuad));

        // === Phase B: nằm chờ trên đất ===
        if (groundHold > 0f) seq.AppendInterval(groundHold);

        // === Phase C: bay THẲNG về icon ===
        seq.Append(rect.DOAnchorPos(finalTarget, flyTargetDuration).SetEase(flyEase));

        // Hoàn tất → cộng thưởng → ẩn + dừng xoay
        seq.OnComplete(() =>
        {
            try { onArrived?.Invoke(rewardType); } catch { }
            spinLoop?.Kill();
            spinLoop = null;
            HideStone();
            hasLandingOverride = false; // reset sau khi dùng xong
        });
    }

    private void HideStone()
    {
        var s2 = DOTween.Sequence();
        if (icon) s2.Append(icon.DOFade(0f, 0.18f));
        s2.Join(rect.DOScale(0.2f, 0.18f));
        s2.OnComplete(() => gameObject.SetActive(false));
    }
}

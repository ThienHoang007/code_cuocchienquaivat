using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections;

public class GoldMergaReward : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private Button pickButton;           // Button người chơi bấm
    [SerializeField] private TextMeshProUGUI amountText;  // (optional) hiển thị số

    [Header("Appear Animation")]
    [SerializeField] private float appearDuration = 0.2f;
    [SerializeField] private float appearScaleMultiplier = 1.2f; // phóng to rồi thu về
    [SerializeField] private Ease appearEase = Ease.OutBack;

    [Header("Fly Animation")]
    [SerializeField] private float flyDuration = 0.6f;
    [SerializeField] private Ease flyEase = Ease.OutCubic;

    [Header("Lifetime")]
    [SerializeField] private float lifeTime = 7f;           // tổng thời gian tồn tại
    [SerializeField] private float warningDuration = 1f;    // thời gian cuối để nháy mờ cảnh báo

    [Header("Fade Warning")]
    [SerializeField] private CanvasGroup canvasGroup;       // dùng để fade alpha
    [SerializeField] private float warningMinAlpha = 0.3f;  // alpha mờ nhất khi cảnh báo
    [SerializeField] private float warningFadeSpeed = 0.25f; // tốc độ nháy mờ (0.2–0.3 là ổn)

    private RectTransform rect;
    private Vector2 targetPos;
    private int amount;
    private bool isFlying;
    private Vector3 _baseScale;        // scale gốc của prefab

    private Coroutine lifeRoutine;

    [SerializeField] private AudioClip Sound_Collect;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        _baseScale = rect.localScale; // LƯU scale gốc, không assume (1,1,1)

        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        if (pickButton != null)
        {
            pickButton.onClick.RemoveAllListeners();
            pickButton.onClick.AddListener(OnClick);
        }
    }

    /// <summary>
    /// Khởi tạo mỗi lần spawn: đặt vị trí, target, số lượng gold merga.
    /// </summary>
    public void Init(Vector2 startPos, Vector2 targetPos, int amount)
    {
        this.targetPos = targetPos;
        this.amount    = amount;
        isFlying       = false;

        if (rect == null)
        {
            rect = GetComponent<RectTransform>();
            _baseScale = rect.localScale;
        }

        gameObject.SetActive(true);

        // Reset tween & coroutine cũ
        rect.DOKill();
        canvasGroup.DOKill();
        if (lifeRoutine != null)
        {
            StopCoroutine(lifeRoutine);
            lifeRoutine = null;
        }

        // Reset visual
        rect.anchoredPosition = startPos;
        rect.localScale       = _baseScale;
        canvasGroup.alpha     = 1f;

        if (amountText != null)
            amountText.text = amount.ToString();

        if (pickButton != null)
        {
            pickButton.onClick.RemoveAllListeners();
            pickButton.onClick.AddListener(OnClick);
        }

        // ---------- ANIMATION XUẤT HIỆN ----------
        rect.localScale = _baseScale * appearScaleMultiplier;
        rect
            .DOScale(_baseScale, appearDuration)
            .SetEase(appearEase);

        // ---------- BẮT ĐẦU ĐẾM THỜI GIAN SỐNG ----------
        if (lifeTime > 0f)
        {
            lifeRoutine = StartCoroutine(LifeTimer());
        }
    }

    private IEnumerator LifeTimer()
    {
        float warnDelay = Mathf.Max(0f, lifeTime - warningDuration);

        // Chờ tới lúc bắt đầu cảnh báo
        if (warnDelay > 0f)
            yield return new WaitForSeconds(warnDelay);

        if (isFlying) yield break; // người chơi đã bấm, đang bay, không cần cảnh báo

        // ---------- BẮT ĐẦU CẢNH BÁO: NHÁY MỜ ----------
        if (warningDuration > 0f)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 1f;

            // nháy alpha giữa 1 và warningMinAlpha
            canvasGroup
                .DOFade(warningMinAlpha, warningFadeSpeed)
                .SetLoops(-1, LoopType.Yoyo);

            // chờ hết thời gian cảnh báo
            yield return new WaitForSeconds(warningDuration);
        }

        if (isFlying) yield break; // nếu trong lúc cảnh báo người chơi bấm → không auto biến

        // HẾT GIỜ MÀ KHÔNG BẤM → tự biến mất
        AutoDespawn();
    }

    private void OnClick()
    {
        if (isFlying) return;
        isFlying = true;

        // dừng life timer & cảnh báo
        if (lifeRoutine != null)
        {
            StopCoroutine(lifeRoutine);
            lifeRoutine = null;
        }

        rect.DOKill();
        canvasGroup.DOKill();
        canvasGroup.alpha = 1f; // đảm bảo hiện rõ khi bay

        rect
            .DOAnchorPos(targetPos, flyDuration)
            .SetEase(flyEase)
            .OnComplete(OnArrived);

        SimpleAudio.Instance.PlaySFX(this.Sound_Collect);
    }

    private void OnArrived()
    {
        // Cộng Gold Merga vào GoldManager
        GoldManager.Instance.AddGoldMerga(amount);

        // Ẩn object
        AutoDespawn();
    }

    private void AutoDespawn()
    {
        rect.DOKill();
        canvasGroup.DOKill();
        canvasGroup.alpha = 1f;
        isFlying = false;
        gameObject.SetActive(false);
    }
}

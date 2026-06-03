using UnityEngine;
using DG.Tweening;

public class MapBossController : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject Boss;
    [SerializeField] private GameObject Slider_HealthyBarBoss;
    [SerializeField] private GameObject Slider_WaveBarController;
    [SerializeField] private GameObject notifycationBoss;
    [SerializeField] private GameObject warningTop;
    [SerializeField] private GameObject warningBotton;

    [Header("Slider Anim")]
    [SerializeField] private float sliderShowDuration = 0.25f;
    [SerializeField] private float sliderHideDuration = 0.18f;
    [SerializeField] private Ease sliderEaseShow = Ease.OutBack;
    [SerializeField] private Ease sliderEaseHide = Ease.InBack;
    [SerializeField] private float sliderShowStartScale = 0.0f;

    [Header("Notification Anim")]
    [SerializeField] private float notifyFadeInDuration = 0.25f;
    [SerializeField] private float notifyStayDuration = 1.2f;
    [SerializeField] private float notifyFadeOutDuration = 0.2f;
    [SerializeField] private Ease notifyEase = Ease.OutQuad;

    [Header("Warning Move (1 chiều đến khi tắt)")]
    [SerializeField] private float warningSpeedPxPerSec = 120f; // tốc độ px/giây (cố định)
    [SerializeField] private float warningStepDistance = 300f;  // mỗi “bước” đi xa thêm (tích lũy, không giật lùi)

    [Header("Sound")]
    [SerializeField] private AudioClip Sound_Warning;

    private Sequence _seqNotify;
    private Vector2 _topStart, _botStart;
    private Vector3 localScaleStart;
    void Awake()
    {
        localScaleStart = Slider_HealthyBarBoss.transform.localScale;
    }
    public void ShowBoss()
    {
        // Bật Boss và add vào CharacterManager
        Boss.SetActive(true);
        var e = Boss.GetComponent<Enemy>();
        if (e != null && !CharacterManager.Instance.enemies.Contains(e))
            CharacterManager.Instance.enemies.Add(e);

        // Ẩn Wave bar (scale-out), Hiện Boss HP bar (scale-in)
        ScaleHide(Slider_WaveBarController, sliderHideDuration, sliderEaseHide);
        ScaleShow(Slider_HealthyBarBoss, sliderShowDuration, sliderEaseShow, sliderShowStartScale);
    }

    public void HideBossUI()
    {
        // Ẩn Boss HP bar, Hiện lại Wave bar (nếu cần)
        ScaleHide(Slider_HealthyBarBoss, sliderHideDuration, sliderEaseHide);
        ScaleShow(Slider_WaveBarController, sliderShowDuration, sliderEaseShow, sliderShowStartScale);
    }

    public void ShowNotifycationBoss()
    {
        if (notifycationBoss == null) return;
        if (!Boss.activeSelf) return;

        var cg = notifycationBoss.GetComponent<CanvasGroup>();
        if (cg == null) cg = notifycationBoss.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        // Kill tween cũ
        _seqNotify?.Kill();
        notifycationBoss.transform.DOKill();
        warningTop?.transform.DOKill();
        warningBotton?.transform.DOKill();

        notifycationBoss.SetActive(true);

        var rtTop = warningTop ? warningTop.GetComponent<RectTransform>() : null;
        var rtBot = warningBotton ? warningBotton.GetComponent<RectTransform>() : null;

        // Lưu vị trí gốc để trả về khi tắt
        _topStart = rtTop ? rtTop.anchoredPosition : Vector2.zero;
        _botStart = rtBot ? rtBot.anchoredPosition : Vector2.zero;

        SimpleAudio.Instance.PlaySFX(Sound_Warning);

        // ===== Di chuyển 1 chiều, tốc độ cố định, đến khi tắt =====
        // Top: chạy sang PHẢI mãi
        if (rtTop)
        {
            rtTop.anchoredPosition = _topStart;
            // Mỗi loop đi thêm +warningStepDistance, không reset, tốc độ cố định (px/s)
            rtTop.DOAnchorPosX(+warningStepDistance, warningSpeedPxPerSec)
                 .SetRelative(true)                       // di chuyển theo delta
                 .SetLoops(-1, LoopType.Incremental)      // tích lũy, không quay về
                 .SetSpeedBased(true)                     // duration tính theo tốc độ px/s
                 .SetEase(Ease.Linear);                   // tốc độ đều
        }

        // Bottom: chạy sang TRÁI mãi
        if (rtBot)
        {
            rtBot.anchoredPosition = _botStart;
            rtBot.DOAnchorPosX(-warningStepDistance, warningSpeedPxPerSec)
                 .SetRelative(true)
                 .SetLoops(-1, LoopType.Incremental)
                 .SetSpeedBased(true)
                 .SetEase(Ease.Linear);
        }

        // ===== Fade in -> chờ -> fade out rồi tắt =====
        _seqNotify = DOTween.Sequence();
        _seqNotify.Append(cg.DOFade(1f, notifyFadeInDuration).SetEase(notifyEase));
        _seqNotify.AppendInterval(notifyStayDuration);
        _seqNotify.Append(cg.DOFade(0f, notifyFadeOutDuration).SetEase(notifyEase));

        _seqNotify.OnComplete(() =>
        {
            // Dừng chuyển động & trả vị trí về gốc để lần sau chạy đẹp
            if (rtTop) { rtTop.DOKill(); rtTop.anchoredPosition = _topStart; }
            if (rtBot) { rtBot.DOKill(); rtBot.anchoredPosition = _botStart; }
            notifycationBoss.SetActive(false);
        });
    }

    public void HideNotifycationBoss() // gọi nếu muốn tắt ngay lập tức
    {
        if (_seqNotify != null && _seqNotify.IsActive())
            _seqNotify.Kill(true); // trigger OnComplete
    }
    // Scale-in (không dùng CanvasGroup cho slider)
    private void ScaleShow(GameObject go, float duration, Ease ease, float startScale = 0f)
    {
        if (go == null) return;

        var t = go.transform;
        t.DOKill();

        // bảo đảm active + scale start
        go.SetActive(true);
        t.localScale = Vector3.zero;

        t.DOScale(new Vector3(.6f, .6f, .6f), duration)
            .SetEase(ease)
            .SetUpdate(false); // để theo Time.timeScale
    }

    // Scale-out rồi SetActive(false)
    private void ScaleHide(GameObject go, float duration, Ease ease)
    {
        if (go == null || !go.activeSelf) return;

        var t = go.transform;
        t.DOKill();

        t.DOScale(0f, duration)
            .SetEase(ease)
            .OnComplete(() => go.SetActive(false))
            .SetUpdate(false);
    }

    // Dọn dẹp khi disable
    private void OnDisable()
    {
        _seqNotify?.Kill();
        Slider_HealthyBarBoss?.transform.DOKill();
        Slider_WaveBarController?.transform.DOKill();
        warningTop?.transform.DOKill();
        warningBotton?.transform.DOKill();
        notifycationBoss?.transform.DOKill();
    }
}

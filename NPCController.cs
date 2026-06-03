using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

#if TMP_PRESENT
using TMPro;
#endif

public class NPCController : MonoBehaviour
{
    [Header("References (kéo thả trong Inspector)")]
    public Button triggerButton;          // Nút bạn đã có sẵn
    public RectTransform panel;           // Root RectTransform của popup
#if TMP_PRESENT
    public TextMeshProUGUI label;         // Text hiển thị nội dung
#else
    public Text label;                    // Dùng Text thường nếu không có TMP
#endif

    [Header("Nội dung")]
    [TextArea] public List<string> candidates = new List<string>()
    {
        "Phải gì ạ ?",
        "Phải chịu, đừng có kêu",
        "Hôm nay chơi vui nhé!",
        "Chào mừng đến với bình nguyên vô tận !",
        "Nạp đê bạn ơi",
        "Xem quảng cáo đi bạn",
        "Zê đoán đúng rồi"
    };

    [Header("Thời gian & Animation (DOTween)")]
    public float showDuration = 0.4f;     // thời gian hiện
    public float holdSeconds = 2.00f;     // giữ mở
    public float hideDuration = 0.4f;     // thời gian tắt
    public Ease easeIn = Ease.OutBack;
    public Ease easeOut = Ease.InBack;
    public bool useUnscaledTime = true;   // UI không bị ảnh hưởng Time.timeScale

    [Header("Scale")]
    public Vector3 shownScale = new Vector3(5,5,5);   // scale khi hiện (mặc định = 1,1,1)
    public Vector3 hiddenScale = Vector3.zero; // scale khi ẩn (0,0,0)

    [Header("Auto Show")]
    public bool autoShow = true;               // bật/tắt tự hiện
    public Vector2 autoIntervalRange = new Vector2(5f, 10f); // khoảng ngẫu nhiên (giây)

    private CanvasGroup cg;
    private Sequence seq;
    private bool busy = false;            // Đang show/hide -> ignore click
    private Coroutine autoCo;

    void Awake()
    {
        if (panel == null) panel = GetComponent<RectTransform>();

        // Bảo đảm có CanvasGroup để fade
        cg = panel.GetComponent<CanvasGroup>();
        if (cg == null) cg = panel.gameObject.AddComponent<CanvasGroup>();

        // Trạng thái ẩn ban đầu
        panel.gameObject.SetActive(false);
        panel.localScale = hiddenScale;
        cg.alpha = 0f;

#if TMP_PRESENT
        // Để hiển thị 1 dòng với "..."
        if (label != null)
        {
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }
#endif

        if (triggerButton != null)
            triggerButton.onClick.AddListener(OnClick);
    }

    void OnEnable()
    {
        StartAutoIfNeeded();
    }

    void OnDisable()
    {
        StopAuto();
    }

    void OnDestroy()
    {
        if (triggerButton != null)
            triggerButton.onClick.RemoveListener(OnClick);
        seq?.Kill();
        StopAuto();
    }

    private void OnClick()
    {
        if (busy) return; // đang mở -> bấm không làm gì
        TriggerRandomOnce(); // chung logic với auto
    }

    // ======= AUTO SHOW =======
    private void StartAutoIfNeeded()
    {
        if (!autoShow) return;
        if (autoCo != null) StopCoroutine(autoCo);
        autoCo = StartCoroutine(Co_AutoShow());
    }

    private void StopAuto()
    {
        if (autoCo != null)
        {
            StopCoroutine(autoCo);
            autoCo = null;
        }
    }

    private IEnumerator Co_AutoShow()
    {
        while (autoShow)
        {
            // Chờ nếu đang bận (đang show) để không chồng popup
            yield return new WaitUntil(() => !busy);

            // Chờ ngẫu nhiên từ 5–10s (hoặc theo autoIntervalRange)
            float wait = Random.Range(autoIntervalRange.x, autoIntervalRange.y);
            if (useUnscaledTime) yield return new WaitForSecondsRealtime(wait);
            else yield return new WaitForSeconds(wait);

            // Nếu vẫn rảnh thì show
            if (!busy) TriggerRandomOnce();
        }
    }

    // ======= CORE TRIGGER =======
    private void TriggerRandomOnce()
    {
        if (label == null || candidates == null || candidates.Count == 0) return;

        string msg = candidates[Random.Range(0, candidates.Count)];
        label.text = msg;

        ShowThenHide();
    }

    private void ShowThenHide()
    {
        busy = true;
        if (triggerButton) triggerButton.interactable = false;

        seq?.Kill();
        panel.gameObject.SetActive(true);
        panel.localScale = hiddenScale;
        cg.alpha = 0f;

        seq = DOTween.Sequence();
        if (useUnscaledTime) seq.SetUpdate(true);

        // Show
        seq.Append(cg.DOFade(1f, showDuration));
        seq.Join(panel.DOScale(shownScale, showDuration).SetEase(easeIn));

        // Hold
        seq.AppendInterval(holdSeconds);

        // Hide
        seq.Append(cg.DOFade(0f, hideDuration));
        seq.Join(panel.DOScale(hiddenScale, hideDuration).SetEase(easeOut));

        // Kết thúc: ẩn và mở khóa nút
        seq.OnComplete(() =>
        {
            panel.gameObject.SetActive(false);
            busy = false;
            if (triggerButton) triggerButton.interactable = true;
        });
    }
}

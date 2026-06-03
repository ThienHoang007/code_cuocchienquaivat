using UnityEngine;
using TMPro;
using DG.Tweening;

public class DamageText : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private TextMeshProUGUI damageLabel;

    [Header("Motion")]
    [SerializeField] private float duration = 1f;
    [SerializeField] private Ease moveEase = Ease.OutCubic;
    [SerializeField] private bool unscaledTime = true;

    [Tooltip("Nâng vị trí xuất hiện cao hơn localPos (UI local space)")]
    [SerializeField] private float spawnYOffset = 20f;

    [Tooltip("Quãng đường bay theo hướng chỉ định")]
    [SerializeField] private float moveDistance = 60f;

    [Header("Scale / Pop")]
    [SerializeField] private float startScale = 0.5f;   // nhỏ hơn bản trước
    [SerializeField] private float normalPop = .8f;
    [SerializeField] private float critPop   = 1.28f;
    [SerializeField] private float healPop   = 1.08f;
    [SerializeField] private float popTime   = 0.16f;
    [SerializeField] private Ease  popEase   = Ease.OutBack;

    [Header("Fade")]
    [SerializeField] private float fadeDelay = 0.15f;
    [SerializeField] private Ease  fadeEase  = Ease.InCubic;

    [Header("Colors")]
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color critColor   = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private Color healColor   = new Color(0.2f, 1f, 0.4f);

    private Sequence seq;
    private RectTransform rect;

    public enum DamageType { Normal, Crit, Heal }

    void Awake()
    {
        rect = GetComponent<RectTransform>();
    }

    // === API mới: cho hướng bay ===
    public void Play(int value, DamageType type, Vector3 localPos, Vector2 dir)
    {
        dir.y = Mathf.Abs(dir.y);

        // Reset
        seq?.Kill();
        damageLabel.alpha = 1f;
        rect.localScale = Vector3.one * startScale;

        // Set text + color + pop target
        damageLabel.text = value.ToString();
        float targetPop = normalPop;
        Color col = normalColor;

        switch (type)
        {
            case DamageType.Crit:
                col = critColor;
                targetPop = critPop;
                break;
            case DamageType.Heal:
                col = healColor;
                targetPop = healPop;
                break;
        }
        damageLabel.color = col;

        // Chuẩn hoá hướng
        Vector2 d = dir;
        if (d.sqrMagnitude < 1e-6f) d = Vector2.up;
        d.Normalize();

        // Vị trí spawn (nâng cao hơn một chút)
        Vector3 startPos = localPos + new Vector3(0f, spawnYOffset, 0f);
        rect.localPosition = startPos;

        // Mục tiêu bay theo hướng
        Vector3 targetPos = startPos + (Vector3)(d * moveDistance);

        // Sequence: pop -> move -> fade
        seq = DOTween.Sequence();

        // Pop-in nhỏ gọn
        seq.Join(rect.DOScale(targetPop, popTime).SetEase(popEase));

        // Bay theo hướng (thẳng, không lắc)
        var move = rect.DOLocalMove(targetPos, duration).SetEase(moveEase);

        // Fade out (có trễ để kịp đọc)
        var fade = damageLabel.DOFade(0f, Mathf.Max(0.05f, duration - fadeDelay))
                              .SetDelay(fadeDelay)
                              .SetEase(fadeEase);

        // Accent riêng
        if (type == DamageType.Crit)
        {
            seq.Insert(popTime * 0.6f,
                rect.DOPunchScale(Vector3.one * 0.16f, 0.22f, 6, 0.9f));
        }
        else if (type == DamageType.Heal)
        {
            move.SetEase(Ease.OutQuart);
        }

        // Gộp
        seq.Join(move)
           .Join(fade)
           .SetUpdate(unscaledTime)
           .OnComplete(() => gameObject.SetActive(false));
    }

    private void OnDisable()
    {
        seq?.Kill();
    }
}

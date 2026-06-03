using UnityEngine;
using DG.Tweening;

public class SpriteFadeLoop : MonoBehaviour
{
    [Header("Fade Settings")]
    [SerializeField] private float minAlpha = 0.5f;
    [SerializeField] private float maxAlpha = 1f;
    [SerializeField] private float fadeDuration = 1f;

    [Header("Scale Settings")]
    [SerializeField] private float scaleDuration = 0.4f;
    [SerializeField] private float startScale = 0.2f;

    private SpriteRenderer spriteRenderer;
    private Vector3 targetScale;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        targetScale = new Vector3(3.2f, 3.2f, 3.2f); // scale gốc = (1,1,1)
    }

    void OnEnable()
    {
        if (spriteRenderer == null) return;

        // Scale nhỏ lúc bật
        transform.localScale = Vector3.one * startScale;

        // Tween phóng to đến scale gốc
        DOTween.Kill(transform);
        transform.DOScale(targetScale, scaleDuration)
                 .SetEase(Ease.OutBack);

        // Reset alpha
        Color c = spriteRenderer.color;
        c.a = maxAlpha;
        spriteRenderer.color = c;

        // Fade loop
        DOTween.Kill(spriteRenderer);
        spriteRenderer.DOFade(minAlpha, fadeDuration)
            .SetLoops(-1, LoopType.Yoyo)
            .SetEase(Ease.InOutSine);
    }
    void OnDisable()
    {
        // Khi object bị tắt thì kill tween để ngừng hẳn
        DOTween.Kill(transform);
        DOTween.Kill(spriteRenderer);
    }
}

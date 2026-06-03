using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Transform))]
public class ScalePulseDOTween : MonoBehaviour
{
    [Header("Scale settings")]
    [Tooltip("Tỉ lệ ban đầu (local scale) nếu muốn override)")]
    public Vector3 fromScale = Vector3.one;
    [Tooltip("Tỉ lệ nhỏ/nhỏ nhất")]
    public Vector3 toScale = Vector3.one * 0.9f;

    [Header("Timing & loop")]
    public float duration = 0.6f;
    public bool pingPong = true; // nếu true sẽ to->from->to...
    public int loops = -1; // -1 = infinite
    public Ease ease = Ease.InOutSine;

    [Header("Behaviour")]
    public bool playOnAwake = true;
    public bool useLocalScale = true;
    public bool setStartScaleAtAwake = true;

    private Tween tween;

    void Awake()
    {
        if (setStartScaleAtAwake)
        {
            if (useLocalScale) transform.localScale = fromScale;
            else transform.lossyScale.Set(fromScale.x, fromScale.y, fromScale.z); // rarely used
        }
    }

    void OnEnable()
    {
        if (playOnAwake) Play();
    }

    void OnDisable()
    {
        Stop();
    }

    [ContextMenu("Play")]
    public void Play()
    {
        Stop();

        Vector3 start = fromScale;
        Vector3 end = toScale;

        // sử dụng localScale
        if (useLocalScale)
        {
            transform.localScale = start;
            tween = transform.DOScale(end, duration)
                             .SetEase(ease)
                             .SetLoops(loops, pingPong ? LoopType.Yoyo : LoopType.Restart);
        }
        else
        {
            // nếu cần scale toàn cục (hiếm khi dùng)
            tween = DOTween.To(() => transform.localScale, x => transform.localScale = x, end, duration)
                           .SetEase(ease)
                           .SetLoops(loops, pingPong ? LoopType.Yoyo : LoopType.Restart);
        }
    }

    [ContextMenu("Stop")]
    public void Stop()
    {
        if (tween != null && tween.IsActive())
        {
            tween.Kill();
            tween = null;
        }
    }

    // tiện ích: play once từ to->from hoặc from->to
    public void PlayOnce(bool fromTo = true)
    {
        Stop();
        Vector3 a = fromTo ? fromScale : toScale;
        Vector3 b = fromTo ? toScale : fromScale;
        transform.localScale = a;
        tween = transform.DOScale(b, duration).SetEase(ease);
    }
}

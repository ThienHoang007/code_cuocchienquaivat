using UnityEngine;
using DG.Tweening;

public class LineBarController : MonoBehaviour
{
    private Tweener _moveTween;

    public void MoveTo(Vector3 targetPos, float duration, Ease ease, System.Action onComplete)
    {
        _moveTween?.Kill();
        _moveTween = transform
            .DOMove(targetPos, duration)
            .SetEase(ease)
            .SetLink(gameObject)
            .OnComplete(() => onComplete?.Invoke());
    }

    public void ResetState()
    {
        _moveTween?.Kill();
        _moveTween = null;
    }

    private void OnDisable()
    {
        // Phòng trường hợp object bị disable giữa chừng
        _moveTween?.Kill();
        _moveTween = null;
    }
}

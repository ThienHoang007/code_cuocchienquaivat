using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

[Serializable]
public class SingleStep
{
    public RectTransform target;
    public float fromScale{ get; private set; } = 0f;
    public float toScale = 1f;
    public float duration { get; private set; } = 0.25f;
    public Ease ease { get; private set; } = Ease.OutBack;
    public bool fade{ get; private set; } = true;            // dùng CanvasGroup nếu có
    public float startNextAtPercent = .7f; // 0.7 = cho bước sau start khi đạt 70% thời lượng
}

[Serializable]
public class ListStep
{
    public List<RectTransform> items = new();
    public float fromScale { get; private set; } = 0f;
    public float toScale = 1f;
    public float durationEach{ get; private set; } = 0.25f;
    public float delayBetween { get; private set; } = 0.1f;   // t (delay giữa 2 item)
    public Ease ease { get; private set; } = Ease.OutBack;
    public bool fade { get; private set; } = true;            // mỗi item dùng CanvasGroup nếu có
    public float startNextAtPercent = .7f; // phần trăm thời lượng của cả nhóm
}

[Serializable]
public class StepEntry
{
    public enum Kind { Single, List }
    public Kind kind = Kind.Single;

    public SingleStep single;   // dùng nếu Kind = Single
    public ListStep list;       // dùng nếu Kind = List
}

public class PopupSequencer : MonoBehaviour
{
    [Header("Root Fade")]
    public CanvasGroup rootCanvas;
    public float rootFadeIn = 0.25f;

    [Header("Ordered Steps (from top to bottom)")]
    public List<StepEntry> steps = new();

    private Sequence seq;

    // ===== API =====
    public void Show()
    {
        gameObject.SetActive(true);
        seq?.Kill();

        if (rootCanvas != null) rootCanvas.alpha = 0f;
        ResetInitialStates();

        seq = DOTween.Sequence();
        if (rootCanvas != null) seq.Append(rootCanvas.DOFade(1f, rootFadeIn));

        float cursor = seq.Duration(false); // thời điểm hiện tại trên timeline của sequence

        // Duyệt từng step theo thứ tự bạn khai báo trong Inspector
        foreach (var entry in steps)
        {
            if (entry == null) continue;

            if (entry.kind == StepEntry.Kind.Single && entry.single != null && entry.single.target != null)
            {
                var s = entry.single;

                // Tween cho SINGLE
                // Đảm bảo CanvasGroup
                var cg = EnsureCanvasGroup(s.target, s.fade);
                if (s.fade && cg != null) cg.alpha = 0f;

                // Reset scale
                s.target.localScale = Vector3.one * s.fromScale;

                // Chèn tween tại thời điểm cursor
                seq.Insert(cursor, s.target.DOScale(s.toScale, s.duration).SetEase(s.ease));
                if (s.fade && cg != null)
                    seq.Insert(cursor, cg.DOFade(1f, Mathf.Min(0.3f, s.duration)));

                // Tính thời điểm start cho step kế tiếp theo phần trăm
                float nextStart = cursor + s.duration * Mathf.Clamp01(s.startNextAtPercent);
                cursor = nextStart; // bước sau sẽ bắt đầu ở đây (overlap)
            }
            else if (entry.kind == StepEntry.Kind.List && entry.list != null && entry.list.items != null && entry.list.items.Count > 0)
            {
                var g = entry.list;

                // Chuẩn bị các item
                float groupStart = cursor;
                for (int i = 0; i < g.items.Count; i++)
                {
                    var it = g.items[i];
                    if (it == null) continue;

                    var cg = EnsureCanvasGroup(it, g.fade);
                    if (g.fade && cg != null) cg.alpha = 0f;
                    it.localScale = Vector3.one * g.fromScale;

                    float start = groupStart + i * g.delayBetween;   // delay lần lượt giữa các item
                    seq.Insert(start, it.DOScale(g.toScale, g.durationEach).SetEase(g.ease));
                    if (g.fade && cg != null)
                        seq.Insert(start, cg.DOFade(1f, Mathf.Min(0.25f, g.durationEach)));
                }

                // Tổng thời lượng nhóm = thời điểm item cuối bắt đầu + durationEach
                float groupDuration = ((g.items.Count - 1) * g.delayBetween) + g.durationEach;
                float nextStart = groupStart + groupDuration * Mathf.Clamp01(g.startNextAtPercent);
                cursor = nextStart; // bước sau sẽ bắt đầu theo phần trăm tiến độ của cả nhóm
            }
        }

        // Có thể gắn OnComplete nếu cần
        // seq.OnComplete(() => Debug.Log("Popup animation finished"));
    }

    public void Hide(float fadeOutTime = 0.2f)
    {
        seq?.Kill();
        if (rootCanvas != null)
        {
            rootCanvas.DOFade(0f, fadeOutTime).OnComplete(() =>
            {
                gameObject.SetActive(false);
            });
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // ===== Helpers =====
    private void ResetInitialStates()
    {
        foreach (var entry in steps)
        {
            if (entry == null) continue;

            if (entry.kind == StepEntry.Kind.Single && entry.single != null && entry.single.target != null)
            {
                var s = entry.single;
                var cg = s.target.GetComponent<CanvasGroup>();
                if (s.fade && cg != null) cg.alpha = 0f;
                s.target.localScale = Vector3.one * s.fromScale;
            }
            else if (entry.kind == StepEntry.Kind.List && entry.list != null && entry.list.items != null)
            {
                var g = entry.list;
                foreach (var it in g.items)
                {
                    if (it == null) continue;
                    var cg = it.GetComponent<CanvasGroup>();
                    if (g.fade && cg != null) cg.alpha = 0f;
                    it.localScale = Vector3.one * g.fromScale;
                }
            }
        }
    }

    private CanvasGroup EnsureCanvasGroup(RectTransform t, bool need)
    {
        if (!need || t == null) return null;
        var cg = t.GetComponent<CanvasGroup>();
        if (cg == null) cg = t.gameObject.AddComponent<CanvasGroup>();
        return cg;
    }
}

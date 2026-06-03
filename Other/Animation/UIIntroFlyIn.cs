using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using DG.Tweening;
using System.Collections;
using System.Collections.Generic;

public class UIIntroFlyIn : MonoBehaviour
{
    [Header("UI Objects (kéo thả GameObject)")]
    public GameObject WaveBar, Invontory, ShopItem, ShopCharacter, Setting, Gold;

    [Header("Canvas gốc (để trống sẽ tự tìm)")]
    public Canvas rootCanvas;

    [Header("Timing")]
    [Range(0.1f, 2f)] public float durationTop = 0.6f;     // nhóm trên
    [Range(0.1f, 2f)] public float durationBottom = 0.65f;  // nhóm dưới

    [Header("Ease")]
    public Ease ease = Ease.OutBack;
    [Range(0.5f, 3f)] public float overshoot = 1.2f;

    [Header("Fade")]
    public bool fadeIn = true;
    [Range(0.05f, 1f)] public float fadeDuration = 0.25f;

    [Header("Options")]
    public bool ignoreTimeScale = true;         // chạy ngay cả khi timeScale=0
    public bool disableLayoutDuringAnim = true; // tắt layout trong lúc animate
    public float extraOffscreen = 120f;         // đẩy ra khỏi màn hình thêm chút

    private struct Item
    {
        public RectTransform rt;
        public Vector2 original;
        public bool fromTop;
        public CanvasGroup cg;
        public Behaviour[] layouts; // LayoutGroup, ContentSizeFitter (nếu có)
    }

    private readonly List<Item> itemsTop = new();     // WaveBar, Setting, Gold
    private readonly List<Item> itemsBottom = new();  // Invontory, ShopItem, ShopCharacter

    private Sequence seq;
    private RectTransform canvasRect;

    void Awake()
    {
        if (!rootCanvas) rootCanvas = GetComponentInParent<Canvas>();
        if (!rootCanvas) rootCanvas = FindObjectOfType<Canvas>();
        if (!rootCanvas)
        {
            Debug.LogWarning("[UIIntroFlyIn] Không tìm thấy Canvas gốc!");
            return;
        }
        canvasRect = rootCanvas.GetComponent<RectTransform>();

        Add(WaveBar, true);
        Add(Setting, true);
        Add(Gold, true);

        Add(Invontory, false);
        Add(ShopItem, false);
        Add(ShopCharacter, false);
    }

    void OnDisable()
    {
        seq?.Kill();
    }

    void Start()
    {
        // Đợi layout & Canvas cập nhật xong rồi mới tính vị trí gốc
        StartCoroutine(PlayAfterLayout());
    }

    IEnumerator PlayAfterLayout()
    {
        // chờ 1 frame để các LayoutGroup/ContentSizeFitter set xong
        yield return null;
        Canvas.ForceUpdateCanvases(); // đảm bảo đo kích thước canvas/rt chính xác

        // Cập nhật original & đặt vị trí off-screen đúng cho Screen Space - Camera
        float H = canvasRect.rect.height;
        PrepareGroup(itemsTop,    +H);
        PrepareGroup(itemsBottom, -H);

        // (tuỳ chọn) tắt layout để không bị kéo khi anim
        if (disableLayoutDuringAnim)
        {
            ToggleLayouts(itemsTop, false);
            ToggleLayouts(itemsBottom, false);
        }

        Play();

        // bật lại layout sau khi anim xong
        seq.OnComplete(() =>
        {
            if (disableLayoutDuringAnim)
            {
                ToggleLayouts(itemsTop, true);
                ToggleLayouts(itemsBottom, true);
            }
        });
    }

    void Play()
    {
        seq?.Kill();
        seq = DOTween.Sequence().SetUpdate(ignoreTimeScale);

        // Nhóm trên
        float delay = 0f;
        foreach (var it in itemsTop)
        {
            if (it.rt == null) continue;
            var t = it.rt.DOAnchorPos(it.original, durationTop)
                         .SetEase(ease, overshoot)
                         .SetUpdate(ignoreTimeScale);
            seq.Insert(delay, t);

            if (fadeIn && it.cg) seq.Insert(delay, it.cg.DOFade(1f, fadeDuration).SetUpdate(ignoreTimeScale));

        }

        // Nhóm dưới
        delay = 0f;
        foreach (var it in itemsBottom)
        {
            if (it.rt == null) continue;
            var t = it.rt.DOAnchorPos(it.original, durationBottom)
                         .SetEase(ease, overshoot)
                         .SetUpdate(ignoreTimeScale);
            seq.Insert(delay, t);

            if (fadeIn && it.cg) seq.Insert(delay, it.cg.DOFade(1f, fadeDuration).SetUpdate(ignoreTimeScale));
        }
    }

    // ================== helpers ==================

    void Add(GameObject go, bool fromTop)
    {
        if (!go) return;
        var rt = go.GetComponent<RectTransform>();
        if (!rt) return;

        var item = new Item
        {
            rt = rt,
            original = Vector2.zero, // sẽ cập nhật sau layout
            fromTop = fromTop,
            cg = null,
            layouts = GetLayouts(go)
        };

        if (fadeIn)
        {
            var cg = go.GetComponent<CanvasGroup>();
            if (!cg) cg = go.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            item.cg = cg;
        }

        if (fromTop) itemsTop.Add(item);
        else itemsBottom.Add(item);
    }

    void PrepareGroup(List<Item> group, float signHeight)
    {
        float travel = Mathf.Abs(signHeight) + extraOffscreen;

        for (int i = 0; i < group.Count; i++)
        {
            var it = group[i];

            // lấy lại vị trí gốc SAU khi layout xong
            it.original = it.rt.anchoredPosition;

            // đẩy ra ngoài màn hình theo trục Y (không phụ thuộc anchor vì là offset)
            var start = it.original + new Vector2(0f, Mathf.Sign(signHeight) * (travel + it.rt.rect.height));
            it.rt.anchoredPosition = start;

            group[i] = it;
        }
    }

    Behaviour[] GetLayouts(GameObject go)
    {
        var list = new List<Behaviour>();
        var lg = go.GetComponent<HorizontalOrVerticalLayoutGroup>();
        if (lg) list.Add(lg);
        var g = go.GetComponent<GridLayoutGroup>();
        if (g) list.Add(g);
        var fitter = go.GetComponent<ContentSizeFitter>();
        if (fitter) list.Add(fitter);
        return list.ToArray();
    }

    void ToggleLayouts(List<Item> group, bool enable)
    {
        foreach (var it in group)
        {
            if (it.layouts == null) continue;
            foreach (var b in it.layouts)
                if (b) b.enabled = enable;
        }

        if (enable) Canvas.ForceUpdateCanvases();
    }
}

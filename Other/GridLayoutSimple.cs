using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
[DisallowMultipleComponent]
public class GridLayoutResponsiveRef : MonoBehaviour
{
    public enum SpacingSource { Live, Reference }

    [Header("Grid")]
    [Min(1)] public int columns = 3;
    [Min(1)] public int rows = 2;

    [Header("Spacing (pixels)")]
    public float spacingX = 100f;   // giá trị đang chỉnh trên Inspector
    public float spacingY = 120f;

    [Header("Padding (pixels)")]
    public float paddingLeft = 0f;
    public float paddingRight = 0f;
    public float paddingTop = 0f;
    public float paddingBottom = 0f;

    [Header("Alignment")]
    public bool centerInParent = true;     // canh giữa grid trong vùng usable của cha
    public Vector2 startOffset = Vector2.zero; // dịch toàn bộ grid (sau canh giữa)

    [Header("Scaling Mode")]
    public bool uniformScale = true; // scale X=Y theo min(fx,fy)
    public float minScale = 0f;
    public float maxScale = 999f;

    [Header("Spacing Mode")]
    public SpacingSource spacingSource = SpacingSource.Live; // Live -> spacingX/Y hiện tại; Reference -> spacing gốc

    [Header("Editor")]
    public bool autoUpdateInEditor = true;

    // ===== Reference layout (captured) =====
    [System.Serializable]
    private class ItemRef { public Transform t; public Vector3 baseLocalScale; }

    // Kích thước usable gốc của cha (đã trừ padding) tại thời điểm SetAsReference
    [SerializeField] private Vector2 referenceUsableSize = Vector2.zero; // (W0,H0)
    [SerializeField] private float refSpacingX;
    [SerializeField] private float refSpacingY;
    [SerializeField] private Vector2 refStartOffset;
    [SerializeField] private List<ItemRef> itemRefs = new();

    private RectTransform ParentRT => transform as RectTransform;
    private Vector2 _lastParentSize;

    // ================== Unity Hooks ==================
    private void OnEnable()
    {
        if (referenceUsableSize == Vector2.zero) SetAsReference();
        ArrangeChildren();
    }

    private void OnTransformChildrenChanged()
    {
        SyncItemRefs();
        ArrangeChildren();
    }

    private void OnRectTransformDimensionsChange()
    {
        ArrangeChildren();
    }

    private void OnValidate()
    {
        if (!isActiveAndEnabled) return;
#if UNITY_EDITOR
        if (!Application.isPlaying && autoUpdateInEditor)
        {
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null) return;
                SyncItemRefs();
                ArrangeChildren();
                UnityEditor.SceneView.RepaintAll();
            };
        }
#endif
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (!autoUpdateInEditor) return;
        if (ParentRT)
        {
            var now = ParentRT.rect.size;
            if (now != _lastParentSize) ArrangeChildren();
        }
    }
#endif

    // ================== Reference Ops ==================
    [ContextMenu("Set As Reference")]
    public void SetAsReference()
    {
        if (!ParentRT) return;

        // Kích thước usable (đã trừ padding) làm mốc gốc
        var r = ParentRT.rect;
        float usableW = Mathf.Max(0f, r.width - paddingLeft - paddingRight);
        float usableH = Mathf.Max(0f, r.height - paddingTop - paddingBottom);
        referenceUsableSize = new Vector2(usableW, usableH);

        refSpacingX = spacingX;
        refSpacingY = spacingY;
        refStartOffset = startOffset;

        itemRefs.Clear();
        int n = transform.childCount;
        for (int i = 0; i < n; i++)
        {
            var t = transform.GetChild(i);
            itemRefs.Add(new ItemRef { t = t, baseLocalScale = t.localScale });
        }

        _lastParentSize = r.size;
    }

    [ContextMenu("Adopt Current Spacing As Reference")]
    private void AdoptCurrentSpacingAsReference()
    {
        refSpacingX = spacingX;
        refSpacingY = spacingY;
        ArrangeChildren();
    }

    private void SyncItemRefs()
    {
        var current = new HashSet<Transform>();
        int n = transform.childCount;
        for (int i = 0; i < n; i++) current.Add(transform.GetChild(i));

        // Xóa con đã bị remove
        itemRefs.RemoveAll(x => x == null || x.t == null || !current.Contains(x.t));

        // Thêm con mới (scale hiện tại được coi là base)
        for (int i = 0; i < n; i++)
        {
            var t = transform.GetChild(i);
            bool exists = itemRefs.Exists(x => x.t == t);
            if (!exists) itemRefs.Add(new ItemRef { t = t, baseLocalScale = t.localScale });
        }
    }

    // ================== Arrange ==================
    [ContextMenu("Force Refresh")]
    public void ForceRefresh()
    {
        SyncItemRefs();
        ArrangeChildren();
    }

    [ContextMenu("Arrange Children")]
    public void ArrangeChildren()
    {
        if (columns <= 0 || rows <= 0) return;
        if (!ParentRT || referenceUsableSize == Vector2.zero) return;

        var r = ParentRT.rect;
        _lastParentSize = r.size;

        // 1) Usable hiện tại (cha đã trừ padding)
        float usableW = Mathf.Max(0f, r.width - paddingLeft - paddingRight);
        float usableH = Mathf.Max(0f, r.height - paddingTop - paddingBottom);

        // 2) Tỉ lệ so với usable gốc
        float fx = referenceUsableSize.x <= 0f ? 1f : usableW / referenceUsableSize.x;
        float fy = referenceUsableSize.y <= 0f ? 1f : usableH / referenceUsableSize.y;

        float sX = uniformScale ? Mathf.Min(fx, fy) : fx;
        float sY = uniformScale ? Mathf.Min(fx, fy) : fy;
        sX = Mathf.Clamp(sX, minScale, maxScale);
        sY = Mathf.Clamp(sY, minScale, maxScale);

        // 3) Lấy spacing gốc theo chế độ
        float baseSpacingX = (spacingSource == SpacingSource.Live) ? spacingX : refSpacingX;
        float baseSpacingY = (spacingSource == SpacingSource.Live) ? spacingY : refSpacingY;

        // spacing sau khi scale theo tỉ lệ
        float useSpacingX = baseSpacingX * sX;
        float useSpacingY = baseSpacingY * sY;

        // 4) Cell gốc (tính từ usable gốc & spacing gốc)
        float refSpaceXSum = baseSpacingX * Mathf.Max(0, columns - 1);
        float refSpaceYSum = baseSpacingY * Mathf.Max(0, rows - 1);
        float cellW0 = (referenceUsableSize.x - refSpaceXSum) / columns;
        float cellH0 = (referenceUsableSize.y - refSpaceYSum) / rows;

        // cell sau khi scale
        float cellW = cellW0 * sX;
        float cellH = cellH0 * sY;

        // 5) Kích thước thật của grid
        float gridW = columns * cellW + (columns - 1) * useSpacingX;
        float gridH = rows * cellH + (rows - 1) * useSpacingY;

        // 6) Gốc toạ độ (top-left) trong local của cha
        float left = -r.width * ParentRT.pivot.x + paddingLeft;
        float top  =  r.height * (1f - ParentRT.pivot.y) - paddingTop;

        float startX = left;
        float startY = top;

        if (centerInParent)
        {
            float offsetX = (usableW - gridW) * 0.5f;
            float offsetY = -(usableH - gridH) * 0.5f;
            startX = left + offsetX;
            startY = top  + offsetY;
        }

        // 7) Offset theo tỉ lệ (dựa trên refStartOffset)
        Vector2 useOffset = new Vector2(refStartOffset.x * sX, refStartOffset.y * sY)
                            + startOffset; // cho phép dịch thêm “live” nếu muốn

        // 8) Đặt từng item: vị trí & scale
        int count = transform.childCount;
        for (int i = 0; i < count; i++)
        {
            var t = transform.GetChild(i);
            if (!t) continue;

            int col = i % columns;
            int row = i / columns;
            if (row >= rows) break;

            float x = startX + col * (cellW + useSpacingX) + cellW * 0.5f + useOffset.x;
            float y = startY - row * (cellH + useSpacingY) - cellH * 0.5f + useOffset.y;

            t.localPosition = new Vector3(x, y, t.localPosition.z);

            // scale = baseLocalScale (gốc) * s
            var refEntry = itemRefs.Find(e => e.t == t);
            var baseScale = refEntry != null ? refEntry.baseLocalScale : t.localScale;

            if (uniformScale)
            {
                float s = Mathf.Min(sX, sY);
                t.localScale = baseScale * s;
            }
            else
            {
                t.localScale = new Vector3(baseScale.x * sX, baseScale.y * sY, baseScale.z);
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class SquareGridLayout : LayoutGroup
{
    [Min(1)] public int rows = 7;     // số hàng
    [Min(1)] public int columns = 2;  // số cột
    public Vector2 spacing = Vector2.zero; // để 0 nếu không cần

    float cellSize;

    public override void CalculateLayoutInputHorizontal()
    {
        base.CalculateLayoutInputHorizontal();
        CalculateCellSize();
    }

    public override void CalculateLayoutInputVertical()
    {
        CalculateCellSize();
    }

    public override void SetLayoutHorizontal()
    {
        LayoutChildren();
    }

    public override void SetLayoutVertical()
    {
        LayoutChildren();
    }

    void CalculateCellSize()
    {
        var rect = rectTransform.rect;

        float availableW = rect.width  - padding.left - padding.right  - (columns - 1) * spacing.x;
        float availableH = rect.height - padding.top  - padding.bottom - (rows    - 1) * spacing.y;

        cellSize = Mathf.Floor(Mathf.Min(availableW / columns, availableH / rows));
        if (cellSize < 0) cellSize = 0;
    }

    void LayoutChildren()
    {
        for (int i = 0; i < rectChildren.Count; i++)
        {
            int row = i / columns;
            int col = i % columns;

            if (row >= rows) break; // quá sức chứa thì bỏ qua

            float x = padding.left + col * (cellSize + spacing.x);
            float y = padding.top  + row * (cellSize + spacing.y);

            SetChildAlongAxis(rectChildren[i], 0, x, cellSize); // X + width
            SetChildAlongAxis(rectChildren[i], 1, y, cellSize); // Y + height
        }
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        rows = Mathf.Max(1, rows);
        columns = Mathf.Max(1, columns);
        SetDirty();
    }
#endif

    protected override void OnEnable()
    {
        base.OnEnable();
        SetDirty();
    }
}

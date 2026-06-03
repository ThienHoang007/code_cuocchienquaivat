using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GridLayoutGroup))]
public class ResponsiveGrid : MonoBehaviour
{
    public int columns = 7; // số cột
    public int rows = 2;    // số hàng
    
    private GridLayoutGroup grid;
    private RectTransform rect;

    void Awake()
    {
        grid = GetComponent<GridLayoutGroup>();
        rect = GetComponent<RectTransform>();
        UpdateCellSize();
    }

    void Start()
    {
        UpdateCellSize();
    }

    private void UpdateCellSize()
    {
        float parentWidth = rect.rect.width;
        float parentHeight = rect.rect.height;

        // tổng spacing trên trục X, Y
        float totalSpacingX = grid.spacing.x * (columns - 1);
        float totalSpacingY = grid.spacing.y * (rows - 1);

        // chiều rộng/chiều cao khả dụng cho cell
        float availableWidth = parentWidth - totalSpacingX - grid.padding.left - grid.padding.right;
        float availableHeight = parentHeight - totalSpacingY - grid.padding.top - grid.padding.bottom;

        float cellWidth = availableWidth / columns;
        float cellHeight = availableHeight / rows;

        // Chọn kích thước nhỏ hơn để fit đều
        float cellSize = Mathf.Min(cellWidth, cellHeight);

        grid.cellSize = new Vector2(cellSize, cellSize);
    }
}

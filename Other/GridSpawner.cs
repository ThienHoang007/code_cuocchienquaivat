using UnityEngine;

public class GridSpawner : MonoBehaviour
{
    [Header("Prefab để spawn")]
    public GameObject prefab;

    [Header("Kích thước Grid")]
    public int rows = 5;     // số hàng
    public int cols = 7;     // số cột

    [Header("Khoảng cách giữa các ô (runtime có thể chỉnh)")]
    public float spacingX = 1.0f;
    public float spacingY = 1.0f;

    // Lưu lại các object đã tạo để reposition khi spacing thay đổi
    private GameObject[,] gridObjects;

    void Start()
    {
        GenerateGrid();
    }

    void Update()
    {
        // Cập nhật vị trí các ô khi spacing thay đổi
        UpdateGridPositions();
    }

    void GenerateGrid()
    {
        if (prefab == null)
        {
            Debug.LogError("Bạn chưa gán Prefab!");
            return;
        }

        gridObjects = new GameObject[rows, cols];

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                Vector3 spawnPos = new Vector3(col * spacingX, -row * spacingY, 0);

                // Spawn giữ nguyên góc prefab
                GameObject obj = Instantiate(prefab, spawnPos, prefab.transform.rotation);

                obj.transform.SetParent(this.transform);

                gridObjects[row, col] = obj;
            }
        }
    }

    void UpdateGridPositions()
    {
        if (gridObjects == null) return;

        for (int row = 0; row < rows; row++)
        {
            for (int col = 0; col < cols; col++)
            {
                if (gridObjects[row, col] != null)
                {
                    gridObjects[row, col].transform.localPosition = new Vector3(col * spacingX, -row * spacingY, 0);
                }
            }
        }
    }
}

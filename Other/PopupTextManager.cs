using UnityEngine;
using System.Collections.Generic;


/// <summary>
/// Quản lý pool & gọi popup text. 
/// Gắn script này vào 1 GameObject trong Canvas (Screen Space - Camera cũng ok).
/// Kéo thả: popupPrefab (một prefab chứa TextMeshProUGUI + CanvasGroup).
/// Gọi: PopupTextManager.Instance.Show("Túi đồ đã đầy!");
/// </summary>
public class PopupTextManager : MonoBehaviour
{
    public static PopupTextManager Instance { get; private set; }

    [Header("Prefab & Parent")]
    public PopupText popupPrefab;
    public RectTransform parent;                   // để trống sẽ tự lấy RectTransform của chính nó

    [Header("Pool")]
    public int preload = 8;                        // số lượng khởi tạo sẵn

    [Header("Vị trí mặc định (center +100)")]
    public Vector2 defaultStart = new(0f, 100f);   // anchoredPosition trung tâm +100 cao

    [Header("Chống đè chữ khi spam")]
    public float stackingOffsetY = 24f;            // mỗi popup mới lệch thêm Y
    public int maxStackTrack = 8;                  // chỉ dùng offset theo số active tối đa này

    private readonly Queue<PopupText> pool = new();
    private readonly List<PopupText> active = new();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (parent == null) parent = GetComponent<RectTransform>();
        if (popupPrefab == null)
        {
            Debug.LogError("[PopupTextManager] Chưa gán popupPrefab!");
            enabled = false; return;
        }

        for (int i = 0; i < preload; i++) pool.Enqueue(CreateOne());
    }

    private PopupText CreateOne()
    {
        var inst = Instantiate(popupPrefab, parent);
        inst.gameObject.SetActive(false);
        inst.Init(this);
        return inst;
    }

    private PopupText Get()
    {
        if (pool.Count == 0) pool.Enqueue(CreateOne());
        var pt = pool.Dequeue();
        active.Add(pt);
        pt.gameObject.SetActive(true);
        return pt;
    }

    internal void Recycle(PopupText pt)
    {
        active.Remove(pt);
        pt.gameObject.SetActive(false);
        pool.Enqueue(pt);
    }

    /// <summary>
    /// Hiện popup. Nếu không truyền startPos, mặc định (0,100) (giữa màn hình +100).
    /// </summary>
    public void Show(string message, Vector2? startPos = null)
    {
        var pt = Get();
        Vector2 start = startPos ?? defaultStart;

        // Lệch nhẹ theo số lượng đang active để hạn chế đè chữ khi spam liên tục
        int idx = Mathf.Clamp(active.Count - 1, 0, Mathf.Max(0, maxStackTrack));
        start.y += idx * stackingOffsetY;

        pt.Play(message, start);
    }

    /// <summary>
    /// Tiện: hiện popup từ worldPosition (convert sang anchoredPosition).
    /// Dùng khi bạn muốn popup xuất hiện ngay trên 1 object trong thế giới.
    /// </summary>
    public void ShowFromWorld(string message, Vector3 worldPos, Camera cam)
    {
        if (parent == null) parent = GetComponent<RectTransform>();
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, worldPos);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, cam, out Vector2 anchored);
        Show(message, anchored);
    }
}
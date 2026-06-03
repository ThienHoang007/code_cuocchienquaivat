using UnityEngine;
using System.Collections.Generic;

public class RewardStoneSpawner : Singleton<RewardStoneSpawner>
{
    [Header("Prefab + parent")]
    public GameObject prefabStone;
    public RectTransform stoneParent;

    [Header("Canvas + icons (Screen Space - Camera)")]
    public Canvas canvas;
    public RectTransform xpIcon;
    public RectTransform goldIcon;
    public Sprite xpSprite;
    public Sprite goldSprite;

    [Header("Drop layout")]
    [SerializeField] private float dropRadius    = 60f;  // bán kính rơi quanh điểm spawn
    [SerializeField] private float minSeparation = 27f;  // khoảng cách tối thiểu XP–Gold

    private List<GameObject> pool = new List<GameObject>();
    private RectTransform canvasRect;
    private Camera canvasCamera;

    // ===================== GOLD MERGA REWARD (NEW) =====================

    [Header("Gold Merga Reward")]
    public GameObject prefabGoldMerga;          // prefab viên gold merga (có Button)
    public RectTransform goldMergaTarget;       // điểm UI mà gold merga sẽ bay về (icon Merga trên HUD)

    private List<GameObject> mergaPool = new List<GameObject>(); // pool riêng cho gold merga

    // ===================================================================

    protected override void Awake()
    {
        base.Awake();
        if (canvas == null && stoneParent != null)
            canvas = stoneParent.GetComponentInParent<Canvas>();

        canvasRect   = canvas != null ? canvas.GetComponent<RectTransform>() : null;
        canvasCamera = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay) ? canvas.worldCamera : null;
        if (canvasCamera == null) canvasCamera = Camera.main;
    }

    private RewardStone GetStone()
    {
        return GameUtils.GetFromPool_2(prefabStone, pool, null, canvas.transform).GetComponent<RewardStone>();
    }

    public void SpawnRewards(Vector3 enemyWorldPos)
    {
        if (prefabStone == null || stoneParent == null || canvasRect == null) return;
        Camera cam = canvasCamera != null ? canvasCamera : Camera.main;
        if (cam == null) return;

        // vị trí spawn (anchored trong canvas)
        Vector2 anchoredSpawn = WorldToUISpace(enemyWorldPos, cam);

        // tính 2 điểm rơi tách biệt tối thiểu
        ComputeSeparatedLandings(anchoredSpawn, out Vector2 xpLanding, out Vector2 goldLanding);

        // target
        Vector2 xpTarget   = WorldToCanvasLocalPosition(xpIcon.position, cam);
        Vector2 goldTarget = WorldToCanvasLocalPosition(goldIcon.position, cam);

        // XP
        var stoneXP = GetStone();
        stoneXP.SetLandingOverride(xpLanding);
        stoneXP.Init(anchoredSpawn, xpTarget, RewardType.XP, xpSprite, OnStoneArrived);

        // GOLD
        var stoneGold = GetStone();
        stoneGold.SetLandingOverride(goldLanding);
        stoneGold.Init(anchoredSpawn, goldTarget, RewardType.Gold, goldSprite, OnStoneArrived);
    }

    private void ComputeSeparatedLandings(Vector2 basePos, out Vector2 xpLanding, out Vector2 goldLanding)
    {
        // chọn một hướng ngẫu nhiên, đặt 2 landing ở 2 phía đối xứng
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir.sqrMagnitude < 1e-4f) dir = Vector2.right;

        // bán kính thực dùng đảm bảo separation tối thiểu
        float radius = Mathf.Max(dropRadius, minSeparation * 0.5f);

        xpLanding   = basePos + dir * radius;
        goldLanding = basePos - dir * radius;
    }

    public Vector2 WorldToUISpace(Vector3 worldPosition, Camera camera)
    {
        Vector3 screenPoint = camera.WorldToScreenPoint(worldPosition);
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPoint,
            canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : camera,
            out localPoint);
        return localPoint;
    }

    private Vector2 WorldToCanvasLocalPosition(Vector3 worldPos, Camera cam)
    {
        Vector3 screenPoint = cam.WorldToScreenPoint(worldPos);
        if (screenPoint.z < 0f)
        {
            worldPos += cam.transform.forward * 0.5f;
            screenPoint = cam.WorldToScreenPoint(worldPos);
        }
        Vector2 localPoint;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, cam, out localPoint);
        return localPoint;
    }

    private void OnStoneArrived(RewardType type)
    {
        if (type == RewardType.Gold)
            GoldManager.Instance.AddGold(PlayerProgress.Instance.goldReward);
        else
            PlayerProgress.Instance.OnRewardCompalte();
    }

    // ===================== GOLD MERGA FUNCTIONS (NEW) =====================

    /// <summary>
    /// Lấy 1 object GoldMergaReward từ pool.
    /// </summary>
    private GoldMergaReward GetGoldMerga()
    {
        if (prefabGoldMerga == null) return null;

        var parent = canvas != null ? canvas.transform : transform;

        var go = GameUtils.GetFromPool_2(
            prefabGoldMerga,
            mergaPool,
            null,
            parent
        );

        return go.GetComponent<GoldMergaReward>();
    }

    /// <summary>
    /// Spawn 1 reward Gold Merga tại vị trí world của enemy,
    /// người chơi bấm vào sẽ bay về goldMergaTarget và cộng GoldMerga.
    /// </summary>
    public void SpawnGoldMerga(Vector3 enemyWorldPos, int amount)
    {
        if(!TryRollGoldMerga(GoldManager.Instance.CurrentGoldMerga)) return;
        if (prefabGoldMerga == null || goldMergaTarget == null || canvasRect == null) return;

        Camera cam = canvasCamera != null ? canvasCamera : Camera.main;
        if (cam == null) return;

        // vị trí spawn trong canvas (anchored)
        Vector2 spawnPos = WorldToUISpace(enemyWorldPos, cam);

        // vị trí target trong canvas (anchored)
        Vector2 targetPos = WorldToCanvasLocalPosition(goldMergaTarget.position, cam);

        var mergaReward = GetGoldMerga();
        if (mergaReward == null) return;

        mergaReward.Init(spawnPos, targetPos, amount);

        SimpleAudio.Instance.PlaySFX(GameManager.Instance.GoldMergaActive);
    }
    // Xác suất xuất hiện GoldMerga dựa trên số GoldMerga hiện có
private float GetGoldMergaSpawnChance(int currentGoldMerga)
{
    const float baseChance = 0.45f;   // 40%
    
    // Ngưỡng mềm: ở khoảng này trở lên thì tỉ lệ sẽ giảm về gần mức thấp nhất
    const int mergaSoftCap = 10;   // TUNE: bạn chỉnh số này theo design
    
    // Tỉ lệ 0..1: 0 = không có Merga, 1 = đạt hoặc vượt soft-cap
    float ratio = Mathf.Clamp01(currentGoldMerga / (float)mergaSoftCap);
    
    // factor: 1  -> khi ratio = 0  (ít Merga)
    //         0.1-> khi ratio = 1  (rất nhiều Merga)
    float minFactor = 0.1f; // TUNE: nếu muốn về 0 luôn thì cho = 0f
    float factor = Mathf.Lerp(1f, minFactor, ratio);
    
    float finalChance = baseChance * factor;
    return finalChance; // ví dụ: 0.4, 0.3, 0.12, ...
}

// Hàm roll random trả về true/false: có spawn GoldMerga hay không
private bool TryRollGoldMerga(int currentGoldMerga)
{
    float chance = GetGoldMergaSpawnChance(currentGoldMerga);
    // Random.value ∈ [0,1)
    return Random.value < chance;
}

}

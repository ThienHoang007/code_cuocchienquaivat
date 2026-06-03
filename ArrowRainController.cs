// ArrowRainController_Optimized.cs
using UnityEngine;
using System;
using System.Collections.Generic;

public class ArrowRainController : MonoBehaviour
{
    [Header("Pool & Prefabs")]
    [HideInInspector] public List<GameObject> list_Effects = new();
    [HideInInspector] public List<GameObject> list_Perfab = new();
    public GameObject effect;
    public GameObject arrowPrefab;

    [Header("Area")]
    public SpriteRenderer ellipseSprite;     // elip chọn mục tiêu
    public float circleAreaDamage = 1.5f;    // bán kính gây dmg khi chạm đất
    public LayerMask enemyLayer;             // set nếu Enemy có Collider2D
    [Tooltip("Số collider tối đa quét trong một lần nổ")]
    public int maxOverlap = 32;

    [Header("Rain Config")]
    [SerializeField] private int arrowCount = 50;
    public float spawnDistance = 10f;
    public float arrowSpeed = 15f;
    [Range(0f, 90f)] public float rainAngleDeg = 45f;
    public float minSpacing = 0.5f;          // khoảng cách tối thiểu giữa 2 điểm rơi

    [Header("Wave Random")]
    public int minPerWave = 1;
    public int maxPerWave = 3;               // số mũi / đợt (đã là inclusive)
    public float minDelay = 0.07f;
    public float maxDelay = 0.10f;

    // === Runtime state ===
    private int Attack;
    private Action<Enemy> arrowCollision;
    private int remainingToSpawn;
    private int activeCount;
    private float nextSpawnTimer;

    // Buffer / caches để tránh GC
    private readonly List<Vector2> points = new();     // điểm rơi
    private readonly List<int> indices = new();        // chu kỳ chỉ số points đã xáo trộn
    private int indexCursor = 0;

    private Collider2D[] overlapBuf;

    // Một mũi tên đang bay
    private struct ActiveArrow
    {
        public GameObject go;
        public Transform tf;
        public Vector2 target;
        public Vector2 vel;
        public bool alive;
    }

    private readonly List<ActiveArrow> arrows = new(128); // list tái sử dụng

    void Awake()
    {
        // Khởi tạo buffer overlap
        overlapBuf = new Collider2D[Mathf.Max(8, maxOverlap)];
    }

    void OnEnable()
    {
        BeginRain();
    }

    void OnDisable()
    {
        // dọn sạch mũi đang bay (trả về pool)
        for (int i = 0; i < arrows.Count; i++)
        {
            if (arrows[i].alive && arrows[i].go)
                arrows[i].go.SetActive(false);
        }
        arrows.Clear();
        points.Clear();
        indices.Clear();

        remainingToSpawn = 0;
        activeCount = 0;
        indexCursor = 0;
        nextSpawnTimer = 0f;
    }

    // === Public init APIs (giữ nguyên chữ ký của bạn) ===
    public void InitArrowRain(Action<Enemy> action, int arrowCount, Character character, List<GameObject> perfabs, List<GameObject> effects)
    {
        arrowCollision = action;
        this.arrowCount = arrowCount;
        this.Attack = (int)character.Attack;
        this.list_Perfab = perfabs;
        this.list_Effects = effects;
    }

    public void InitArrowRain(int Attack, int arrowCount, Action<Enemy> action, List<GameObject> perfabs, List<GameObject> effects)
    {
        this.Attack = Attack;
        this.arrowCount = arrowCount;
        arrowCollision = action;
        this.list_Perfab = perfabs;
        this.list_Effects = effects;
    }

    // === Main loop ===
    void Update()
    {
        if (remainingToSpawn > 0)
        {
            nextSpawnTimer -= Time.deltaTime;
            if (nextSpawnTimer <= 0f)
            {
                SpawnOneWave();
                // set delay đợt tiếp theo
                nextSpawnTimer = UnityEngine.Random.Range(minDelay, maxDelay);
            }
        }

        if (activeCount > 0)
            TickArrows();

        // tắt object nếu đã xong
        if (remainingToSpawn == 0 && activeCount == 0 && gameObject.activeSelf)
            gameObject.SetActive(false);
    }

    // === Setup & spawn ===
    private void BeginRain()
    {
        activeCount = 0;
        arrows.Clear();

        // Tính ellipse theo SpriteRenderer (giống logic cũ)
        Vector2 center = ellipseSprite.transform.position;
        Vector2 scale = ellipseSprite.transform.lossyScale;
        Bounds bounds = ellipseSprite.sprite.bounds;

        float a = bounds.extents.x * scale.x;
        float b = bounds.extents.y * scale.y;

        // tạo điểm rơi:
        GenerateRandomSpacedPoints(center, a, b, arrowCount, minSpacing, points);

        if (arrowCount <= 0 || points.Count == 0)
        {
            gameObject.SetActive(false);
            return;
        }

        // tạo chu kỳ chỉ số đã xáo trộn
        indices.Clear();
        for (int i = 0; i < points.Count; i++) indices.Add(i);
        FisherYates(indices);
        indexCursor = 0;

        remainingToSpawn = arrowCount;
        nextSpawnTimer = 0f; // spawn wave đầu ngay frame này
    }

    private void SpawnOneWave()
    {
        // số mũi trong đợt
        int waveCount = UnityEngine.Random.Range(minPerWave, maxPerWave + 1);
        if (waveCount > remainingToSpawn) waveCount = remainingToSpawn;

        // góc rơi → vector hướng rơi cố định
        float angleRad = rainAngleDeg * Mathf.Deg2Rad;
        Vector2 fallDir = new Vector2(Mathf.Sin(angleRad), -Mathf.Cos(angleRad));
        fallDir.Normalize();

        for (int k = 0; k < waveCount; k++)
        {
            if (indexCursor >= indices.Count)
            {
                // refill: xáo trộn lại để không cần remove/insert
                FisherYates(indices);
                indexCursor = 0;
            }

            int pointIdx = indices[indexCursor++];
            Vector2 targetPos = points[pointIdx];
            Vector2 spawnPos = targetPos - fallDir * spawnDistance;

            GameObject arrowObj = GameUtils.GetFromPool(
                arrowPrefab,
                list_Perfab,
                spawnPos,
                Quaternion.identity,
                null
            );

            // hướng bay & rotation ban đầu
            Vector2 dir = (targetPos - spawnPos).normalized;
            float zRot = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            arrowObj.transform.rotation = Quaternion.Euler(0, 0, zRot);

            // track arrow
            ActiveArrow a;
            a.go = arrowObj;
            a.tf = arrowObj.transform;
            a.target = targetPos;
            a.vel = dir * arrowSpeed;
            a.alive = true;

            arrows.Add(a);
            activeCount++;
            remainingToSpawn--;
        }
    }

    // === Move & hit ===
    private void TickArrows()
    {
        // dùng ngưỡng bình phương để tránh sqrt
        const float hitEps = 0.1f;
        float hitEpsSqr = hitEps * hitEps;
        float dt = Time.deltaTime;

        for (int i = 0; i < arrows.Count; i++)
        {
            if (!arrows[i].alive) continue;

            var a = arrows[i];

            // di chuyển
            Vector2 pos = a.tf.position;
            Vector2 toTarget = a.target - pos;
            float distSq = toTarget.sqrMagnitude;

            if (distSq > hitEpsSqr)
            {
                // bước di chuyển: clamp để tránh overshoot
                float step = arrowSpeed * dt;
                float dist = Mathf.Sqrt(distSq);
                float t = (dist <= step || dist == 0f) ? 1f : step / dist;
                pos = Vector2.Lerp(pos, a.target, t);
                a.tf.position = pos;
                arrows[i] = a;
                continue;
            }

            // === HIT ===
            OnArrowHit(a);
            a.alive = false;
            // trả về pool sau khi hit
            if (a.go) a.go.SetActive(false);
            arrows[i] = a;

            activeCount--;
        }
    }

    private void OnArrowHit(ActiveArrow a)
    {
        // vfx
        GameUtils.GetFromPool(
            effect,
            list_Effects,
            a.target,
            effect.transform.rotation,
            null
        );

        // fallback: duyệt list (như code gốc)
        foreach (var e in CharacterManager.Instance.enemies)
        {
            if (!e || !GameManager.Instance.isPlaying) continue;
            if ((e.transform.position - (Vector3)a.target).sqrMagnitude <= circleAreaDamage * circleAreaDamage)
            {
                e.OnTakeDamage(Attack * .4f, TypeDamage.Physical);
                arrowCollision?.Invoke(e);
            }
        }
    }

    // === Utils ===
    // Sinh điểm ngẫu nhiên trong ellipse, đảm bảo minDist, ghi thẳng vào 'outList' (tái sử dụng)
    private static void GenerateRandomSpacedPoints(Vector2 center, float a, float b, int count, float minDist, List<Vector2> outList)
    {
        outList.Clear();
        if (count <= 0 || a <= 0f || b <= 0f) return;

        float minDistSq = minDist * minDist;
        int attempts = 0;
        int maxAttempts = Mathf.Max(200, count * 50);

        while (outList.Count < count && attempts < maxAttempts)
        {
            attempts++;

            // phân phối đều diện tích
            float ang = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(UnityEngine.Random.value); // sqrt để đều theo diện tích
            float x = a * r * Mathf.Cos(ang);
            float y = b * r * Mathf.Sin(ang);
            Vector2 c = center + new Vector2(x, y);

            bool ok = true;
            // kiểm tra spacing nhanh bằng bình phương khoảng cách
            for (int i = 0; i < outList.Count; i++)
            {
                if ((outList[i] - c).sqrMagnitude < minDistSq) { ok = false; break; }
            }

            if (ok) outList.Add(c);
        }

        // nếu thiếu nhẹ vì minDist quá chặt, ta vẫn chấp nhận số điểm hiện có; không phát sinh vòng lặp vô hạn
    }

    // Xáo trộn in-place
    private static void FisherYates(List<int> arr)
    {
        for (int i = arr.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
    }
}

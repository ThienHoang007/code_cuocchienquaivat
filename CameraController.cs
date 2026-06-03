using UnityEngine;
using DG.Tweening;
using UnityEngine.SceneManagement;

public class CameraController : MonoBehaviour,IInitializable
{
    [Header("Follow Settings")]
    public float moveSensitivity = 0.01f; // độ nhạy kéo
    public float moveSmooth = 10f;        // tốc độ lerp

    [Header("Camera Limit")]
    public float minX = -5f;
    public float maxX = 5f;

    private Vector3 startPosition;
    private Vector3 targetPosition;

    private float startTouchX;
    private bool isDragging = false;

    private Tween moveTween;               // <— tween di chuyển hiện hành
    [HideInInspector] public bool isDrag = true;
    private string nameScene;
    public static CameraController Instance { get; private set; }

    public void Init()
    {
        Instance = this;

        startPosition = transform.position;
        targetPosition = startPosition;

        nameScene = SceneManager.GetActiveScene().name;
    }

    private void Update()
    {
        if (!isDrag || nameScene == "Boss" || nameScene == "Level") return; // bị khóa trong lúc tween move
        HandleTouchInput();

        // Move camera mượt theo targetPosition
        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSmooth);
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                startTouchX = touch.position.x;
                isDragging = true;
            }
            else if (touch.phase == TouchPhase.Moved && isDragging)
            {
                float deltaX = touch.position.x - startTouchX;
                startTouchX = touch.position.x;

                // Di chuyển và giới hạn trong minX - maxX
                targetPosition.x = Mathf.Clamp(
                    targetPosition.x - deltaX * moveSensitivity,
                    minX,
                    maxX
                );
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                isDragging = false;
            }
        }

#if UNITY_EDITOR
        // Hỗ trợ kéo bằng chuột trong Editor
        if (Input.GetMouseButtonDown(0))
        {
            startTouchX = Input.mousePosition.x;
            isDragging = true;
        }
        else if (Input.GetMouseButton(0) && isDragging)
        {
            float deltaX = Input.mousePosition.x - startTouchX;
            startTouchX = Input.mousePosition.x;

            targetPosition.x = Mathf.Clamp(
                targetPosition.x - deltaX * moveSensitivity,
                minX,
                maxX
            );
        }
        else if (Input.GetMouseButtonUp(0))
        {
            isDragging = false;
        }
#endif
    }

    [Header("Defaults")]
    public float defaultShakeDuration = 0.30f;
    public float defaultShakeStrength = 1.0f;   // hệ số tổng để bạn scale nhanh
    public int   defaultShakeVibrato  = 16;     // dùng như tần số (Hz)

    [Header("Position amplitude (m/world units)")]
    public Vector2 posStrength = new Vector2(0.15f, 0.10f); // rung vừa
    public Vector2 maxOffset   = new Vector2(0.20f, 0.12f); // chặn biên độ tối đa

    [Header("Envelope (fade in/out mượt)")]
    public AnimationCurve envelope = AnimationCurve.EaseInOut(0, 1, 1, 0);

    [Header("Options")]
    public bool useLocal     = true;                 // rung theo local tránh drift
    public bool unscaledTime = true;                 // rung khi pause/slow-mo
    public Vector2 axisMask  = new Vector2(1f, 1f);  // đặt 0 để khóa trục (vd: chỉ X)

    private Tween   shakeTween;
    private Vector3 basePos;
    private float   baseRotZ; // giữ nguyên, KHÔNG thay đổi xoay

    // === Chỉ rung vị trí, không bao giờ đổi rotation ===
    public void ShakeCamera(float duration = .18f, float strength = .6f, int vibrato = 12)
    {
        if (shakeTween != null && shakeTween.IsActive())
        {
            shakeTween.Kill();
            ResetTransform();
        }

        if (duration <= 0) duration = defaultShakeDuration;
        if (strength <= 0) strength = defaultShakeStrength;
        if (vibrato  <= 0) vibrato  = defaultShakeVibrato;

        // snapshot gốc
        if (useLocal)
        {
            basePos  = transform.localPosition;
            baseRotZ = transform.localEulerAngles.z;
        }
        else
        {
            basePos  = transform.position;
            baseRotZ = transform.eulerAngles.z;
        }

        // hạt giống noise
        float seedX = Random.Range(0f, 1000f);
        float seedY = Random.Range(0f, 1000f);

        float tNow = 0f;
        shakeTween = DOTween
            .To(() => 0f, v => tNow = v, duration, duration)
            .SetEase(Ease.Linear)
            .SetUpdate(UpdateType.Normal, unscaledTime)
            .OnUpdate(() =>
            {
                float norm = Mathf.Clamp01(tNow / duration);
                float env  = envelope.Evaluate(norm) * strength;

                float t = (unscaledTime ? Time.unscaledTime : Time.time);
                float f = Mathf.Max(1f, vibrato);

                // Perlin mượt quanh 0
                float nx = (Mathf.PerlinNoise(seedX, t * f) - 0.5f) * 2f;
                float ny = (Mathf.PerlinNoise(seedY, t * f) - 0.5f) * 2f;

                // biên độ theo trục + envelope + scale
                Vector2 ofs = new Vector2(
                    nx * posStrength.x * env * axisMask.x,
                    ny * posStrength.y * env * axisMask.y
                );

                // chặn không cho đi quá xa (per-axis clamp)
                ofs.x = Mathf.Clamp(ofs.x, -maxOffset.x, maxOffset.x);
                ofs.y = Mathf.Clamp(ofs.y, -maxOffset.y, maxOffset.y);

                if (useLocal) transform.localPosition = basePos + (Vector3)ofs;
                else          transform.position      = basePos + (Vector3)ofs;

                // GIỮ XOAY NGUYÊN (không rung rotation)
                if (useLocal)
                {
                    var e = transform.localEulerAngles; e.z = baseRotZ; transform.localEulerAngles = e;
                }
                else
                {
                    var e = transform.eulerAngles; e.z = baseRotZ; transform.eulerAngles = e;
                }
            })
            .OnComplete(() =>
            {
                ResetTransform();
                shakeTween = null;
            });
    }

    private void ResetTransform()
    {
        if (useLocal)
        {
            transform.localPosition = basePos;
            var e = transform.localEulerAngles; e.z = baseRotZ; transform.localEulerAngles = e;
        }
        else
        {
            transform.position = basePos;
            var e = transform.eulerAngles; e.z = baseRotZ; transform.eulerAngles = e;
        }
    }
    /// <summary>
    /// Di chuyển camera đến vị trí X của Canvas đích (khóa kéo, kill tween cũ, đồng bộ targetPosition)
    /// </summary>
    public void MoveCameraToCanvas(Canvas targetCanvas, float duration = 1f, Ease ease = Ease.OutCubic)
    {
        if (targetCanvas == null) return;

        // 1) Tính đích & clamp
        float destX = Mathf.Clamp(targetCanvas.transform.position.x, minX, maxX);
        Vector3 dest = new Vector3(destX, transform.position.y, transform.position.z);

        // 2) Đồng bộ targetPosition ngay từ đầu để Update() không kéo ngược
        targetPosition = dest;

        // 3) Khóa input kéo trong lúc tween
        bool prevDrag = isDrag;
        isDrag = false;
        isDragging = false; // chặn HandleTouch đang kéo dở

        // 4) Kill tween cũ (nếu có) để chống chồng tween khi spam click
        if (moveTween != null && moveTween.IsActive())
            moveTween.Kill(false);

        // 5) Tạo tween mới
        moveTween = transform.DOMoveX(destX, duration)
            .SetEase(ease)
            .SetUpdate(UpdateType.Normal, false)
            .OnComplete(() =>
            {
                // Chốt vị trí & mở khóa kéo
                transform.position = dest;
                targetPosition = dest; // giữ đồng bộ
                isDrag = prevDrag;
                moveTween = null;
            })
            .OnKill(() =>
            {
                // Nếu bị kill giữa chừng, đảm bảo không để isDrag bị tắt vĩnh viễn
                if (!isDrag) isDrag = prevDrag;
            });
    }
}

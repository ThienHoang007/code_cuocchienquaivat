using UnityEngine;
using DG.Tweening;

[DisallowMultipleComponent]
public class HoverBob : MonoBehaviour
{
    [Header("Hover Settings")]
    [Tooltip("Biên độ (đơn vị theo local)")]
    public float amplitude = 10f;
    [Tooltip("Chu kỳ đi hết lên hoặc xuống (nửa chu kỳ)")]
    public float halfPeriod = 0.8f;
    [Tooltip("Bắt đầu từ giữa biên độ để dao động đối xứng quanh vị trí gốc")]
    public bool centerOnStart = true;
    [Tooltip("Chạy cả khi Time.timeScale = 0")]
    public bool ignoreTimeScale = false;
    [Tooltip("Ngẫu nhiên pha ban đầu (tránh đồng bộ nhiều object)")]
    public bool randomizeStartPhase = true;

    Tween _t;
    Vector3 _startLocalPos;

    void Awake()
    {
        _startLocalPos = transform.localPosition;
    }

    void OnEnable()
    {
        Play();
    }

    public void Play()
    {
        // Dọn tween cũ nếu có
        _t?.Kill();

        // Đặt vị trí giữa biên độ để dao động đối xứng quanh _startLocalPos
        if (centerOnStart)
            transform.localPosition = _startLocalPos + new Vector3(0f, amplitude * 0.5f, 0f);
        else
            transform.localPosition = _startLocalPos;

        // Tạo tween lên/xuống nhẹ nhàng
        _t = transform
            .DOLocalMoveY(transform.localPosition.y - amplitude, halfPeriod)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetLink(gameObject, LinkBehaviour.KillOnDestroy); // tự kill khi object bị Destroy

        if (ignoreTimeScale) _t.SetUpdate(true);

        // Ngẫu nhiên pha để mỗi object không nhảy cùng lúc
        if (randomizeStartPhase)
        {
            float t = Random.Range(0f, 1f); // 0..1 trong vòng lặp
            _t.Goto(t * (halfPeriod), true);
        }
    }

    public void StopAndReset()
    {
        _t?.Kill();
        transform.localPosition = _startLocalPos;
    }

    void OnDisable()
    {
        // Kill và reset về vị trí gốc để tránh drift
        StopAndReset();
    }
}

using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(RectTransform))]
public class UIFloatBob : MonoBehaviour
{
    [Header("Bob settings (UI)")]
    [Tooltip("Biên độ theo trục Y (pixel UI)")]
    public float amplitude = 20f;

    [Tooltip("Thời gian đi từ base -> đỉnh (nửa chu kỳ)")]
    public float halfCycle = 0.9f;

    [Tooltip("Không bị ảnh hưởng bởi Time.timeScale")]
    public bool unscaledTime = false;

    [Tooltip("Random pha ban đầu để tránh đồng bộ")]
    public bool randomizePhase = true;

    private RectTransform _rect;
    private Sequence _seq;
    private float _baseY;

    void Awake()
    {
        _rect = (RectTransform)transform;
    }

    void OnEnable()
    {
        // GIỮ nguyên vị trí hiện tại làm tâm dao động (không snap)
        _baseY = _rect.anchoredPosition.y;
        StartTween();
    }

    void OnDisable()  => Kill();
    void OnDestroy()  => Kill();

    private void StartTween()
    {
        Kill();

        // Dao động: base -> (base + amp) -> (base - amp) -> lặp
        _seq = DOTween.Sequence()
            .Append(_rect.DOAnchorPosY(_baseY + amplitude, halfCycle).SetEase(Ease.InOutSine))
            .Append(_rect.DOAnchorPosY(_baseY - amplitude, halfCycle).SetEase(Ease.InOutSine))
            .SetLoops(-1, LoopType.Yoyo) // <--- đổi từ Restart sang Yoyo
            .SetAutoKill(false);

        if (unscaledTime) _seq.SetUpdate(true);

        if (randomizePhase)
        {
            float dur = _seq.Duration(false); // duration của 1 chu kỳ (không tính loops)
            _seq.Goto(Random.value * dur, true);
        }
    }

    private void Kill()
    {
        if (_seq != null && _seq.IsActive())
        {
            _seq.Kill();
            _seq = null;
        }
    }

    // Gọi hàm này nếu bạn vừa thay đổi vị trí UI bằng code và muốn lấy vị trí mới làm tâm dao động
    [ContextMenu("Reanchor Now")]
    public void ReanchorNow()
    {
        _baseY = _rect.anchoredPosition.y;
        StartTween();
    }

    void OnValidate()
    {
        if (halfCycle < 0.05f) halfCycle = 0.05f;
    }
}

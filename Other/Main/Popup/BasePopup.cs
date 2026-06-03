using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;

public class BasePopup : MonoBehaviour
{
    [Header("Config")]
    public PopupType popupType;
    public bool isFullScreen = false;   // nếu true thì bỏ animation
    public float animDuration = 0.3f;
    [Range(0.5f, 1f)] 
    public float scaleFactor = 0.7f; // scale bắt đầu = scaleTarget * scaleFactor

    [Header("UI Elements")]
    public Button closeButton;  // nút đóng popup (nếu có)

    private CanvasGroup canvasGroup;
    private Vector3 scaleTarget;    // scale gốc của prefab
    private Vector3 scaleStart;     // scale bắt đầu

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        // Lưu scale gốc và tính scale bắt đầu
        scaleTarget = transform.localScale;
        scaleStart = scaleTarget * scaleFactor;

        //gameObject.SetActive(false);
    }

    public void Show(Action action = null)
    {
        gameObject.SetActive(true);

        // reset tween nếu còn đang chạy
        DOTween.Kill(transform);
        DOTween.Kill(canvasGroup);

        if (isFullScreen)
        {
            canvasGroup.alpha = 1;
            transform.localScale = scaleTarget;
            return;
        }

        // Animation mở
        canvasGroup.alpha = 0;
        transform.localScale = scaleStart;
        canvasGroup.DOFade(1, animDuration);
        transform.DOScale(scaleTarget, animDuration).SetEase(Ease.OutBack).OnComplete(() => action?.Invoke());
    }

    public void Hide(Action action = null)
    {
        // reset tween nếu còn đang chạy
        DOTween.Kill(transform);
        DOTween.Kill(canvasGroup);

        if (isFullScreen)
        {
            gameObject.SetActive(false);
            return;
        }

        // Animation đóng
        canvasGroup.DOFade(0, animDuration);
        transform.DOScale(scaleStart, animDuration).SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                gameObject.SetActive(false);
                action?.Invoke();
            });
    }
}
public enum PopupType
{
    TableLevel,
    Hero,
    Shop,
    RemoveAds,
    DailyReward,
    Setting, 
    WatchAds
}
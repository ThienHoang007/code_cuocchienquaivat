using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class Island : MonoBehaviour,IInitializable
{
    public TypeIsland islandName;
    public IslandUI islandUI;
    private int totalLevels;
    [HideInInspector] public bool isUnlocked = false;

    [Header("UI References")]
    public Button islandButton;          // button trên world map
    public GameObject arrow;             // mũi tên chỉ vào đảo
    public TextMeshProUGUI progressText; // text "x - total"
    public Canvas canvas;                // canvas chứa UI đảo
    public Transform _PosNpc;

    [Header("Arrow Animation")]
    public float arrowMoveY = 10f;       // khoảng cách mũi tên nhảy lên
    public float animDuration = 0.7f;    // thời gian 1 lần nhảy
    public Ease easeType = Ease.Linear;

    private Vector3 arrowOriginalPos;
    private Tween arrowTween;

    void Awake()
    {
        if (arrow != null)
            arrowOriginalPos = arrow.transform.localPosition;

        islandButton.onClick.AddListener(() =>
        {
            SimpleAudio.Instance.PlaySFX(UIManager.Instance.UI_Button);
            Show();
        });
    }
    public void Show()
    {
        if (UIManager.Instance.currentPopup != null) return;
        islandUI.gameObject.SetActive(true);
        islandUI.OnActive();

        // Reset trạng thái ban đầu
        islandUI.transform.localScale = Vector3.one * 1.5f;
        islandUI.canvasGroup.alpha = 0f;

        // Hiệu ứng scale nhỏ dần + fade in
        Sequence seq = DOTween.Sequence();
        seq.Join(islandUI.transform.DOScale(islandUI.originScale, 0.35f).SetEase(Ease.OutBack));
        seq.Join(islandUI.canvasGroup.DOFade(1f, 0.3f));
    }
    public void Init()
    {
        totalLevels = islandUI.parentGridLevel.transform.childCount; 
        
        if (islandUI.island != null)
        {
            this.gameObject.SetActive(true);
            this.UpdateUI(islandUI.island.currentIsland, islandUI.island.currentLevel);
        }
        else this.gameObject.SetActive(false);
    }
    // ========== Update UI ==============
    public void UpdateUI(bool isCurrentIsland, int currentLevel)
    {
        if (canvas != null)
        {
            canvas.gameObject.SetActive(isUnlocked);
        }
        else return;

        if (progressText != null)
        {
            int clamped = Mathf.Clamp(currentLevel, 0, totalLevels);
            progressText.gameObject.SetActive(true);
            progressText.text = $"{clamped} - {totalLevels}";
        }

        // Mũi tên chỉ hiển thị khi là island hiện tại
        if (arrow != null)
        {
            arrow.SetActive(isCurrentIsland);

            if (isCurrentIsland)
            {
                UIManager.Instance.obj_npc.transform.position = this._PosNpc.position;
                PlayArrowAnim();
            }
            else
                StopArrowAnim();
        }
    }

    private void PlayArrowAnim()
    {
        if (arrow == null) return;
        if (arrowTween != null) arrowTween.Kill();

        // Lặp animation nhảy lên/xuống
        arrowTween = arrow.transform.DOLocalMoveY(arrowOriginalPos.y + arrowMoveY, animDuration)
                                   .SetEase(easeType)
                                   .SetLoops(-1, LoopType.Yoyo);
    }

    private void StopArrowAnim()
    {
        if (arrow == null) return;
        if (arrowTween != null) arrowTween.Kill();
        arrowTween = null;
        arrow.transform.localPosition = arrowOriginalPos; // reset vị trí
    }
}

public enum TypeIsland
{
    Lora,
    Veka,
    Niru,
    Sora,
    Tiru,
    Thap
}

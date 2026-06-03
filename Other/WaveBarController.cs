using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using System.Collections.Generic;

public class WaveBarController : Singleton<WaveBarController>
{
    public List<WaveIcon> waveIcons = new();
    public Color colorInSide, colorOutSide;
    public Color defaultInsideColor = Color.white;
    public Color defaultBorderColor = Color.white;
    public Color defaultColorConcect;

    public float stagger = 0.08f;
    public float animDuration = 0.25f;
    public float highlightExtra = 0.15f;
    public float highlightDuration = 0.2f;

    private int pageStartWave = 1;
    private int windowSize;
    private int iconsPerPage;              // <--- cố định sức chứa trang
    [HideInInspector] public int totalWaves;

    protected override void Awake() { base.Awake(); }

    void Start()
    {
        totalWaves  = GameManager.Instance.totalWaves;
        iconsPerPage = Mathf.Max(1, waveIcons.Count);                 // <---

        int remaining = Mathf.Max(0, totalWaves - (pageStartWave - 1));
        windowSize = Mathf.Min(iconsPerPage, remaining);

        PlayWaveIconsStaggered(windowSize);
        UpdateCurrentWave(1);
    }

    public void OnWaveCLear(int waveCurrent)   // (typo giữ nguyên tên hàm của bạn)
    {
        UpdateCurrentWave(waveCurrent);
    }

    public void PlayWaveIconsStaggered(int countWave)
    {
        if (waveIcons == null || waveIcons.Count == 0) return;

        int max = Mathf.Min(countWave, waveIcons.Count);
        if (max < 0) max = 0;

        // Ẩn tất cả trước
        foreach (var w in waveIcons)
        {
            if (w?.icon == null) continue;
            w.icon.SetActive(false);
        }

        for (int i = 0; i < max; i++)
        {
            var w = waveIcons[i];
            if (w?.icon == null) continue;

            w.icon.SetActive(true);

            var tr = w.icon.transform;
            tr.localScale = Vector3.zero;

            var cg = w.icon.GetComponent<CanvasGroup>();
            if (cg == null) cg = w.icon.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            float startDelay = i * stagger;

            tr.DOScale(Vector3.one, animDuration)                // <--- dùng biến trường
              .SetEase(Ease.OutBack)
              .SetDelay(startDelay)
              .SetTarget(tr);

            cg.DOFade(1f, animDuration)
              .SetDelay(startDelay)
              .SetTarget(cg);
        }
    }

    public void UpdateCurrentWave(int currentWave)
    {
        if (waveIcons == null || waveIcons.Count == 0) return;
        if (currentWave < 1) currentWave = 1;
        if (currentWave > totalWaves) currentWave = totalWaves;

        // TÍNH TRANG MỚI THEO SỨC CHỨA CỐ ĐỊNH (iconsPerPage), KHÔNG DÙNG windowSize
        int newPageStart = ((currentWave - 1) / iconsPerPage) * iconsPerPage + 1;
        bool pageChanged = newPageStart != pageStartWave;

        if (pageChanged)
        {
            pageStartWave = newPageStart;

            int remaining = Mathf.Max(0, totalWaves - (pageStartWave - 1));
            windowSize = Mathf.Min(iconsPerPage, remaining);     // có thể < iconsPerPage ở trang cuối

            // Reset/animate trang mới
            PlayWaveIconsStaggered(windowSize);

            // Set lại text & màu mặc định
            for (int i = 0; i < windowSize; i++)
            {
                var w = waveIcons[i];
                if (w == null) continue;
                int waveNumber = pageStartWave + i;

                if (w.textWave != null)   w.textWave.text = waveNumber.ToString();
                if (w.imgaeIcon != null)  w.imgaeIcon.color = defaultInsideColor;
                if (w.imgaeBorder != null)w.imgaeBorder.color = defaultBorderColor;
                if (w.connect != null)    w.connect.color = defaultColorConcect;

                if (w.imgaeIcon != null)  w.imgaeIcon.transform.localScale = Vector3.one;
            }
        }

        // Tô trạng thái completed / active / future
        for (int i = 0; i < windowSize; i++)
        {
            var w = waveIcons[i];
            if (w == null) continue;
            int waveNumber = pageStartWave + i;

            if (waveNumber < currentWave) // completed
            {
                if (w.imgaeIcon != null)   w.imgaeIcon.color = colorInSide;
                if (w.imgaeBorder != null) w.imgaeBorder.color = colorOutSide;
                if (w.connect != null)     w.connect.color = colorInSide;

                if (w.imgaeIcon != null)
                {
                    DOTween.Kill(w.imgaeIcon.transform);
                    w.imgaeIcon.transform.localScale = Vector3.one;
                }
            }
            else if (waveNumber == currentWave) // active
            {
                if (w.imgaeIcon != null)
                {
                    DOTween.Kill(w.imgaeIcon.transform);
                    float targetScale = 1f + highlightExtra;
                    w.imgaeIcon.transform
                        .DOScale(targetScale, highlightDuration)
                        .SetEase(Ease.OutBack)
                        .SetTarget(w.imgaeIcon.transform);
                }

                if (w.connect != null)
                {
                    w.connect.gameObject.SetActive(true);
                    w.connect.color = colorInSide;
                }

                if (w.imgaeIcon != null)   w.imgaeIcon.color = colorInSide;
                if (w.imgaeBorder != null) w.imgaeBorder.color = colorOutSide;
            }
            else // future
            {
                if (w.imgaeIcon != null)   w.imgaeIcon.color = defaultInsideColor;
                if (w.imgaeBorder != null) w.imgaeBorder.color = defaultBorderColor;
                if (w.connect != null)     w.connect.color = defaultColorConcect;

                if (w.imgaeIcon != null)
                {
                    DOTween.Kill(w.imgaeIcon.transform);
                    w.imgaeIcon.transform.localScale = Vector3.one;
                }
            }
        }
    }
}

[System.Serializable]
public class WaveIcon
{
    public GameObject icon;
    public Image imgaeIcon;
    public Image imgaeBorder;
    public TextMeshProUGUI textWave;
    public Image connect;
}

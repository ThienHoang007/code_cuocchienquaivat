using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Collections;
using TMPro;
using DG.Tweening;
using UnityEngine.Networking;
using System;
using UnityEngine.Purchasing; // 👈 THÊM DÒNG NÀY

public class BootstrapOpen : MonoBehaviour
{
    [Header("UI Loader")]
    public Slider progressBar;
    public TextMeshProUGUI percentText;

    [Header("Continue Button")]
    public Button continueButton;              // nút “Tap to Start/Continue”
    public CanvasGroup continueGroup;          // CanvasGroup gắn trên GameObject của nút

    [Header("Config")]
    public string nextScene = "Main";
    [Range(0.05f, 2f)] public float fadeIn = 0.2f;
    [Range(0.05f, 2f)] public float fadeOut = 0.2f;
    public float minShowTime = 1.0f;
    public float maxWaitAds = 6.0f;

    // Tỷ trọng tiến độ (tổng ≈ 1.0)
    const float WEIGHT_SCENE   = 0.65f;
    const float WEIGHT_ADS     = 0.25f;
    const float WEIGHT_VERSION = 0.10f;

    [Header("Blink FX (DOTween)")]
    [Range(0f, 1f)] public float blinkMinAlpha = 0.35f;
    [Range(0f, 1f)] public float blinkMaxAlpha = 1f;
    public float blinkDuration = 0.7f;

    [Header("Version Check")]
    [Tooltip("VD: https://raw.githubusercontent.com/<user>/<repo>/main/game_version.json")]
    public string latestVersionURL = "https://raw.githubusercontent.com/ThienHoang007/CuocChienQuaiVat_VersionCheck/refs/heads/main/game_version.json";
    [Tooltip("Link Play Store của app")]
    public string playStoreLink = "https://play.google.com/store/apps/details?id=com.ThienHoang.CatRun";
    [Tooltip("Timeout kiểm tra phiên bản (giây)")]
    public int versionRequestTimeout = 8;

    [Header("Update Popup (optional)")]
    public GameObject popupPanel;    // Panel thông báo update
    public TextMeshProUGUI popupMessageText;    // Nội dung
    public Button updateButton;      // Nút mở Store (bắt buộc nếu muốn hiện popup)

    [Header("SFX")]
    public AudioClip Sound_button;

    [Space(10)]
    [SerializeField] private AdsBuffer adsBuffer;

    // 🔹 THÊM: cấu hình IAP để restore
    [Header("IAP Restore")]
    [SerializeField] private string removeAdsProductId = "remove_ads";
    [SerializeField] private string wizardProductId    = "wizard";
    // Nếu cần dùng Data Manager để set Data.isRemoveAds, bạn có thể thêm:
    // [SerializeField] private GameDataManager dataManager;

    // runtime
    float _uiProgress;
    float _vel;
    private AsyncOperation _op;
    private bool _loopExit = false;
    private Tween _blinkTween;

    // Version check state
    private float _verProg = 0f;              // 0..1 cho thanh tiến độ
    private bool _verDone = false;            // đã xong (dù thành công hay fail)
    private bool _updateAvailable = false;    // có bản mới?
    private string _latestVersionStr = null;  // lưu phiên bản mới nhất (nếu có)

    private Data playerData;

    private void Awake()
    {
                playerData = SaveSystem.LoadData();

        // Init Ads buffer nếu có
        adsBuffer?.Init();

        // Ẩn popup update nếu có
        if (popupPanel) popupPanel.SetActive(false);
    }

    IEnumerator Start()
    {
        Application.targetFrameRate = 100;
        QualitySettings.vSyncCount = 0;

        // Ẩn nút chờ
        if (continueButton) continueButton.gameObject.SetActive(false);
        if (continueGroup)  continueGroup.alpha = 0f;

        // chờ 1 frame để UI chắc chắn hiện
        yield return null;

        // Bắt đầu tải scene (chưa kích hoạt)
        _op = SceneManager.LoadSceneAsync(nextScene, LoadSceneMode.Single);
        _op.allowSceneActivation = false;

        // Warm-up ads (nếu có)
        if (AdsBuffer.Instance != null)
            AdsBuffer.Instance.BeginWarmup();

        // Kick off kiểm tra phiên bản (song song)
        StartCoroutine(CheckVersion_Coroutine(latestVersionURL, versionRequestTimeout));

        float startTime    = Time.unscaledTime;
        float adsDeadline  = startTime + maxWaitAds;

        while (!_loopExit)
        {
            // 1) Scene progress (Unity báo 0..0.9 trước khi cho activate)
            float sceneProg = Mathf.Clamp01(_op.progress / 0.9f);

            // 2) Ads progress (0..1, mỗi loại 0.5)
            float adsHalf = 0f;
            if (AdsBuffer.Instance != null)
            {
                if (AdsBuffer.Instance.InterReady)  adsHalf += 0.5f;
                if (AdsBuffer.Instance.RewardReady) adsHalf += 0.5f;
            }
            if (Time.unscaledTime >= adsDeadline) adsHalf = 1f;

            // 3) Version progress
            float verProg = Mathf.Clamp01(_verProg);

            // Mix thành target
            float target = WEIGHT_SCENE * sceneProg
                         + WEIGHT_ADS   * adsHalf
                         + WEIGHT_VERSION * verProg;

            // Smooth UI
            _uiProgress = Mathf.SmoothDamp(_uiProgress, target, ref _vel, 0.15f);

            // UI hiển thị
            if (progressBar)  progressBar.value = _uiProgress;
            if (percentText)  percentText.text  = Mathf.RoundToInt(_uiProgress * 100f) + "%";

            // điều kiện “sẵn sàng”
            bool sceneReady = _op.progress >= 0.9f;
            bool adsReady   = (adsHalf >= 1f);
            bool verReady   = _verDone;  // đã kiểm tra xong (hoặc timeout)
            bool minShown   = (Time.unscaledTime - startTime) >= minShowTime;

            if (sceneReady && adsReady && verReady && _uiProgress >= 0.995f && minShown)
            {
                // Nếu có bản cập nhật mới -> show popup update
                if (_updateAvailable && popupPanel && popupMessageText && updateButton)
                {
                    ShowUpdatePopup(_latestVersionStr);
                }
                else
                {
                    // Không có update (hoặc thiếu tham chiếu popup) -> hiện nút Continue như cũ
                    ShowContinueButton();
                }
                _loopExit = true;   // thoát loop
            }

            yield return null;
        }
    }

    // ==================== VERSION CHECK ====================

    IEnumerator CheckVersion_Coroutine(string url, int timeoutSec)
    {
        _verProg = 0f;
        _verDone = false;
        _updateAvailable = false;
        _latestVersionStr = null;

        if (string.IsNullOrEmpty(url))
        {
            _verProg = 1f;
            _verDone = true;
            yield break;
        }

        UnityWebRequest www = UnityWebRequest.Get(url);
#if UNITY_2020_2_OR_NEWER
        www.timeout = Mathf.Max(1, timeoutSec);
#endif
        var op = www.SendWebRequest();

        float t0 = Time.unscaledTime;
        while (!op.isDone)
        {
            _verProg = Mathf.MoveTowards(_verProg, 0.6f, Time.unscaledDeltaTime * 0.75f);
            yield return null;
        }

        bool ok = (www.result == UnityWebRequest.Result.Success);
        string raw = ok ? www.downloadHandler.text : null;

        if (ok && !string.IsNullOrEmpty(raw))
        {
            string latest = ExtractVersionString(raw);
            if (!string.IsNullOrEmpty(latest))
            {
                string current = Application.version;
                try
                {
                    if (IsNewerVersion(latest, current))
                    {
                        _updateAvailable = true;
                        _latestVersionStr = latest;
                    }
                }
                catch (Exception)
                {
                    // nếu parse lỗi, coi như bỏ qua update
                }
            }
        }

        float fillStart = _verProg;
        float fillTime = 0.25f;
        float t = 0f;
        while (t < fillTime)
        {
            t += Time.unscaledDeltaTime;
            _verProg = Mathf.Lerp(fillStart, 1f, t / fillTime);
            yield return null;
        }
        _verProg = 1f;
        _verDone = true;
    }

    private string ExtractVersionString(string raw)
    {
        string txt = raw.Trim();

        if (!txt.StartsWith("{"))
        {
            if (txt.StartsWith("\"") && txt.EndsWith("\""))
                txt = txt.Substring(1, txt.Length - 2);
            return txt.Trim();
        }

        int key = txt.IndexOf("\"version\"", StringComparison.OrdinalIgnoreCase);
        if (key < 0) return null;
        int colon = txt.IndexOf(':', key);
        if (colon < 0) return null;

        string after = txt.Substring(colon + 1).Trim();

        if (after.StartsWith("\""))
        {
            int end = after.IndexOf("\"", 1);
            if (end > 1)
            {
                return after.Substring(1, end - 1).Trim();
            }
        }
        else
        {
            int cut = after.IndexOfAny(new char[] { ',', '}', '\n', '\r' });
            string val = (cut >= 0) ? after.Substring(0, cut) : after;
            return val.Trim();
        }
        return null;
    }

    private bool IsNewerVersion(string latest, string current)
    {
        var vLatest  = new System.Version(latest);
        var vCurrent = new System.Version(current);
        return vLatest > vCurrent;
    }

    // ==================== UI FLOW ====================

    void ShowContinueButton()
    {
        if (!continueButton || !continueGroup)
        {
            // thiếu tham chiếu → vào thẳng scene
            _op.allowSceneActivation = true;
            return;
        }

        if (progressBar) progressBar.gameObject.SetActive(false);

        continueButton.gameObject.SetActive(true);
        continueButton.interactable = true;
        continueGroup.alpha = blinkMinAlpha;

        _blinkTween?.Kill();
        _blinkTween = continueGroup
            .DOFade(blinkMaxAlpha, blinkDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);

        continueButton.onClick.RemoveListener(OnClickContinue);
        continueButton.onClick.AddListener(OnClickContinue);
    }

    void ShowUpdatePopup(string latestVersion)
    {
        if (progressBar) progressBar.gameObject.SetActive(false);
        if (continueButton) continueButton.gameObject.SetActive(false);
        _blinkTween?.Kill();
        if (continueGroup) continueGroup.alpha = 1f;

        if (!popupPanel || !popupMessageText || !updateButton)
        {
            ShowContinueButton();
            return;
        }

        popupMessageText.text = $"Đã có bản cập nhật {latestVersion}!\nNhấn để cập nhật ngay.";
        popupPanel.SetActive(true);

        updateButton.onClick.RemoveAllListeners();
        updateButton.onClick.AddListener(() =>
        {
            if (!string.IsNullOrEmpty(playStoreLink))
                Application.OpenURL(playStoreLink);
        });
    }

    void OnClickContinue()
    {
        if (continueButton) continueButton.interactable = false;

        _blinkTween?.Kill();
        if (continueGroup) continueGroup.alpha = 1f;

        // 👇 PLAY SFX (nếu có)
        if (Sound_button) SimpleAudio.Instance.PlaySFX(this.Sound_button);

        // 👇 Thay vì vào scene ngay, ta restore trước rồi mới allowSceneActivation
        StartCoroutine(RestoreAndEnterGame());
    }

    // 🔹 COROUTINE RESTORE + VÀO GAME
    private IEnumerator RestoreAndEnterGame()
    {
#if UNITY_IOS || UNITY_ANDROID
        var listener = CodelessIAPStoreListener.Instance;

        if (listener != null && listener.StoreController != null)
        {
            var controller = listener.StoreController;

            bool restoredAnything = false;

            // ===== REMOVE ADS =====
            var pRemove = controller.products.WithID(removeAdsProductId);
            if (pRemove != null && pRemove.hasReceipt)
            {
                // Nếu bạn có DataManager: GameDataManager.Instance.Data.isRemoveAds = true;
                if (adsBuffer != null)
                {
                    adsBuffer.ActivateRemoveAdsFromPurchase();

                    playerData.isRemoveAds = true;
                    SaveSystem.SaveData(playerData);
                }

                Debug.Log("[BootstrapOpen] Restore: remove_ads");
                restoredAnything = true;
            }

            // ===== WIZARD =====
            var pWizard = controller.products.WithID(wizardProductId);
            if (pWizard != null && pWizard.hasReceipt)
            {
                
                Data.CharacterData characterData = new Data.CharacterData(11, 1, 1, 100, 1700);
                
                playerData.characterDatas.Add(characterData);
                SaveSystem.SaveData(playerData);

                Debug.Log("[BootstrapOpen] Restore: wizard");
                restoredAnything = true;
            }

            // Nếu bạn có hệ thống save:
            // if (restoredAnything) GameDataManager.Instance.Save();
        }
        else
        {
            Debug.Log("[BootstrapOpen] Cannot restore: IAP not initialized or no listener.");
        }
#endif
        // Cho 1 frame cho chắc, rồi mới cho vào scene
        yield return null;

        _op.allowSceneActivation = true;
    }

    void OnDestroy()
    {
        _blinkTween?.Kill();
        _blinkTween = null;
    }
}

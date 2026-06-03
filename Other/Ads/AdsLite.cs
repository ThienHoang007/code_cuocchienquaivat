using System;
using UnityEngine;
#if UNITY_IOS || UNITY_ANDROID
using GoogleMobileAds.Api;
#endif

/// <summary>
/// Quản lý preload & hiển thị quảng cáo, có hỗ trợ tắt Interstitial khi isRemoveAds = true.
/// Không dùng PlayerPrefs, chỉ tương tác qua biến bool isRemoveAds (bạn quản lý trong Data).
/// </summary>
public class AdsBuffer : MonoBehaviour, IInitializable
{
    public static AdsBuffer Instance { get; private set; }

    [Header("Global")]
    // Cờ này sẽ được set từ Data của bạn (Data.isRemoveAds)
    public bool isRemoveAds = false;

#if UNITY_ANDROID
    public string interstitialId = "ca-app-pub-2909385668296781/8534309838";
    public string rewardedId    = "ca-app-pub-2909385668296781/1505867059";
#else
    public string interstitialId = "unused";
    public string rewardedId    = "unused";
#endif

#if UNITY_IOS || UNITY_ANDROID
    private InterstitialAd inter;
    private RewardedAd rewarded;
    private Data playerData;

    private bool interLoading;
    private bool rewardedLoading;
    private bool interShowing;
    private bool rewardedShowing;

    // ===== retry tracking =====
    private int interFailCount = 0;
    private int rewardFailCount = 0;
    private float interRetryDelay = 1f;
    private float rewardRetryDelay = 1f;
    private const int MAX_RETRY = 7; // Giới hạn retry mỗi định dạng
#endif

    private bool initialized = false;

    // =========================================================
    // ============ LIFE CYCLE / INIT ==========================
    // =========================================================
    public void Init()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Lúc này isRemoveAds = false (default)
        // Sau khi bạn load Data, hãy gọi:
        // AdsBuffer.Instance.SyncRemoveAdsFromData(yourData.isRemoveAds);
    }

    private void Start()
    {
#if UNITY_IOS || UNITY_ANDROID
        MobileAds.Initialize(_ =>
        {
            initialized = true;
            // Sau khi consent xong, bạn có thể gọi BeginWarmup() từ Bootstrap.
        });
#endif
    }

    private void Update()
    {
#if UNITY_IOS || UNITY_ANDROID
        // Nếu đã mua Remove Ads => không cần quản lý interstitial nữa
        if (isRemoveAds) return;

        bool online = Application.internetReachability != NetworkReachability.NotReachable;

        if (online)
        {
            if (interFailCount >= MAX_RETRY && !interLoading && !interShowing)
            {
                interFailCount = 0;
                PreloadInterstitial();
            }
            if (rewardFailCount >= MAX_RETRY && !rewardedLoading && !rewardedShowing)
            {
                rewardFailCount = 0;
                PreloadRewarded();
            }
        }
#endif
    }

    // =========================================================
    // ============ THUỘC TÍNH READY ===========================
    // =========================================================
    public bool InterReady
    {
        get
        {
#if UNITY_IOS || UNITY_ANDROID
            return inter != null && inter.CanShowAd();
#else
            return false;
#endif
        }
    }

    public bool RewardReady
    {
        get
        {
#if UNITY_IOS || UNITY_ANDROID
            return rewarded != null && rewarded.CanShowAd();
#else
            return false;
#endif
        }
    }

    // =========================================================
    // ============ API BÊN NGOÀI GỌI ==========================
    // =========================================================

    /// <summary>
    /// Gọi từ Bootstrap khi muốn bắt đầu tải trước quảng cáo.
    /// </summary>
    public void BeginWarmup()
    {
#if UNITY_IOS || UNITY_ANDROID
        if (!initialized) return;

        playerData = SaveSystem.LoadData();
        SyncRemoveAdsFromData(playerData.isRemoveAds);

        // Nếu đã mua Remove Ads => không preload interstitial nữa.
        if (!isRemoveAds)
        {
            PreloadInterstitial();
        }

        // Rewarded thường vẫn giữ, vì người chơi tự nguyện xem để nhận thưởng.
        PreloadRewarded();
#endif
    }

    /// <summary>
    /// Đồng bộ trạng thái Remove Ads từ Data (Data.isRemoveAds).
    /// Gọi hàm này NGAY SAU KHI bạn load Data.
    /// </summary>
    public void SyncRemoveAdsFromData(bool isRemovedInData)
    {
        if (isRemovedInData)
        {
            ApplyRemoveAdsFlag(true);
        }
        else
        {
            ApplyRemoveAdsFlag(false);
        }
    }

    /// <summary>
    /// Dùng khi IAP mua Remove Ads thành công:
    /// - Set cờ nội bộ.
    /// - Hủy interstitial đang giữ.
    /// LƯU Ý: Bạn vẫn phải set Data.isRemoveAds = true và Save Data ở nơi quản lý Data.
    /// </summary>
    public void ActivateRemoveAdsFromPurchase()
    {
        ApplyRemoveAdsFlag(true);
    }

    /// <summary>
    /// Hàm nội bộ, set flag và xử lý việc tắt interstitial nếu cần.
    /// </summary>
    private void ApplyRemoveAdsFlag(bool value)
    {
        isRemoveAds = value;

#if UNITY_IOS || UNITY_ANDROID
        if (isRemoveAds)
        {
            // Hủy interstitial hiện có và ngừng retry
            if (inter != null)
            {
                inter.Destroy();
                inter = null;
            }

            interLoading = false;
            interShowing = false;
            interFailCount = 0;
        }
#endif

        Debug.Log("[AdsBuffer] isRemoveAds = " + isRemoveAds);
    }

    // =========================================================
    // ============ HIỂN THỊ QUẢNG CÁO =========================
    // =========================================================

    public void ShowInterstitial(Action<bool> onShown = null)
    {
#if UNITY_IOS || UNITY_ANDROID
        // Đã mua Remove Ads => KHÔNG hiện interstitial
        if (isRemoveAds)
        {
            onShown?.Invoke(false);
            return;
        }

        if (inter != null && inter.CanShowAd() && !interShowing)
        {
            interShowing = true;
            inter.Show();
            onShown?.Invoke(true);
        }
        else
        {
            PreloadInterstitial();
            onShown?.Invoke(false);
        }
#else
        onShown?.Invoke(false);
#endif
    }

    public void ShowRewarded(Action onEarned, Action<bool> onShown = null)
    {
#if UNITY_IOS || UNITY_ANDROID
        // Thường Remove Ads KHÔNG xóa rewarded, vì đây là quảng cáo tự nguyện nhận thưởng.
        // Nếu bạn muốn xóa luôn rewarded khi mua Remove Ads, thêm:
        // if (isRemoveAds) { onShown?.Invoke(false); return; }

        if (rewarded != null && rewarded.CanShowAd() && !rewardedShowing)
        {
            rewardedShowing = true;
            rewarded.Show(_ =>
            {
                onEarned?.Invoke();
            });
            onShown?.Invoke(true);
        }
        else
        {
            PreloadRewarded();
            onShown?.Invoke(false);
        }
#else
        onShown?.Invoke(false);
#endif
    }

    // =========================================================
    // ============ PRELOAD INTERSTITIAL =======================
    // =========================================================
    private void PreloadInterstitial()
    {
#if UNITY_IOS || UNITY_ANDROID
        // Đã mua Remove Ads => không tải nữa
        if (isRemoveAds) return;

        if (interLoading || interShowing) return;
        if (inter != null && inter.CanShowAd()) return;
        if (interFailCount >= MAX_RETRY) return; // stop nếu vượt giới hạn

        interLoading = true;

        InterstitialAd.Load(interstitialId, new AdRequest(),
            (ad, error) =>
            {
                interLoading = false;

                inter?.Destroy();
                inter = null;

                if (error != null || ad == null)
                {
                    interFailCount++;
                    interRetryDelay = Mathf.Min(interRetryDelay * 2f, 30f); // backoff
                    Invoke(nameof(PreloadInterstitial), interRetryDelay);
                    return;
                }

                // reset state
                inter = ad;
                interFailCount = 0;
                interRetryDelay = 1f;

                inter.OnAdFullScreenContentClosed += () =>
                {
                    interShowing = false;
                    inter?.Destroy(); inter = null;
                    PreloadInterstitial();
                };
                inter.OnAdFullScreenContentFailed += _ =>
                {
                    interShowing = false;
                    inter?.Destroy(); inter = null;
                    PreloadInterstitial();
                };
            });
#endif
    }

    // =========================================================
    // ============ PRELOAD REWARDED ===========================
    // =========================================================
    private void PreloadRewarded()
    {
#if UNITY_IOS || UNITY_ANDROID
        if (rewardedLoading || rewardedShowing) return;
        if (rewarded != null && rewarded.CanShowAd()) return;
        if (rewardFailCount >= MAX_RETRY) return;

        rewardedLoading = true;

        RewardedAd.Load(rewardedId, new AdRequest(),
            (ad, error) =>
            {
                rewardedLoading = false;
                rewarded?.Destroy(); rewarded = null;

                if (error != null || ad == null)
                {
                    rewardFailCount++;
                    rewardRetryDelay = Mathf.Min(rewardRetryDelay * 2f, 30f);
                    Invoke(nameof(PreloadRewarded), rewardRetryDelay);
                    return;
                }

                rewarded = ad;
                rewardFailCount = 0;
                rewardRetryDelay = 1f;

                rewarded.OnAdFullScreenContentClosed += () =>
                {
                    rewardedShowing = false;
                    rewarded?.Destroy(); rewarded = null;
                    PreloadRewarded();
                };
                rewarded.OnAdFullScreenContentFailed += _ =>
                {
                    rewardedShowing = false;
                    rewarded?.Destroy(); rewarded = null;
                    PreloadRewarded();
                };
            });
#endif
    }
}

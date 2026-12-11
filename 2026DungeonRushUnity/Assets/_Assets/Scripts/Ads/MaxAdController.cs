using System;
using UnityEngine;
using UnityEngine.Events;

// Lớp SDK của MediationAds: quảng cáo có thưởng qua AppLovin MAX. Mọi chỗ gọi trong game chỉ dùng rewarded; interstitial
// chỉ làm dự phòng: rewarded chưa nạp xong mà interstitial có sẵn thì chiếu interstitial, xem xong vẫn tính như rewarded
// thành công (user chốt 2026-12-11, vì 412/440 lần bấm x2 thưởng offline báo chưa có quảng cáo). Banner chưa làm. Editor + bản Dev (DevBuild) không gọi SDK: giữ nguyên hành vi base (trả Finished ngay) để test.
public class MaxAdController : MediationAds
{
    private const string MSG_AD_NOT_READY = "Ad is not ready. Please try again later.";

    private static string AdUnit => MonetizationSettings.MAX_REWARDED_AD_UNIT;
    private static string InterAdUnit => MonetizationSettings.MAX_INTERSTITIAL_AD_UNIT;

    private int retryAttempt;
    private int interRetryAttempt;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
        Init();
    }

    public override void Init()
    {
        if (DevBuild.IsEnabled)
        {
            return;
        }

        if (string.IsNullOrEmpty(AdUnit))
        {
            DebugCustom.LogError("[MAX] MAX_REWARDED_AD_UNIT rỗng — không có quảng cáo.");
            return;
        }

        MaxSdkCallbacks.Rewarded.OnAdLoadedEvent += OnAdLoaded;
        MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent += OnAdLoadFailed;
        MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent += OnAdDisplayed;
        MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent += OnAdDisplayFailed;
        MaxSdkCallbacks.Rewarded.OnAdHiddenEvent += OnAdHidden;
        MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnAdReceivedReward;
        MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent += OnAdRevenuePaid;

        if (string.IsNullOrEmpty(InterAdUnit) == false)
        {
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent += OnInterLoaded;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent += OnInterLoadFailed;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterDisplayFailed;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent += OnInterHidden;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent += OnAdRevenuePaid;
        }

        MaxSdkCallbacks.OnSdkInitializedEvent += _ =>
        {
            LoadAd();
            LoadInter();
        };
        MaxSdk.InitializeSdk();
    }

    public override void ShowRewardedVideoAd(string placement, UnityAction<ShowResultADS> callback = null)
    {
        // Đã mua No Ads thì mọi chỗ đặt đều trao thưởng ngay, không phụ thuộc từng chỗ gọi tự kiểm tra.
        if (GameData.userData.shop.isNoAdsBought)
        {
            Analytics.LogAdSkippedNoAds(placement);
            callback?.Invoke(ShowResultADS.Finished);
            return;
        }

        // Ghi kết quả trước khi trao thưởng: chỗ gọi thường Save ngay trong callback, bộ đếm rewarded phải kịp vào save.
        string format = "rewarded";
        UnityAction<ShowResultADS> tracked = result =>
        {
            Analytics.LogAdResult(placement, result.ToString().ToLowerInvariant(), format);
            callback?.Invoke(result);
        };

        if (DevBuild.IsEnabled)
        {
            Analytics.LogAdRequest(placement, true);
            base.ShowRewardedVideoAd(placement, tracked);
            return;
        }

        bool isReady = string.IsNullOrEmpty(AdUnit) == false && MaxSdk.IsRewardedAdReady(AdUnit);
        Analytics.LogAdRequest(placement, isReady);
        AppsflyerHelper.SendShowReward(GameData.userData.player.playerLevel);

        if (isReady == false)
        {
            // Dự phòng: interstitial có sẵn thì chiếu thay, xem xong (đóng quảng cáo) là trao thưởng.
            if (string.IsNullOrEmpty(InterAdUnit) == false && MaxSdk.IsInterstitialReady(InterAdUnit))
            {
                format = "interstitial";
                isRewarded = false;
                rewardAdCallback = tracked;
                IsFullscreenShowing = true;
                AudioListener.pause = true;
                MaxSdk.ShowInterstitial(InterAdUnit, placement);
                return;
            }

            // Trả Failed để chỗ gọi không phát thưởng; lượt sau có thể đã nạp xong.
            UIManager.Instance.ShowToastMessage(MSG_AD_NOT_READY, isLocalize: false);
            tracked(ShowResultADS.Failed);
            return;
        }

        isRewarded = false;
        rewardAdCallback = tracked;
        IsFullscreenShowing = true;
        // Game chạy runInBackground nên nhạc không tự dừng khi quảng cáo che màn hình.
        AudioListener.pause = true;
        MaxSdk.ShowRewardedAd(AdUnit, placement);
    }

    private void LoadAd()
    {
        MaxSdk.LoadRewardedAd(AdUnit);
    }

    private void LoadInter()
    {
        if (string.IsNullOrEmpty(InterAdUnit) == false)
        {
            MaxSdk.LoadInterstitial(InterAdUnit);
        }
    }

    private void OnInterLoaded(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        interRetryAttempt = 0;
    }

    private void OnInterLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        interRetryAttempt++;
        DebugCustom.LogError("[MAX] Interstitial load failed: " + errorInfo.Code + " " + errorInfo.Message);
        Invoke(nameof(LoadInter), (float)Math.Pow(2, Math.Min(6, interRetryAttempt)));
    }

    private void OnInterDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
    {
        DebugCustom.LogError("[MAX] Interstitial display failed: " + errorInfo.Code + " " + errorInfo.Message);
        UIManager.Instance.ShowToastMessage(MSG_AD_NOT_READY, isLocalize: false);
        LoadInter();
        FinishFullscreen(ShowResultADS.Failed);
    }

    // Interstitial không có sự kiện nhận thưởng: đóng quảng cáo là tính xem xong.
    private void OnInterHidden(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        LoadInter();
        FinishFullscreen(ShowResultADS.Finished);
    }

    private void OnAdLoaded(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        retryAttempt = 0;
    }

    private void OnAdLoadFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
    {
        // AppLovin khuyên thử lại giãn dần, tối đa 64 giây.
        retryAttempt++;
        DebugCustom.LogError("[MAX] Rewarded load failed: " + errorInfo.Code + " " + errorInfo.Message);
        Invoke(nameof(LoadAd), (float)Math.Pow(2, Math.Min(6, retryAttempt)));

        // Chỉ lần hỏng đầu của một chuỗi: máy không có fill thử lại liên tục, bắn mỗi lần là ngập event.
        if (retryAttempt == 1)
        {
            FirebaseServices.LogEvent("ads_reward_load_fail");
        }
    }

    private void OnAdDisplayed(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        FirebaseServices.LogEvent("ads_reward_show_success");
        AppsflyerHelper.SendShowRewardSuccess(GameData.userData.player.playerLevel);
    }

    private void OnAdDisplayFailed(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
    {
        DebugCustom.LogError("[MAX] Rewarded display failed: " + errorInfo.Code + " " + errorInfo.Message);
        FirebaseServices.LogEvent("ads_reward_show_fail");
        UIManager.Instance.ShowToastMessage(MSG_AD_NOT_READY, isLocalize: false);
        FinishAd(ShowResultADS.Failed);
    }

    private void OnAdHidden(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        FinishAd(isRewarded ? ShowResultADS.Finished : ShowResultADS.Skipped);
    }

    private void OnAdReceivedReward(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
    {
        isRewarded = true;
        FirebaseServices.LogEvent("ads_reward_complete");
    }

    private void OnAdRevenuePaid(string adUnitId, MaxSdkBase.AdInfo adInfo)
    {
        if (adInfo == null || adInfo.Revenue <= 0)
        {
            return;
        }

        FirebaseServices.LogAdRevenue(adInfo.NetworkName, adInfo.AdUnitIdentifier, adInfo.AdFormat, adInfo.Revenue);
        AppsflyerHelper.LogAdRevenue(adInfo.NetworkName, adInfo.AdUnitIdentifier, adInfo.AdFormat, adInfo.Revenue);
    }

    private void FinishAd(ShowResultADS result)
    {
        LoadAd();
        FinishFullscreen(result);
    }

    private void FinishFullscreen(ShowResultADS result)
    {
        AudioListener.pause = false;
        IsFullscreenShowing = false;

        UnityAction<ShowResultADS> callback = rewardAdCallback;
        rewardAdCallback = null;
        isRewarded = false;
        callback?.Invoke(result);
    }
}

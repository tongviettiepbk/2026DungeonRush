using UnityEngine;

// Interstitial chen giữa (LỆCH GỐC — user yêu cầu 2026-12-11): chiếu khi bấm mở 1 tab dưới lobby hoặc bấm Sell/Equip
// ở popup New Item, tối đa 1 lần mỗi 180 giây. Chiếu được thì đếm lại từ đầu; chưa sẵn thì lần bấm sau thử tiếp.
// Đã mua No Ads hoặc chưa tới MIN_PLAYER_LEVEL thì không bao giờ chiếu.
public static class InterstitialPacing
{
    public const float COOLDOWN_SECONDS = 180f;
    // Level 5 trung vị ~21 phút chơi (ANALYSIS_2026-12-02); từ level 6 người chơi đã mở xong tab Pet/Dungeon và qua FTUE.
    public const int MIN_PLAYER_LEVEL = 6;

    // Mốc bắt đầu đếm: lúc mở game, sau đó là lúc chiếu xong inter gần nhất.
    private static float lastShownTime;

    public static void TryShow(string placement)
    {
        if (GameData.userData.shop.isNoAdsBought)
            return;
        if (GameData.userData.player.playerLevel < MIN_PLAYER_LEVEL)
            return;
        if (Time.realtimeSinceStartup - lastShownTime < COOLDOWN_SECONDS)
            return;
        if (MediationAds.Instance.IsFullscreenShowing)
            return;

        MediationAds.Instance.ShowInterstitialAd(placement, result =>
        {
            if (result == ShowResultADS.Finished)
                lastShownTime = Time.realtimeSinceStartup;
        });
    }
}

---
name: dungonrush-interstitial-pacing
description: Inter chen giữa (LỆCH GỐC 2026-12-11) — tab dưới + Sell/Equip popup New Item, giãn 180s, từ level 6 (user chốt), No Ads tắt; InterstitialPacing.cs
metadata:
  type: project
---

Inter chen giữa dựng 2026-12-11, LỆCH GỐC có chủ ý (user yêu cầu), đừng gỡ. Code ở `Scripts/Ads/InterstitialPacing.cs` + `MaxAdController.ShowInterstitialAd`.

- Trigger: bấm MỞ tab dưới lobby (UIMainLobby.OnClickTab) hoặc Sell/Equip ở UINewForgePopup.
- Giãn 180s, đếm từ lúc mở game; chỉ reset khi inter chiếu xong (Finished). Chưa nạp → bỏ qua im lặng, không toast.
- Bắt đầu từ playerLevel 6 — user CHỐT level 6 (lý do: lv5 trung vị ~21 phút, tab Pet mở lv5, qua FTUE).
- Mua No Ads → không hiện. Rewarded KHÔNG reset đồng hồ 180s (đã nêu, user chưa yêu cầu).
- Event `ad_inter_result` (placement tab_*/forge_sell/forge_equip, result finished/failed).
- Test edit mode 5 ca đạt; commit 49339635; chưa thử máy thật bản Product.

Liên quan [[dungonrush-monetization-sdk]], [[dungonrush-analytics]].

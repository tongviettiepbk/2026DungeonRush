---
name: dungonrush-monetization-sdk
description: IAP, MAX, AppsFlyer, Firebase Analytics/Crashlytics theo 2026RaceManager; mã sản phẩm tnt.*, verifypurchase đã deploy; chưa chạy máy thật; 31 gói IAP đã tạo trên Play 2026-11-14
metadata:
  type: project
---

Tích hợp 2026-11-04, đã commit 520b5d02 (2026-11-05). Lớp SDK kế thừa base, chỗ gọi cũ giữ nguyên: `MaxAdController : MediationAds`, `IapController : PurchaseController`, tạo trong `Root.Start`. Thêm `FirebaseServices`, `AppsflyerHelper`, `MonetizationSettings` (ô key) ở Scripts/Network. Compile qua cả Android lẫn iOS. Test Play qua batch 2026-11-04 đạt 24/24 trên fake store (mua, huỷ, phát lại đơn, UI lỗi sau khi trao, trả quyền NoAds); chưa chạy máy thật, chưa test quảng cáo thật.

Khác RaceManager có chủ ý:
- Không dùng define `MAX`: SDK luôn nằm trong project, bỏ được bẫy thiếu define.
- Chỉ rewarded, vì 7 chỗ gọi đều là rewarded. Không có AdMob riêng (App Open/native).
- Đơn phát lại trao theo mã sản phẩm qua `OnPurchased`, không mất hàng; sổ `grantedTransactionIds` chặn trao 2 lần. NoAds/BattlePass/LifetimeBoost là NonConsumable, được trả lại khi vào MainGame.

**Why:** user yêu cầu giống 2026RaceManager, phần nào có rồi thì bỏ qua. User chốt KHÔNG dùng Firebase Remote Config lúc này, cần thì tự thêm sau; đừng import lại.

**How to apply:**
- Đã điền 2026-11-04 (coi là của Android, user chưa nói rõ nền tảng): SDK key + AdMob App ID ở AppLovinSettings.asset; ad unit rewarded/inter + AppsFlyer dev key ở `MonetizationSettings`. Inter chỉ lưu ID, game chưa có chỗ gọi nên chưa code.
- Adapter MAX: đã chép 9 mạng từ RaceManager + Force Resolve 2026-11-04. Vungle bên RaceManager chỉ có iOS nên Android thực tế 8 mạng; muốn Liftoff trên Android thì cài qua Integration Manager.
- Build APK batch đạt 2026-11-04 (15 phút, 113 MB, arm64, ký debug): đủ MAX, 8 adapter, AppsFlyer, Billing, Analytics, Crashlytics; AdMob ID trong manifest; SDK key MAX nằm ở res json (applovin_settings), KHÔNG có trong manifest là đúng thiết kế 8.x. Chưa cài lên máy thật. Build sinh `.utmp/` chưa ignore, xoá hoặc thêm .gitignore.
- Consent flow đã bật 2026-11-05, TẠM dùng link /privacy + /terms của Racing Tycoon theo yêu cầu user; 2 trang ghi tên game + package Racing nên PHẢI thay trước khi phát hành. MAX bắt buộc Privacy URL khi bật flow, Terms tuỳ chọn. Còn phải tạo thông báo GDPR trong AdMob.
- Còn thiếu: keystore, link chính sách riêng của game.
- **Gói IAP Android ĐÃ TẠO trên Play 2026-11-14**: đủ 31 gói tnt.* (đúng catalog IapController, không có chestbundle_1/2), tất cả ACTIVE + legacyCompatible, giá theo StaticShopData.DEFAULT_PRICES, Mining $4.99/$19.99 (user chốt). Script `tools/iap/create_play_products.js <key> [--apply] [--only=sku]` (chạy lại chỉ tạo gói thiếu). App này Play CHẶN API cũ inappproducts ("Please migrate to the new publishing API") → phải dùng monetization.onetimeproducts (PATCH allowMissing + convertRegionPrices + batchUpdateStates activate). SA dùng: `iap-uploader@stickman-idle-rpg-zone` (key `~/Desktop/ios-cert/stickman-idle-rpg-zone-d9fa5671b83c.json`), đã cấp quyền app Dungeon = View app info + Manage store presence.
- Mã sản phẩm: tiền tố đổi `lootio.*` → `tnt.*` 2026-11-05 trong Assets/_Assets (DecodedData giữ nguyên làm reference). Bundle ID Android `com.zone.dungeon.duck.quack.slash`.
- Xác minh server: hàm `verifypurchase` (server/functions/src/iap.ts + iapVerify.ts) đã deploy prod 2026-11-05, client gọi trong `IapController.VerifyThenGrant` (chỉ Android, Editor và iOS trao thẳng). 2026-11-22: report IAP không lên vì mọi lần verify trên máy thật (19/11) bị 403 "Android Developer API disabled" → FailOrder, không trao, không bắn iap_success/AppsFlyer. Đã bật API ở project 970487268119 + mời SA compute vào app Dungeon Duck (dev account Tong Viet Tiep 8991375243590255272, 4 quyền). User muốn DÙNG CHUNG 1 SA cho mọi game, KHÔNG tạo SA mới → phương án: verifypurchase dùng key `appsflyer-iap@stickman-idle-rpg-zone` (đã đủ quyền tài chính ở app) qua Firebase secret `PLAY_SA_KEY` — code iap.ts + README server đã sửa, npm test OK, secret PLAY_SA_KEY đã nạp (version 1, user tự chạy 2026-11-22); user đã deploy verifypurchase 2026-11-22 (deploy/secrets bị auto mode chặn → user tự chạy); đã commit a0320a6a; APK trên store không cần build lại (chỉ sửa server); chưa có lượt mua thật nào sau deploy để xác nhận. Nếu bỏ phương án chung: bản deploy cũ dùng SA compute đã mời → chạy được không cần deploy. Firebase ĐÃ link Google Play 2026-11-22 (chỉ bật Google Analytics, 1/1 app; Crashlytics/App Distribution để tắt) → có doanh thu in_app_purchase. Khác RaceManager có chủ ý: đơn chưa khép + cùng uid hỏi lại vẫn `ok` (phản hồi mất giữa đường không làm mất hàng), uid khác → `invalid` (không khép, Google tự hoàn 3 ngày), đã khép → `duplicate`. Đường trả quyền NonConsumable ở `OnPurchasesFetched` CHƯA qua server.
- iOS còn thiếu Bundle ID, GoogleService-Info.plist, nút Restore.
- Bẫy: gói AppsFlyer `.unitypackage` kèm EDM 1.2.186, import là đè tệp khởi động của EDM 1.2.189 kể cả guid `.meta`. Import lại phải `git restore` thư mục `Assets/ExternalDependencyManager`. AppsFlyer đang là 6.17.81 trong Assets/, MAX 8.6.6, Unity IAP 5.4.4 (RaceManager là 6.18.1 / 8.6.2 / 5.4.2).

Liên quan [[dungonrush-mediation-ads]], [[dungonrush-shop-system]].

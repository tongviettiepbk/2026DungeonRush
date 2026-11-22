---
name: dungonrush-appsflyer-roi360
description: "ROI360 (doanh thu IAP trên AppsFlyer) cho Dungeon Duck — Play Console xong 2026-11-19, AppsFlyer CHƯA vì app chưa có trong zonedev9x, chờ user xin share"
metadata:
  node_type: memory
  type: project
  originSessionId: e4f89059-e2ec-4f5b-9517-7f32d2c82e43
  modified: 2026-11-19T13:21:54.326Z
---

Làm theo `~/.claude/playbooks/appsflyer-roi360/README.md` ngày 2026-11-19. Package `com.zone.dungeon.duck.quack.slash`, Play appId `4972185919959711942` (dev account GPLAY JSC, app đã Production).

ĐÃ XONG:
- Play Console: SA `appsflyer-iap@stickman-idle-rpg-zone` đã thêm app Dungeon Duck, đủ 4 permissions (View app info + View financial data + Manage orders and subscriptions), đã Save.
- Play Console → Monetization setup: RTDN bật, topic `projects/appsflyer-ars/topics/subscription-events`, nội dung = all one-time products (topic trước đó trống).
- AppsFlyer (zonedev9x, app được share vào 2026-11-19): bước 1 ROI360 ✓, bước 2 user upload key `stickman-idle-rpg-zone-87a27c0a6b2f.json` → Validate qua ngay ✓, bước 3 Send test notification → "Last notification received 11/19/2026 14:32 UTC" ✓, bước 4 Save and next ✓.
- Code game sẵn: `AppsflyerHelper.ValidateAndLogPurchase` gọi validateAndLog 1 lần/đơn trong `IapController`, không tự bắn af_purchase. Dev key ở `MonetizationSettings.APPSFLYER_DEV_KEY`.

CÒN DỞ (bước 5): build có AppsFlyer (BuildRelease, không DEV_BUILD vì DEV_BUILD tắt AppsFlyer) lên máy đăng nhập License Tester → mua 1 gói → AppsFlyer Settings → SDK Integration Tests → Live events thấy `af_purchase_sandbox_sdk` → Revenue settings bấm Test SDK implementation → Done. Trước phát hành: Validation Rules không chặn af_purchase.

**Why:** user muốn đo doanh thu IAP Android qua AppsFlyer ROI360.
**How to apply:** khi user đã mua thử trên máy thật, mở AppsFlyer Revenue settings → Dungeon Duck → Purchases & subscriptions → bước 5 Test SDK implementation → Done. Không cần làm lại bước 1–4.

Liên quan [[dungonrush-monetization-sdk]].

---
name: dungonrush-analytics
description: Hệ Firebase Analytics theo Racing đã gắn vào game; doc + query ở GDD/analytics; phương án tăng retention/IAP/ads ở GROWTH_PLAN.md
metadata:
  type: project
---

2026-11-05 đã port tracking của 2026RaceManager vào `Scripts/Analytics/` (Analytics, AnalyticsTracker, MonetizeStats, UaFunnel, AppsflyerAttribution) và gắn khắp game. Test Play qua batch đạt phần boot/phiên/tab/popup/rewarded/IAP/gem/loot/trận/phễu; chưa chạy máy thật, chưa thử event tính năng (clan, wing, cape, mastery...). Đã commit 9d44f195.

Tài liệu ở `GDD/analytics/`: TRACKING_PLAN.md, events.csv, queries/ (18 query, chưa chạy vì chưa có dataset, phải thay `analytics_XXXXXXXXX`), GROWTH_PLAN.md (phát hiện + phương án P0/P1/P2).

**Why:** user coi đây là phần cực kì quan trọng khi chạy game, cần đo để biết nên update gì cho retention, thời gian chơi, IAP, quảng cáo.

**How to apply:**
- Event mới: thêm dòng events.csv trước, gọi `Analytics.Log`. Tiền thì bọc `Analytics.Scope("lý_do")`, thiếu sẽ ra `unknown`.
- KHÔNG bắn event tên `purchase`: Firebase tự thu `in_app_purchase`, doanh thu sẽ trùng; dùng `iap_success` (không value).
- Mốc một lần lưu ở `profile.funnel.marks`, bộ đếm ở `profile.monetize`, đều đi cloud save. Game chưa phát hành nên không có bước bù save cũ.
- Không dựng `Parameter` trước khi SDK sẵn sàng (xem FirebaseServices), mọi lời gọi xếp hàng tối đa 200.
- Phương án có nhãn [LỆCH GỐC] phải được user duyệt theo [[dungonrush-follow-original-strict]].
- Còn phải làm trên console (user): kiểm tra đã liên kết GA, bật BigQuery Daily + Streaming, key event, custom dimension. Remote Config user chốt chưa dùng ([[dungonrush-monetization-sdk]]), A/B phụ thuộc quyết định này.

**Số thật đầu tiên 2026-12-02:** dataset `analytics_560508348` (US), báo cáo ở `GDD/analytics/ANALYSIS_2026-12-02.md` (đề xuất chờ user duyệt). Máy không có gcloud: chạy query qua BigQuery console bằng BROWSER TRONG APP (Claude_Browser, đã login tongviettiepbk — user chỉ định 2026-12-11; Chrome thật toàn tài khoản khác, hiện bảng điều khoản Cloud). Cách: `monaco.editor.getModels()[0].setValue(sql)`, click nút có text 'Run' bằng JS, chờ ~25s, click 'View results' cuối, tab JSON, đọc model monaco cuối cùng. Gói kết quả thành 1 ô `TO_JSON_STRING(STRUCT(...))` để đọc 1 lần. Bẫy: `screen_view` lưu tên màn ở `firebase_screen`; engagement nằm chủ yếu ở `screen_view` chứ không phải `user_engagement`; GROUP BY gọi UDF có subquery sẽ lỗi, phải bọc subquery; chỉ lấy người có `first_open`, loại thiết bị `48f842` (1 người Đức mua No Ads, chiếm nửa event); `loot_batch` gần như không bắn (chưa rõ lý do).

**Ads 2026-12-11 (22/11–11/12, 126 người):** 103/126 chưa xem ads nào; 1 máy VN `tUEcSF` = 140/268 lượt (nghi máy team); VN 237/268 lượt, ngoài VN 59 người chỉ 4 người xem. `app_info.version` luôn là "1" nên không tách được theo bản build.
- **Inter dự phòng (user chốt 2026-12-11):** rewarded chưa sẵn mà interstitial (a48993637a2eb643) có thì chiếu inter, đóng là tính rewarded xem xong; ad_rw_result có param `format` (rewarded/interstitial), `ad_rw_request.ready` vẫn là trạng thái rewarded. Chưa test máy thật.

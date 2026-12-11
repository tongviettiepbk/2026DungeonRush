---
name: dungonrush-no-loot-popup
description: Popup "Out of Loot Boxes" (UINoLootPopup) thay thông báo "Không đủ hộp loot" — danh sách nguồn kiếm rương + nút Go, dòng xem video lên đầu khi còn lượt; dựng 2026-12-11, chưa test Play
metadata:
  type: project
---

LỆCH GỐC có chủ ý (user chốt 2026-12-11, concept `tools/concept/no_loot`). Bấm Loot/Auto khi hết hộp → `UINoLootPopup.Show()` (ForgeUIController.ShowNotEnough).
- Thứ tự cố định 8 dòng (`LootSourceType`): Video (chỉ hiện khi `ShopService.GetRewardedChestRemaining() > 0`, chung 10 lượt/ngày với rương bay, nhận `GetLevelLootboxAmount` = 30+, user yêu cầu "còn lượt thì lên đầu") → Store → Boss Raid (dungeon DragonBoss, tên hiển thị đã đổi từ Dragon's Hoard) → Battle Pass → Level Up (ghi chú) → Offline (ghi chú) → Events (Boss Rush & PvP) → Clan War.
- Go: đóng popup rồi `lobby.OpenTab` / `lobby.OpenDungeon(DragonBoss)` (mở tab + popup dungeon) / `UIBattlePassPopup.Show`. Chưa mở = nút xám khoá "Lv N" (`UIMainLobby.GetTabUnlockLevel`, BP lv4), bấm toast Errors.UnlockAtLevel.
- Panel co theo số dòng đang hiện. Video: No Ads nhận luôn; chờ video xám "Loading..." + khoá đóng.
- Prefab `Resources/Prefabs/UI/UINoLootPopup` dựng bằng `NoLootPopupBuilder` (menu Tools/DungeonRush/Build No Loot Popup, chép khung UIMissingGemsPopup, chạy lại = dựng mới). 17 key `Popup.NoLoot.*` + `Common.Go` đủ 10 ngôn ngữ.
- Đã chụp edit mode khớp concept; CHƯA test Play.
Liên quan [[dungonrush-forge-auto-loot]], [[dungonrush-ui-concept-workflow]].

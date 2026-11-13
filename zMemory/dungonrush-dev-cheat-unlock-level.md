---
name: dungonrush-dev-cheat-unlock-level
description: Khoá theo level gom về FeatureUnlock.IsLevelReached; DevCheatPanel có công tắc mở khoá hết + chọn màn campaign/độ khó dungeon (2026-11-13)
metadata:
  type: project
---

Mọi chỗ khoá tính năng theo playerLevel (tab lobby, ô pet, Chat, Clan, Wing/Cape, Battle Pass, Enchantment, Dungeon, Events, Auto Loot, lọc substat, Boost, chest offer, mining offer, mốc Mastery hammer) gọi `FeatureUnlock.IsLevelReached(level)` (Scripts/Common/FeatureUnlock.cs). Code mới có khoá theo level thì cũng phải gọi hàm này, đừng so `playerLevel >=` trực tiếp.

Bản Editor + Dev: `FeatureUnlock.CheatUnlockAll` (PlayerPrefs `dev_cheat_unlock_all`, ngoài save) = bỏ qua khoá, KHÔNG sửa playerLevel. DevCheatPanel có: công tắc này, bộ chọn màn campaign (±1/±10/±100 level → stageIdCurrent, passedStageId giữ nguyên) + nút Vào màn, và chọn dungeon + độ khó (DungeonProgress.level) + Vào. Cố ý KHÔNG nối: trigger auto-offer (StarterPack/WeaponOffer), tutorial. Đã test Play + kiểm DLL Release sạch cheat; 2026-11-13 chưa commit.

**Why:** user cần test tính năng khoá + màn bất kỳ trên bản Dev. **How to apply:** [[dungonrush-android-release-build]] — tool dev bọc `UNITY_EDITOR || DEV_BUILD`.

using UnityEngine;

// Điểm kiểm tra chung "đã đủ playerLevel để mở tính năng chưa" — mọi chỗ khoá theo level (tab lobby, Pet, Chat,
// Events, Dungeon, Clan, Wing/Cape, Battle Pass, Enchantment, Auto Loot...) đều gọi IsLevelReached.
// Editor + bản Dev: công tắc CheatUnlockAll (bảng DevCheatPanel) bật thì mọi tính năng coi như đã mở —
// CHỈ bỏ qua điều kiện, KHÔNG sửa playerLevel / save. Bản Release không có công tắc này.
public static class FeatureUnlock
{
    public static bool IsLevelReached(int unlockPlayerLevel)
    {
#if UNITY_EDITOR || DEV_BUILD
        if (CheatUnlockAll)
            return true;
#endif
        return GameData.userData.player.playerLevel >= unlockPlayerLevel;
    }

#if UNITY_EDITOR || DEV_BUILD
    // Lưu PlayerPrefs riêng (không nằm trong save người chơi) để mở lại app vẫn giữ công tắc.
    private const string PREF_KEY = "dev_cheat_unlock_all";
    private static int cached = -1;

    public static bool CheatUnlockAll
    {
        get
        {
            if (cached < 0)
                cached = PlayerPrefs.GetInt(PREF_KEY, 0);
            return cached == 1;
        }
        set
        {
            cached = value ? 1 : 0;
            PlayerPrefs.SetInt(PREF_KEY, cached);
            PlayerPrefs.Save();
        }
    }
#endif
}

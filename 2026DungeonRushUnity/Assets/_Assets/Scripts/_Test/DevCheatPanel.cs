using UnityEngine;
using UnityEngine.SceneManagement;

// Bảng cheat bấm trên màn hình (Editor + bản Dev): trên điện thoại không có phím tắt L/V/O/K/F/P/W nên gom ra nút.
// Tự tạo khi chạy (không phải đặt vào scene). Ở MainGame bấm nút "Cheat" góc dưới-trái (cạnh "Đồ", "Boss").
// Mỗi nút gọi đúng hàm cheat của UIMainLobby / BaseMode như phím tắt, rồi lưu save ngay (máy thật hay bị tắt app ngang).
public class DevCheatPanel : MonoBehaviour
{
    public bool showPanel;

    private int pickLevel;                          // level campaign liên tục đang chọn (1 = Normal 1-1)
    private DungeonType pickDungeon = DungeonType.DragonBoss;
    private int pickDungeonLevel;                   // độ khó dungeon đang chọn (1 = 1-1)
    private GUIStyle richLabel;

#if UNITY_EDITOR || DEV_BUILD
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject go = new GameObject("DevCheatPanel");
        go.AddComponent<DevCheatPanel>();
        DontDestroyOnLoad(go);
    }

    private void OnGUI()
    {
        // Chỉ ở MainGame: ở Login chạm GameController.Instance sẽ tự tạo Singleton giả.
        if (SceneManager.GetActiveScene().name != StaticValue.SCENE_MAINGAME)
            return;
        if (GameData.userData == null)
            return;

        float scale = Screen.width / 540f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float height = Screen.height / scale;

        if (GUI.Button(new Rect(112, height - 34, 60, 30), showPanel ? "X" : "Cheat"))
        {
            showPanel = !showPanel;
            if (showPanel)
                ResetPicks();
        }

        if (showPanel == false)
            return;

        UIMainLobby lobby = FindAnyObjectByType<UIMainLobby>();
        GUILayout.BeginArea(new Rect(4, 60, 532, 190), GUI.skin.box);

        if (lobby == null)
        {
            GUILayout.Label("Không thấy UIMainLobby");
        }
        else
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+100 Loot")) Run(lobby.CheatAddLootTicket);
            if (GUILayout.Button("+2000 Vial")) Run(lobby.CheatAddVial);
            if (GUILayout.Button("+1000 Quặng")) Run(lobby.CheatAddOres);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1000 Cloak")) Run(lobby.CheatAddCloak);
            if (GUILayout.Button("Offline 2h")) Run(lobby.CheatOfflineEarning);
            if (GUILayout.Button("Mở hết pet")) Run(lobby.CheatUnlockAllPets);
            GUILayout.EndHorizontal();
        }

        BaseMode mode = GameController.Instance.mode;
        GUILayout.BeginHorizontal();
        GUI.enabled = mode != null;
        if (GUILayout.Button("Thắng trận")) mode.EndGame(true);
        if (GUILayout.Button("Thua trận")) mode.EndGame(false);
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        // Mở khoá hết: chỉ bỏ qua điều kiện level (FeatureUnlock), không đụng playerLevel / save.
        bool unlockAll = GUILayout.Toggle(FeatureUnlock.CheatUnlockAll, " Mở khoá hết tính năng (bỏ qua khoá level)");
        if (unlockAll != FeatureUnlock.CheatUnlockAll)
        {
            FeatureUnlock.CheatUnlockAll = unlockAll;
            if (lobby != null)
                lobby.Refresh();
        }

        DrawCampaignPicker();
        DrawDungeonPicker();

        GUILayout.EndArea();
    }

    // Chọn màn campaign theo level liên tục: ±1 màn, ±10 = 1 chương, ±100 = 1 Tier.
    private void DrawCampaignPicker()
    {
        if (richLabel == null)
            richLabel = new GUIStyle(GUI.skin.label) { richText = true, alignment = TextAnchor.MiddleCenter };

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("-100")) pickLevel -= 100;
        if (GUILayout.Button("-10")) pickLevel -= 10;
        if (GUILayout.Button("-1")) pickLevel -= 1;
        pickLevel = Mathf.Max(1, pickLevel);
        GUILayout.Label(StaticCampaignData.GetLevelText(pickLevel) + " (lv " + pickLevel + ")", richLabel, GUILayout.Width(150));
        if (GUILayout.Button("+1")) pickLevel += 1;
        if (GUILayout.Button("+10")) pickLevel += 10;
        if (GUILayout.Button("+100")) pickLevel += 100;
        GUILayout.EndHorizontal();

        if (GUILayout.Button("Vào màn " + StaticCampaignData.GetLevelText(pickLevel) + " (stage " + ToStageId(pickLevel) + ")"))
            EnterCampaign(pickLevel);
    }

    // Chọn dungeon + độ khó (DungeonProgress.level): ±1 màn, ±10 = 1 bậc độ khó.
    private void DrawDungeonPicker()
    {
        GUILayout.BeginHorizontal();
        DungeonConfig data = GameData.staticData.dungeons.GetData(pickDungeon);
        if (GUILayout.Button(data != null ? data.LocalizedName : pickDungeon.ToString(), GUILayout.Width(130)))
            pickDungeon = (DungeonType)(((int)pickDungeon + 1) % System.Enum.GetValues(typeof(DungeonType)).Length);
        if (GUILayout.Button("-10")) pickDungeonLevel -= 10;
        if (GUILayout.Button("-1")) pickDungeonLevel -= 1;
        pickDungeonLevel = Mathf.Max(1, pickDungeonLevel);
        GUILayout.Label(StaticDungeonData.GetDifficultyText(pickDungeonLevel) + " (lv " + pickDungeonLevel + ")", richLabel, GUILayout.Width(100));
        if (GUILayout.Button("+1")) pickDungeonLevel += 1;
        if (GUILayout.Button("+10")) pickDungeonLevel += 10;
        if (GUILayout.Button("Vào")) EnterDungeon(pickDungeon, pickDungeonLevel);
        GUILayout.EndHorizontal();
    }

    // Mở bảng: chọn sẵn màn / độ khó đang chơi.
    private void ResetPicks()
    {
        pickLevel = GameData.staticData.campaign.GetLevel(GameData.userData.campaign.stageIdCurrent);
        pickDungeonLevel = DungeonService.GetProgress(pickDungeon).level;
    }

    // Level liên tục → stageId (ngược StaticCampaignData.GetLevel): 1 → 101, 10 → 110, 11 → 201.
    private static int ToStageId(int level)
    {
        int index = level - 1;
        int chapter = index / StaticCampaignData.STAGES_PER_CHAPTER + 1;
        return chapter * 100 + index % StaticCampaignData.STAGES_PER_CHAPTER + 1;
    }

    // Đặt màn hiện tại = màn chọn (passedStageId giữ nguyên) rồi dựng lại campaign.
    private void EnterCampaign(int level)
    {
        UserCampaignData campaign = GameData.userData.campaign;
        campaign.stageIdCurrent = ToStageId(level);
        campaign.isDataChanged = true;
        GameData.Save(true);
        GameController.Instance.ChangeMode(ModeType.DefaultLevel);
        DebugCustom.Log("[Cheat] Vào màn " + campaign.stageIdCurrent + " (level " + level + ")");
    }

    // Đặt độ khó dungeon rồi vào thẳng (không cần key; thắng vẫn tiêu key nếu còn, như trận thường).
    private void EnterDungeon(DungeonType type, int level)
    {
        DungeonConfig data = GameData.staticData.dungeons.GetData(type);
        if (data == null)
            return;

        DungeonService.GetProgress(type).level = level;
        GameData.userData.dungeons.isDataChanged = true;
        GameData.Save(true);
        GameController.Instance.ChangeMode(data.modeType);
        DebugCustom.Log("[Cheat] Vào dungeon " + type + " level " + level);
    }

    private static void Run(System.Action cheat)
    {
        cheat();
        GameData.Save(true);
    }
#endif
}

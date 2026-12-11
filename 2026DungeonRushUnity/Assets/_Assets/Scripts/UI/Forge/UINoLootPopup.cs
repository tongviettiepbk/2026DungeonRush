using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popup hết hộp loot (thay thông báo "Không đủ hộp loot"). LỆCH GỐC có chủ ý (user chốt 2026-12-11, concept tools/concept/no_loot).
//  - Bật khi bấm Loot / Auto mà không còn hộp.
//  - Danh sách cách kiếm hộp, thứ tự cố định. Dòng "Free Loot Boxes" (xem video) chỉ hiện khi còn lượt rương quảng cáo
//    trong ngày (dùng chung 10 lượt với rương bay), luôn nằm trên cùng; xem xong nhận rương rồi đóng popup.
//  - Nguồn đã mở: nút Go xanh → đóng popup, nhảy tới chỗ kiếm. Chưa mở: nút xám khoá "Lv N", bấm báo "Unlock at Level N".
//  - Level Up / Offline: tự nhận, chỉ ghi chú, không nút.
//  - Panel co theo số dòng đang hiện (ẩn dòng video thì thấp lại).
// Prefab Resources/Prefabs/UI/UINoLootPopup do NoLootPopupBuilder dựng (menu Tools/DungeonRush/Build No Loot Popup).
public class UINoLootPopup : BaseUI
{
    private const string AD_PLACEMENT = "no_loot_video";
    private const string GREEN_NUMBER = "<color=#2F8F1F>{0}</color>";
    private const string RED_NUMBER = "<color=#D9412F>{0}</color>";

    public RectTransform PanelRect;
    public TMP_Text OwnedText;
    public Button CloseButton;
    public Button DarkButton;
    public List<LootSourceRow> Rows = new List<LootSourceRow>();
    public float RowsTop = 402f;      // mép trên dòng đầu, tính từ mép trên panel
    public float RowHeight = 124f;
    public float RowGap = 14f;
    public float BottomInset = 58f;
    public Sprite GoSprite;
    public Sprite AdSprite;
    public Sprite LockedSprite;

    private bool isWaitingAd;

    public static void Show()
    {
        UINoLootPopup popup = UIManager.Instance.LoadUI(UIKey.NoLootPopup) as UINoLootPopup;
        if (popup != null) popup.Setup();
    }

    protected override void Awake()
    {
        base.Awake();
        if (CloseButton != null) CloseButton.onClick.AddListener(OnCloseClicked);
        if (DarkButton != null) DarkButton.onClick.AddListener(OnCloseClicked);
        foreach (LootSourceRow row in Rows)
        {
            LootSourceRow target = row;
            if (row.GoButton != null) row.GoButton.onClick.AddListener(() => OnGoClicked(target));
        }
    }

    private void Setup()
    {
        isWaitingAd = false;
        Refresh();
    }

    // Đang chờ video thì không cho đóng, tránh xem xong mà mất thưởng.
    private void OnCloseClicked()
    {
        if (!isWaitingAd) Close();
    }

    private void Refresh()
    {
        OwnedText.text = Loc.L("UI.Store.Owned", string.Format(RED_NUMBER, ForgeService.HammerCount));

        float y = RowsTop;
        foreach (LootSourceRow row in Rows)
        {
            bool visible = row.Type != LootSourceType.Video || ShopService.GetRewardedChestRemaining() > 0;
            row.gameObject.SetActive(visible);
            if (!visible) continue;

            RefreshRow(row);
            RectTransform rt = (RectTransform)row.transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -(y + RowHeight / 2f));
            y += RowHeight + RowGap;
        }
        PanelRect.sizeDelta = new Vector2(PanelRect.sizeDelta.x, y - RowGap + BottomInset);
    }

    private void RefreshRow(LootSourceRow row)
    {
        row.NameText.text = GetName(row.Type);
        row.DescText.text = GetDescription(row.Type);

        bool isAuto = row.Type == LootSourceType.LevelUp || row.Type == LootSourceType.Offline;
        if (row.NoteText != null)
        {
            row.NoteText.gameObject.SetActive(isAuto);
            if (isAuto)
                row.NoteText.text = Loc.L(row.Type == LootSourceType.LevelUp ? "Popup.NoLoot.LevelUp.Note" : "Popup.NoLoot.Offline.Note");
        }
        if (row.GoButton == null) return;
        row.GoButton.gameObject.SetActive(!isAuto);
        if (isAuto) return;

        if (row.Type == LootSourceType.Video)
        {
            bool isNoAds = GameData.userData.shop.isNoAdsBought;
            row.GoButton.interactable = !isWaitingAd;
            row.GoButtonImage.sprite = isWaitingAd ? LockedSprite : (isNoAds ? GoSprite : AdSprite);
            row.GoButtonText.text = isWaitingAd ? Loc.L("Common.Loading") : (isNoAds ? Loc.L("Common.Claim") : "<sprite=0>" + Loc.L("Common.Claim"));
            if (row.LockIcon != null) row.LockIcon.SetActive(false);
            if (row.IconImage != null) row.IconImage.color = Color.white;
            return;
        }

        bool isUnlocked = FeatureUnlock.IsLevelReached(GetUnlockLevel(row.Type));
        row.GoButton.interactable = !isWaitingAd;
        row.GoButtonImage.sprite = isUnlocked ? GoSprite : LockedSprite;
        row.GoButtonText.text = isUnlocked ? Loc.L("Common.Go") : Loc.L("Common.Level.Short", GetUnlockLevel(row.Type));
        if (row.LockIcon != null) row.LockIcon.SetActive(!isUnlocked);
        if (row.IconImage != null) row.IconImage.color = isUnlocked ? Color.white : new Color(1f, 1f, 1f, 0.5f);
    }

    private static string GetName(LootSourceType type)
    {
        switch (type)
        {
            case LootSourceType.Video: return Loc.L("Popup.NoLoot.Video.Name");
            case LootSourceType.Store: return Loc.L("UI.TabBar.Store");
            case LootSourceType.BossRaid: return GameData.staticData.dungeons.GetData(DungeonType.DragonBoss).LocalizedName;
            case LootSourceType.BattlePass: return Loc.L("UI.BattlePass.Title");
            case LootSourceType.LevelUp: return Loc.L("Popup.NoLoot.LevelUp.Name");
            case LootSourceType.Offline: return Loc.L("Popup.NoLoot.Offline.Name");
            case LootSourceType.Events: return Loc.L("UI.TabBar.Events");
            default: return Loc.L("Clan.Battle.Title");
        }
    }

    // Số trong mô tả lấy từ công thức thật, tô xanh.
    private static string GetDescription(LootSourceType type)
    {
        switch (type)
        {
            case LootSourceType.Video:
                return Loc.L("Popup.NoLoot.Video.Desc", Green(ShopService.GetLevelLootboxAmount()), ShopService.GetRewardedChestRemaining());
            case LootSourceType.Store: return Loc.L("Popup.NoLoot.Store.Desc");
            case LootSourceType.BossRaid:
                return Loc.L("Popup.NoLoot.BossRaid.Desc", Green(GameData.staticData.dungeons.GetData(DungeonType.DragonBoss).rewardBase + "+"));
            case LootSourceType.BattlePass: return Loc.L("Popup.NoLoot.BattlePass.Desc");
            case LootSourceType.LevelUp: return Loc.L("Popup.NoLoot.LevelUp.Desc", Green(UILevelPopup.GetAdLootboxAmount() + "+"));
            case LootSourceType.Offline: return Loc.L("Popup.NoLoot.Offline.Desc", Green(OfflineEarningService.Calculate().lootBoxPerHour));
            case LootSourceType.Events: return Loc.L("Popup.NoLoot.Events.Desc");
            default: return Loc.L("Popup.NoLoot.ClanWar.Desc");
        }
    }

    private static string Green(object value)
    {
        return string.Format(GREEN_NUMBER, value);
    }

    private static int GetUnlockLevel(LootSourceType type)
    {
        switch (type)
        {
            case LootSourceType.Store: return UIMainLobby.GetTabUnlockLevel(TypeMenuLobby.Shop);
            case LootSourceType.BossRaid: return UIMainLobby.GetTabUnlockLevel(TypeMenuLobby.Dungeon);
            case LootSourceType.BattlePass: return BattlePassService.UNLOCK_PLAYER_LEVEL;
            case LootSourceType.Events: return UIMainLobby.GetTabUnlockLevel(TypeMenuLobby.Event);
            case LootSourceType.ClanWar: return UIMainLobby.GetTabUnlockLevel(TypeMenuLobby.Clan);
            default: return 0;
        }
    }

    private void OnGoClicked(LootSourceRow row)
    {
        if (isWaitingAd) return;
        if (row.Type == LootSourceType.Video)
        {
            OnVideoClicked();
            return;
        }

        int unlockLevel = GetUnlockLevel(row.Type);
        if (!FeatureUnlock.IsLevelReached(unlockLevel))
        {
            UIManager.Instance.ShowToastMessage(Loc.L("Errors.UnlockAtLevel", unlockLevel), isLocalize: false);
            return;
        }

        Close();
        UIMainLobby lobby = GameController.Instance != null ? GameController.Instance.uiLobby : null;
        switch (row.Type)
        {
            case LootSourceType.Store:
                if (lobby != null) lobby.OpenTab(TypeMenuLobby.Shop);
                break;
            case LootSourceType.BossRaid:
                if (lobby != null) lobby.OpenDungeon(DungeonType.DragonBoss);
                break;
            case LootSourceType.BattlePass:
                UIBattlePassPopup.Show();
                break;
            case LootSourceType.Events:
                if (lobby != null) lobby.OpenTab(TypeMenuLobby.Event);
                break;
            case LootSourceType.ClanWar:
                if (lobby != null) lobby.OpenTab(TypeMenuLobby.Clan);
                break;
        }
    }

    // Như rương quảng cáo (UIRewardedChestPopup): No Ads nhận luôn; video lỗi/bỏ thì giữ popup để bấm lại.
    private void OnVideoClicked()
    {
        if (ShopService.GetRewardedChestRemaining() <= 0) return;

        if (GameData.userData.shop.isNoAdsBought)
        {
            Analytics.LogAdSkippedNoAds(AD_PLACEMENT);
            ClaimVideo();
            return;
        }

        isWaitingAd = true;
        Refresh();
        MediationAds.Instance.ShowRewardedVideoAd(AD_PLACEMENT, result =>
        {
            isWaitingAd = false;
            if (this == null || !gameObject.activeInHierarchy) return;
            if (result == ShowResultADS.Finished)
                ClaimVideo();
            else
                Refresh();
        });
    }

    private void ClaimVideo()
    {
        ShopService.ClaimRewardedChest(RewardedChestType.Lootbox, ShopService.GetLevelLootboxAmount());
        ShopUIUtil.RefreshLobby();
        Close();
    }
}

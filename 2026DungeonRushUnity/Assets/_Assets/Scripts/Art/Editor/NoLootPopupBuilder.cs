using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Dựng prefab UINoLootPopup (popup hết hộp loot, concept tools/concept/no_loot chốt 2026-12-11) từ khung UIMissingGemsPopup
// (đã reskin kit: Canvas Expand, nền tối bấm đóng, khung kem + header tím + X). Chạy lại = dựng mới từ đầu.
// Số đo = concept × 2 (1 px CSS = 2 đơn vị canvas), khung vừa 816.
public static class NoLootPopupBuilder
{
    private const string SOURCE = "Assets/_Assets/Resources/Prefabs/UI/UIMissingGemsPopup.prefab";
    public const string PATH = "Assets/_Assets/Resources/Prefabs/UI/UINoLootPopup.prefab";

    private const float WIDTH = PopupStyle.WIDTH_MEDIUM;
    private const float LEFT = -WIDTH / 2f + PopupStyle.SIDE_INSET;   // mép trái nội dung
    private const float INNER = WIDTH - 2f * PopupStyle.SIDE_INSET;  // 708
    private const float ROWS_TOP = 402f;
    private const float ROW_HEIGHT = 124f;
    private const float ROW_GAP = 14f;
    private const float BUTTON_X = INNER / 2f - 12f - 88f;           // tâm nút Go, cách mép phải dòng 12
    private const float TEXT_LEFT = -INNER / 2f + 16f + 88f + 16f;   // chữ sau icon 88

    private static readonly LootSourceType[] ORDER =
    {
        LootSourceType.Video, LootSourceType.Store, LootSourceType.BossRaid, LootSourceType.BattlePass,
        LootSourceType.LevelUp, LootSourceType.Offline, LootSourceType.Events, LootSourceType.ClanWar,
    };

    [MenuItem("Tools/DungeonRush/Build No Loot Popup")]
    public static void Build()
    {
        AssetDatabase.DeleteAsset(PATH);
        if (!AssetDatabase.CopyAsset(SOURCE, PATH))
        {
            Debug.LogError("[NoLootPopupBuilder] không chép được " + SOURCE);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(PATH);
        try
        {
            BuildContent(root);
            PrefabUtility.SaveAsPrefabAsset(root, PATH);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
        Debug.Log("[NoLootPopupBuilder] done " + PATH);
    }

    private static void BuildContent(GameObject root)
    {
        root.name = "UINoLootPopup";
        UIMissingGemsPopup old = root.GetComponent<UIMissingGemsPopup>();
        bool isPopup = old.isPopup;
        TMP_Text title = old.txtTitle;
        Object.DestroyImmediate(old);
        UINoLootPopup ui = root.AddComponent<UINoLootPopup>();
        ui.isPopup = isPopup;

        Transform contentAll = root.transform.Find("ContentAll");
        ui.DarkButton = contentAll.GetComponent<Button>();
        Transform holder = contentAll.Find("Mining_Bundle_PopupOffer");
        holder.name = "Popup";
        RectTransform panel = (RectTransform)holder.Find("ContentTransform");
        foreach (string name in new[] { "Ribbon", "Content", "ChestBundleBuyButton", "IncreaseMaxPickaxeText" })
        {
            Transform t = panel.Find(name);
            if (t != null) Object.DestroyImmediate(t.gameObject);
        }

        float height = ROWS_TOP + ORDER.Length * (ROW_HEIGHT + ROW_GAP) - ROW_GAP + PopupStyle.BOTTOM_INSET;
        PopupStyle.Shell(panel, WIDTH, height, panel.Find("Background"), panel.Find("Header"));
        ui.PanelRect = panel;
        PopupStyle.Title(title, WIDTH);
        PopupStyle.SetKey(title, "Popup.NoLoot.Title", "Out of Loot Boxes");

        Transform close = panel.Find("ChestPopupOfferCloseButton");
        close.name = "CloseButton";
        PopupStyle.CloseButton(close);
        ui.CloseButton = close.GetComponent<Button>();
        ui.CloseButton.transition = Selectable.Transition.None;

        // Đầu popup: rương to | câu nhắc + "Owned: 0".
        Image box = PopupStyle.NewImage(panel, "BoxIcon", PopupStyle.Art("2_Icons/Currency/box_icon"));
        box.preserveAspect = true;
        PopupStyle.PlaceTopLeft(box.transform, LEFT, 250f, 148f, 148f);
        TMP_Text desc = PopupStyle.GetOrCreateText(panel, "DescText");
        PopupStyle.PlaceTopLeft(desc.transform, LEFT + 172f, 228f, INNER - 172f, 84f);
        PopupStyle.Plain(desc, PopupStyle.BROWN, 34f, 24f);
        desc.alignment = TextAlignmentOptions.Left;
        desc.enableWordWrapping = true;
        PopupStyle.SetKey(desc, "Popup.NoLoot.Desc", "You need Loot Boxes to loot new gear.");
        TMP_Text owned = PopupStyle.GetOrCreateText(panel, "OwnedText");
        PopupStyle.PlaceTopLeft(owned.transform, LEFT + 172f, 300f, INNER - 172f, 44f);
        PopupStyle.Plain(owned, PopupStyle.MUTE, 30f, 22f);
        owned.alignment = TextAlignmentOptions.Left;
        owned.text = "Owned: <color=#D9412F>0</color>";
        ui.OwnedText = owned;

        TMP_Text getMore = PopupStyle.GetOrCreateText(panel, "GetMoreText");
        PopupStyle.PlaceTopLeft(getMore.transform, LEFT, 372f, INNER, 48f);
        PopupStyle.Plain(getMore, PopupStyle.BROWN, 36f, 24f);
        getMore.alignment = TextAlignmentOptions.Left;
        PopupStyle.SetKey(getMore, "Popup.NoLoot.GetMore", "Get more Loot Boxes");

        ui.Rows.Clear();
        for (int i = 0; i < ORDER.Length; i++)
            ui.Rows.Add(BuildRow(panel, ORDER[i], ROWS_TOP + i * (ROW_HEIGHT + ROW_GAP) + ROW_HEIGHT / 2f));
        ui.RowsTop = ROWS_TOP;
        ui.RowHeight = ROW_HEIGHT;
        ui.RowGap = ROW_GAP;
        ui.BottomInset = PopupStyle.BOTTOM_INSET;
        ui.GoSprite = PopupStyle.ButtonSprite(PopupStyle.ButtonColor.Green);
        ui.AdSprite = PopupStyle.ButtonSprite(PopupStyle.ButtonColor.Pink);
        ui.LockedSprite = PopupStyle.ButtonSprite(PopupStyle.ButtonColor.Gray);
        close.SetAsLastSibling();
    }

    // 1 dòng ô tan 708×124: icon 88 | tên viền + mô tả nâu | nút Go 176×92 hoặc ghi chú mờ.
    private static LootSourceRow BuildRow(Transform panel, LootSourceType type, float topToCenter)
    {
        Image bg = PopupStyle.NewImage(panel, "Row" + type, PopupStyle.Kit("Mastery/box_tan"));
        PopupStyle.PlaceTop(bg.transform, 0f, topToCenter, INNER, ROW_HEIGHT);
        LootSourceRow row = bg.gameObject.AddComponent<LootSourceRow>();
        row.Type = type;

        row.IconImage = PopupStyle.NewImage(bg.transform, "Icon", GetIcon(type));
        row.IconImage.preserveAspect = true;
        PopupStyle.Center(row.IconImage.transform, -INNER / 2f + 16f + 44f, 0f, 88f, 88f);

        bool isAuto = type == LootSourceType.LevelUp || type == LootSourceType.Offline;
        float textWidth = BUTTON_X - 88f - 10f - TEXT_LEFT;
        row.NameText = PopupStyle.GetOrCreateText(bg.transform, "NameText");
        LeftText(row.NameText.transform, TEXT_LEFT, 20f, textWidth, 48f);
        PopupStyle.Outline(row.NameText, 36f, 22f);
        row.NameText.alignment = TextAlignmentOptions.Left;
        row.NameText.enableWordWrapping = false;
        row.NameText.text = type.ToString();

        row.DescText = PopupStyle.GetOrCreateText(bg.transform, "DescText");
        LeftText(row.DescText.transform, TEXT_LEFT, -24f, textWidth, 40f);
        PopupStyle.Plain(row.DescText, PopupStyle.BROWN, 26f, 16f);
        row.DescText.alignment = TextAlignmentOptions.Left;
        row.DescText.enableWordWrapping = false;
        row.DescText.richText = true;

        if (isAuto)
        {
            row.NoteText = PopupStyle.GetOrCreateText(bg.transform, "NoteText");
            PopupStyle.Center(row.NoteText.transform, BUTTON_X, 0f, 176f, 80f);
            PopupStyle.Plain(row.NoteText, PopupStyle.MUTE, 26f, 18f);
            row.NoteText.alignment = TextAlignmentOptions.Center;
            row.NoteText.enableWordWrapping = true;
            return row;
        }

        GameObject buttonGo = new GameObject("GoButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        buttonGo.layer = bg.gameObject.layer;
        buttonGo.transform.SetParent(bg.transform, false);
        buttonGo.AddComponent<PressButtonUI>();
        TMP_Text label = PopupStyle.GetOrCreateText(buttonGo.transform, "Text");
        PopupStyle.Button(buttonGo.transform, type == LootSourceType.Video ? PopupStyle.ButtonColor.Pink : PopupStyle.ButtonColor.Green,
            176f, 92f, 38f);
        PopupStyle.Center(buttonGo.transform, BUTTON_X, 2f, 176f, 92f);
        label.text = "Go";
        label.enableWordWrapping = false;
        row.GoButton = buttonGo.GetComponent<Button>();
        row.GoButton.transition = Selectable.Transition.None;
        row.GoButtonImage = buttonGo.GetComponent<Image>();
        row.GoButtonImage.raycastTarget = true;
        row.GoButtonText = label;

        if (type == LootSourceType.Video)
        {
            // "<sprite=0>Claim": sprite 0 = icon video (IsAd) như nút rương quảng cáo.
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>("Assets/_Assets/Art/2_Icons/Currency/IsAd.asset");
            return row;
        }

        // Khoá: icon ổ khoá bên trái, chữ "Lv N" lệch phải một chút.
        Image lockIcon = PopupStyle.NewImage(buttonGo.transform, "LockIcon", PopupStyle.Kit("Common/Icon_WhiteIcon_Lock"));
        lockIcon.preserveAspect = true;
        PopupStyle.Center(lockIcon.transform, -58f, 6f, 34f, 34f);
        label.rectTransform.anchoredPosition = new Vector2(14f, 6f);
        row.LockIcon = lockIcon.gameObject;
        lockIcon.gameObject.SetActive(false);
        return row;
    }

    private static Sprite GetIcon(LootSourceType type)
    {
        switch (type)
        {
            case LootSourceType.Video: return PopupStyle.Kit("Companion/icon_ad");
            case LootSourceType.Store: return PopupStyle.Kit("Common/store");
            case LootSourceType.BossRaid: return PopupStyle.Kit("Common/dungeon");
            case LootSourceType.BattlePass: return PopupStyle.Kit("Common/ticket");
            case LootSourceType.LevelUp: return PopupStyle.Art("2_Icons/Currency/exp-shard");
            case LootSourceType.Offline: return PopupStyle.Kit("Common/clock");
            case LootSourceType.Events: return PopupStyle.Kit("BossRush/icon_fist");
            default: return PopupStyle.Art("6_Features/Clan/clan_icon");
        }
    }

    // Neo giữa dòng, pivot trái (cột chữ canh trái).
    private static void LeftText(Transform t, float left, float y, float width, float height)
    {
        RectTransform rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(left, y);
        rt.localScale = Vector3.one;
    }
}

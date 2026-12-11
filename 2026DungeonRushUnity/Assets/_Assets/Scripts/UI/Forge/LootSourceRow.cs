using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum LootSourceType
{
    Video = 0,       // xem video nhận rương (chung lượt/ngày với rương bay)
    Store = 1,
    BossRaid = 2,    // dungeon DragonBoss (tên hiển thị "Boss Raid")
    BattlePass = 3,
    LevelUp = 4,     // nút video popup lên level — tự động, không nút
    Offline = 5,     // thưởng offline — tự động, không nút
    Events = 6,      // Boss Rush + PvP
    ClanWar = 7,
}

// 1 dòng nguồn kiếm rương trong UINoLootPopup: icon | tên + mô tả | nút Go / khoá "Lv N" / ghi chú.
// Builder NoLootPopupBuilder dựng sẵn node, popup gán chữ + trạng thái.
public class LootSourceRow : MonoBehaviour
{
    public LootSourceType Type;
    public Image IconImage;
    public TMP_Text NameText;
    public TMP_Text DescText;
    public TMP_Text NoteText;        // chỉ dòng tự động (Level Up / Offline)
    public Button GoButton;
    public Image GoButtonImage;
    public TMP_Text GoButtonText;
    public GameObject LockIcon;
}

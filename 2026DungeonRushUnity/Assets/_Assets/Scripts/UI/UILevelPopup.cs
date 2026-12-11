using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Popup "Rarity Table" — port LevelPopup gốc (reverse il2cpp eip/kmq/kmr/kms/kmt/kmx/kmy/kmz/kna).
// Mở bằng nút Level ở thanh exp, hoặc tự bật khi thanh exp đầy (PlayerExpService).
//  - Tiêu đề "Level N", bảng % rarity cột "Lv N" vs "Lv N+1" (bảng forge, "{0:F2}%").
//  - Chưa đầy: thanh exp "cur/need". Đầy: ẩn thanh, hiện nút "Complete!" (không đóng được bằng bấm nền tối).
//  - Bấm Complete: âm levelup → +gem thưởng (bảng LevelPopup.ywc) → lên level (+exp dư để dành) → hàng rarity
//    nảy lần lượt từ dưới lên, nháy nền và đổi số sang level mới → gem bay về lobby.
//  - Max level: nút xám "MAXED" không bấm được, ẩn thanh exp.
//  - Tay chỉ nút Complete (kmn gốc) khi chưa lên level lần nào (FTUE step 2); bấm Complete là xong step.
//  - LỆCH GỐC có chủ ý (user chốt 2026-12-11, concept tools/concept/levelup_ad phương án B): nút video xanh to
//    (icon video | hòm + gem ×2, dấu x2 ở góc, nhún nhẹ) nằm trên, Complete xám nằm dưới → gem ×2 + hòm loot
//    = AD_LOOTBOX_BASE (80) + 10 mỗi 10 level (bước tăng như rương bay). Hiện từ level AD_MIN_LEVEL (2) và sau FTUE LevelUp;
//    panel cao thêm AdPanelExtraHeight lúc có nút video. Không có nút video (level < 2 / chưa xong FTUE) thì Complete
//    xanh, to, nằm trong panel ở chỗ cũ (CompleteSoloPosition/Size). Mua No Ads: bỏ icon video, bấm nhận luôn;
//    video lỗi/bỏ thì giữ popup để bấm lại.
// Prefab Resources/Prefabs/UI/UILevelPopup do LevelPopupPrefabBuilder dựng từ LevelPopup.prefab rip.
public class UILevelPopup : BaseUI
{
    private const string AD_PLACEMENT = "level_up_x2";
    private const int AD_GEM_MULTIPLIER = 2;
    private const int AD_MIN_LEVEL = 2;          // user chốt 2026-12-11: popup lên level 3 đã có nút video
    private const int AD_LOOTBOX_BASE = 80;      // user chốt 2026-12-11: rương khởi điểm nút video (rương bay lobby vẫn 30)

    public TMP_Text LevelText;
    public Button CompleteButton;
    public Image CompleteButtonImage;
    public TMP_Text CompleteButtonText;
    public TMP_Text CurrentLevelText;
    public TMP_Text NextLevelText;
    // 10 hàng theo thứ tự Rarity 0..9 (Common..Divine).
    public List<TMP_Text> CurrentLevelRarityProbabilityTexts = new List<TMP_Text>();
    public List<TMP_Text> NextLevelRarityProbabilityTexts = new List<TMP_Text>();
    public List<RectTransform> RarityRowElements = new List<RectTransform>();
    public List<Image> RarityRowBackgrounds = new List<Image>();
    public Slider ExperienceSlider;
    public TMP_Text PercentageText;
    public Button CloseButton;
    public Button DarkButton;
    public TMP_Text GemCountText;
    public TutorialUI LevelUpTutorialUI;
    // Nút video (lệch gốc). AdClaimRoot bọc nút để nhún (PressButtonUI đã scale chính nút khi bấm).
    public RectTransform PanelRect;
    public float AdPanelExtraHeight = 120f;
    public RectTransform AdClaimRoot;
    public Button AdClaimButton;
    public Image AdClaimButtonImage;
    public GameObject AdContent;
    public List<GameObject> AdIconObjects = new List<GameObject>();   // icon video + vạch ngăn, ẩn khi mua No Ads
    public TMP_Text AdLootboxText;
    public TMP_Text AdGemText;
    public TMP_Text AdLoadingText;
    public Image AdBadgeImage;
    public Sprite AdClaimButtonSprite;
    public Sprite DisabledButtonSprite;
    public float AdBounceScale = 1.06f;
    public float AdBounceHalfDuration = 0.45f;

    // Nút đổi sprite (concept batch1): Complete = xanh lá, MAXED = xám. Có nút video thì Complete xám (DisabledButtonSprite).
    public Sprite CompleteButtonSprite;
    public Sprite MaxedButtonSprite;
    // Complete đứng một mình (không có nút video): to + nằm trong panel như trước khi thêm nút video.
    // Vị trí/kích thước lúc có nút video lấy từ prefab (Awake).
    public Vector2 CompleteSoloPosition = new Vector2(0f, -1231f);
    public Vector2 CompleteSoloSize = new Vector2(440f, 150f);
    // Ô % level sau cao hơn level hiện tại → chữ xanh.
    public Color RateUpColor = new Color32(157, 255, 122, 255);   // #9DFF7A
    public float RowScaleDuration = 0.2f;
    public float RowScaleTarget = 1.07f;
    public float RowOutshoot = 0.1f;
    public Ease RowScaleEase = Ease.OutBack;
    public float FlashDuration = 0.2f;
    public float RowStaggerDelay = 0.1f;

    private bool isAnimating;       // ywi
    private bool isCloseOnClickDark = true;
    private bool isWaitingAd;
    private float panelBaseHeight;
    private RectTransform completeRect;
    private Vector2 completeWithAdPosition;
    private Vector2 completeWithAdSize;
    private Tween adBounceTween;
    private Sequence levelUpSequence;

    protected override void Awake()
    {
        base.Awake();
        CompleteButton.onClick.AddListener(OnCompleteClicked);
        if (AdClaimButton != null) AdClaimButton.onClick.AddListener(OnAdClaimClicked);
        if (PanelRect != null) panelBaseHeight = PanelRect.sizeDelta.y;
        completeRect = CompleteButton.GetComponent<RectTransform>();
        completeWithAdPosition = completeRect.anchoredPosition;
        completeWithAdSize = completeRect.sizeDelta;
        if (CloseButton != null) CloseButton.onClick.AddListener(OnCloseClicked);
        if (DarkButton != null) DarkButton.onClick.AddListener(OnDarkClicked);
    }

    // eip gốc.
    public void Show()
    {
        PlayerExpService.ExperienceChanged -= OnExperienceChanged;
        PlayerExpService.LevelUpReady -= OnExperienceChanged;
        PlayerExpService.ExperienceChanged += OnExperienceChanged;
        PlayerExpService.LevelUpReady += OnExperienceChanged;
        isWaitingAd = false;
        Refresh();
        SetGemReward(GameData.userData.player.playerLevel);
    }

    // ein gốc.
    public override void Close()
    {
        PlayerExpService.ExperienceChanged -= OnExperienceChanged;
        PlayerExpService.LevelUpReady -= OnExperienceChanged;
        levelUpSequence?.Kill();
        StopAdBounce();
        isAnimating = false;
        base.Close();
    }

    private void OnDestroy()
    {
        PlayerExpService.ExperienceChanged -= OnExperienceChanged;
        PlayerExpService.LevelUpReady -= OnExperienceChanged;
        levelUpSequence?.Kill();
        adBounceTween?.Kill();
    }

    // kmo / kmp gốc: đang chạy hiệu ứng lên level thì để hiệu ứng vẽ.
    private void OnExperienceChanged()
    {
        if (!isAnimating) Refresh();
    }

    // Đang chờ video thì không cho đóng, tránh xem xong mà mất thưởng.
    private void OnCloseClicked()
    {
        if (!isWaitingAd) Close();
    }

    // Popup.CloseOnClickDark gốc: đang chờ Complete thì bấm nền tối không đóng.
    private void OnDarkClicked()
    {
        if (isCloseOnClickDark) Close();
    }

    // kmq gốc.
    private void Refresh()
    {
        int level = GameData.userData.player.playerLevel;
        LevelText.text = Loc.L("Popup.Level.LevelUp", level);

        if (PlayerExpService.IsMaxLevel)
        {
            SetRarityTexts(level, level);
            CompleteButton.gameObject.SetActive(true);
            CompleteButton.interactable = false;
            CompleteButtonText.text = Loc.L("Popup.Level.Maxed");
            CompleteButtonImage.sprite = MaxedButtonSprite;
            ExperienceSlider.gameObject.SetActive(false);
            SetAdClaimVisible(false);
            return;
        }

        bool isReady = PlayerExpService.IsLevelUpReady;
        if (LevelUpTutorialUI != null)
            LevelUpTutorialUI.SetVisible(isReady && TutorialService.IsCompleted(FtueStep.LevelUp) == false);
        SetRarityTexts(level, level + 1);
        CompleteButton.gameObject.SetActive(isReady);
        ExperienceSlider.gameObject.SetActive(!isReady);
        isCloseOnClickDark = !isReady;
        SetAdClaimVisible(isReady && !isAnimating && CanShowAdClaim());
        if (isReady)
        {
            CompleteButtonText.text = Loc.L("Popup.Level.Complete");
            CompleteButtonImage.sprite = AdClaimRoot != null && AdClaimRoot.gameObject.activeSelf
                ? DisabledButtonSprite : CompleteButtonSprite;
            CompleteButton.interactable = !isAnimating && !isWaitingAd;
            RefreshAdClaim();
            return;
        }

        ExperienceSlider.value = PlayerExpService.GetProgress();
        PercentageText.text = ExperienceUI.FormatNumber(GameData.userData.player.playerExperience) + "/"
            + ExperienceUI.FormatNumber(PlayerExpService.GetXpRequired());
    }

    // kmr gốc: header "Lv N" + % từng rarity của 2 level.
    private void SetRarityTexts(int currentLevel, int nextLevel)
    {
        CurrentLevelText.text = "Lv " + currentLevel;
        NextLevelText.text = "Lv " + nextLevel;
        List<float> currentRates = GetProbabilities(currentLevel);
        List<float> nextRates = GetProbabilities(nextLevel);
        SetRates(CurrentLevelRarityProbabilityTexts, currentRates);
        SetRates(NextLevelRarityProbabilityTexts, nextRates);
        for (int i = 0; i < NextLevelRarityProbabilityTexts.Count; i++)
            SetNextRateColor(i, currentRates, nextRates);
    }

    // Tỉ lệ level sau tăng so với level hiện tại → xanh, còn lại trắng.
    private void SetNextRateColor(int index, List<float> currentRates, List<float> nextRates)
    {
        TMP_Text text = index < NextLevelRarityProbabilityTexts.Count ? NextLevelRarityProbabilityTexts[index] : null;
        if (text == null || index >= currentRates.Count || index >= nextRates.Count) return;
        text.color = nextRates[index] > currentRates[index] ? RateUpColor : Color.white;
    }

    private static void SetRates(List<TMP_Text> texts, List<float> rates)
    {
        for (int i = 0; i < texts.Count && i < rates.Count; i++)
        {
            SetRate(texts[i], rates[i]);
        }
    }

    private static void SetRate(TMP_Text text, float rate)
    {
        if (text != null) text.text = rate.ToString("F2") + "%";
    }

    // EconomyController.hcq(level) gốc: dòng bảng forge = level - 1.
    private static List<float> GetProbabilities(int level)
    {
        return GameData.staticData.forge.GetProbabilities(level - 1);
    }

    // kmx / kmy gốc: số gem nhận khi lên level kế.
    private void SetGemReward(int level)
    {
        if (GemCountText != null)
            GemCountText.text = "<sprite=0> " + GameData.staticData.experience.GetLevelUpGemReward(level + 1);
    }

    // Nút video chỉ hiện sau FTUE LevelUp và từ level AD_MIN_LEVEL (level đầu lên quá nhanh).
    private static bool CanShowAdClaim()
    {
        return GameData.userData.player.playerLevel >= AD_MIN_LEVEL && TutorialService.IsCompleted(FtueStep.LevelUp);
    }

    // Số rương nút video: 80 + 10 mỗi 10 level (level TRƯỚC khi lên).
    private static int GetAdLootboxAmount()
    {
        return AD_LOOTBOX_BASE + ShopService.REWARDED_CHEST_LOOTBOX_PER_STEP
            * (GameData.userData.player.playerLevel / ShopService.REWARDED_CHEST_LOOTBOX_LEVEL_STEP);
    }

    // Ẩn/hiện nút video + nới panel cao thêm cho hàng nút video; Complete chuyển giữa chỗ đứng một mình / dưới nút video.
    private void SetAdClaimVisible(bool visible)
    {
        if (AdClaimRoot != null) AdClaimRoot.gameObject.SetActive(visible);
        completeRect.anchoredPosition = visible ? completeWithAdPosition : CompleteSoloPosition;
        completeRect.sizeDelta = visible ? completeWithAdSize : CompleteSoloSize;
        if (PanelRect != null)
            PanelRect.sizeDelta = new Vector2(PanelRect.sizeDelta.x, panelBaseHeight + (visible ? AdPanelExtraHeight : 0f));
        if (!visible) StopAdBounce();
    }

    // Xanh = xem video (No Ads: bỏ icon video), xám "Loading..." = đang chờ video (dừng nhún).
    private void RefreshAdClaim()
    {
        if (AdClaimButton == null || !AdClaimRoot.gameObject.activeSelf) return;
        bool isNoAds = GameData.userData.shop.isNoAdsBought;
        AdClaimButton.interactable = !isAnimating && !isWaitingAd;
        AdClaimButtonImage.sprite = isWaitingAd ? DisabledButtonSprite : AdClaimButtonSprite;
        AdContent.SetActive(!isWaitingAd);
        AdLoadingText.gameObject.SetActive(isWaitingAd);
        AdLoadingText.text = Loc.L("Common.Loading");
        foreach (GameObject icon in AdIconObjects)
            if (icon != null) icon.SetActive(!isNoAds);
        AdLootboxText.text = GetAdLootboxAmount().ToString();
        AdGemText.text = (GameData.staticData.experience.GetLevelUpGemReward(GameData.userData.player.playerLevel + 1) * AD_GEM_MULTIPLIER).ToString();
        if (AdBadgeImage != null) AdBadgeImage.color = isWaitingAd ? new Color(0.6f, 0.6f, 0.6f, 1f) : Color.white;
        if (isWaitingAd) StopAdBounce();
        else StartAdBounce();
    }

    // Nhún nhẹ: scale 1 → AdBounceScale → 1, lặp (InOutSine).
    private void StartAdBounce()
    {
        if (adBounceTween != null && adBounceTween.IsActive()) return;
        AdClaimRoot.localScale = Vector3.one;
        adBounceTween = AdClaimRoot.DOScale(AdBounceScale, AdBounceHalfDuration)
            .SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetUpdate(true).SetTarget(this);
    }

    private void StopAdBounce()
    {
        adBounceTween?.Kill();
        adBounceTween = null;
        if (AdClaimRoot != null) AdClaimRoot.localScale = Vector3.one;
    }

    // kms gốc.
    private void OnCompleteClicked()
    {
        if (!CanLevelUp()) return;
        TutorialService.Complete(FtueStep.LevelUp);
        if (LevelUpTutorialUI != null) LevelUpTutorialUI.Hide();
        PlayLevelUp(false);
    }

    private bool CanLevelUp()
    {
        return !PlayerExpService.IsMaxLevel && !isAnimating && !isWaitingAd && PlayerExpService.IsLevelUpReady;
    }

    private void OnAdClaimClicked()
    {
        if (!CanLevelUp() || !CanShowAdClaim()) return;

        if (GameData.userData.shop.isNoAdsBought)
        {
            Analytics.LogAdSkippedNoAds(AD_PLACEMENT);
            PlayLevelUp(true);
            return;
        }

        isWaitingAd = true;
        Refresh();
        MediationAds.Instance.ShowRewardedVideoAd(AD_PLACEMENT, result =>
        {
            isWaitingAd = false;
            // Popup bị đóng lúc chờ video thì không lên level ở đây (người chơi mở lại vẫn bấm được).
            if (this == null || !gameObject.activeInHierarchy) return;
            if (result == ShowResultADS.Finished && CanLevelUp())
                PlayLevelUp(true);
            else
                Refresh();
        });
    }

    // kmt gốc. withAdBonus (lệch gốc): gem ×AD_GEM_MULTIPLIER + hòm loot theo level trước khi lên.
    private void PlayLevelUp(bool withAdBonus)
    {
        isAnimating = true;
        CompleteButton.gameObject.SetActive(false);
        SetAdClaimVisible(false);
        isCloseOnClickDark = false;
        AudioManager.Instance.PlayLevelUp();

        // kmz: cộng gem trước khi lên level (bay về lobby lúc hiệu ứng xong).
        int gem = GameData.staticData.experience.GetLevelUpGemReward(GameData.userData.player.playerLevel + 1);
        if (withAdBonus)
        {
            gem *= AD_GEM_MULTIPLIER;
            using (Analytics.Scope(AD_PLACEMENT))
            {
                GameData.userData.items.Receive(ItemType.GEM, gem);
                GameData.userData.items.Receive(ItemType.LOOT_TICKET, GetAdLootboxAmount());
            }
        }
        else
        {
            using (Analytics.Scope("level_up")) GameData.userData.items.Receive(ItemType.GEM, gem);
        }
        PlayerExpService.CompleteLevelUp();

        int newLevel = GameData.userData.player.playerLevel;
        int nextLevel = newLevel + (PlayerExpService.IsMaxLevel ? 0 : 1);
        LevelText.text = Loc.L("Popup.Level.LevelUp", newLevel);
        ExperienceSlider.value = 0f;
        List<float> currentRates = GetProbabilities(newLevel);
        List<float> nextRates = GetProbabilities(nextLevel);

        levelUpSequence?.Kill();
        levelUpSequence = DOTween.Sequence().SetTarget(this);
        int count = RarityRowElements.Count;
        float halfScale = RowScaleDuration * 0.5f;
        float halfFlash = FlashDuration * 0.5f;
        for (int i = 0; i < count; i++)
        {
            int index = i;
            RectTransform row = RarityRowElements[i];
            // Hàng dưới cùng (Divine) chạy trước, lên dần tới Common.
            float delay = RowStaggerDelay * (count - 1 - i);
            levelUpSequence.Insert(delay, row.DOScale(Vector3.one * RowScaleTarget, halfScale).SetEase(RowScaleEase, RowOutshoot));
            levelUpSequence.Insert(delay + halfScale, row.DOScale(Vector3.one, halfScale).SetEase(Ease.InBack, RowOutshoot));

            if (i < RarityRowBackgrounds.Count && RarityRowBackgrounds[i] != null)
            {
                Image background = RarityRowBackgrounds[i];
                Color color = background.color;
                color.a = 0f;
                background.color = color;
                levelUpSequence.Insert(delay, background.DOFade(1f, halfFlash).SetEase(Ease.Linear));
                levelUpSequence.Insert(delay + halfFlash, background.DOFade(0f, halfFlash).SetEase(Ease.Linear));
            }

            // us.kmk gốc: đỉnh nháy → đổi số hàng này sang level mới (hàng đầu tiên chạy thì đổi luôn header).
            levelUpSequence.InsertCallback(delay + halfFlash, () =>
            {
                if (index == count - 1)
                {
                    CurrentLevelText.text = "Lv " + newLevel;
                    NextLevelText.text = "Lv " + nextLevel;
                }
                if (index < CurrentLevelRarityProbabilityTexts.Count && index < currentRates.Count)
                    SetRate(CurrentLevelRarityProbabilityTexts[index], currentRates[index]);
                if (index < NextLevelRarityProbabilityTexts.Count && index < nextRates.Count)
                    SetRate(NextLevelRarityProbabilityTexts[index], nextRates[index]);
                SetNextRateColor(index, currentRates, nextRates);
            });
        }

        // ur.kmj gốc: xong hiệu ứng → gem bay về lobby (kna), số gem cho level kế (kmy), vẽ lại.
        levelUpSequence.InsertCallback(RowScaleDuration + RowStaggerDelay * count, () =>
        {
            isAnimating = false;
            UIMainLobby lobby = GameController.Instance != null ? GameController.Instance.uiLobby : null;
            if (lobby != null)
            {
                // Tính năng mở theo level (pet, wing, boost...) + gem bay về icon gem lobby.
                lobby.Refresh();
                if (gem > 0 && GemCountText != null)
                    lobby.PlayGemFly(GemCountText.transform, gem);
            }
            SetGemReward(newLevel);
            Refresh();
        });
    }
}

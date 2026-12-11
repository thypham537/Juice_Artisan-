using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuManager : MonoBehaviour
{
    [Header("Tên Scene Gameplay")]
    public string gameplaySceneName = "FruitNinja";

    [Header("Top HUD - Thanh Tài Nguyên")]
    public TextMeshProUGUI dayBadgeText;
    public TextMeshProUGUI heartCountText;
    public TextMeshProUGUI heartTimerText;
    public TextMeshProUGUI walletMoneyText;
    public TextMeshProUGUI totalStarsText;
    public RectTransform heartIconTransform;
    public RectTransform brokenHeartTransform;
    private bool isAnimatingHeart = false;
    [Header("Bottom Dock - Nút Menu Thu Gọn & Play")]
    public GameObject subButtonsContainer;
    public TextMeshProUGUI playDayBtnText;
    private bool isMenuExpanded = false;

    [Header("Danh Sách 5 Bảng Popup (Để Ẩn Mặc Định)")]
    public GameObject recipeBookPopup;
    public GameObject supplyShopPopup;
    public GameObject trophyShelfPopup;
    public GameObject settingsPopup;
    public GameObject preGamePopup;

    [Header("Hiệu ứng chuyển ngày trên bảng gỗ")]
    public RectTransform dayBannerTransform; // Kéo object bảng gỗ chứa chữ DAY vào đây

    // =========================================================
    // 1. SỔ CÔNG THỨC 2 TRANG (LẬT TỪNG TRANG)
    // =========================================================
    [System.Serializable]
    public class RecipePageUI
    {
        public GameObject pageRoot;
        public Image drinkIcon;
        public TextMeshProUGUI nameAndPriceText;
        public TextMeshProUGUI ingredientsText;
        public Button actionBtn;
        public TextMeshProUGUI actionBtnText;
        public GameObject actionStarIcon;
    }

    [Header("Popup 1: Recipe Book (2 Trang)")]
    public RecipePageUI leftPageUI;
    public RecipePageUI rightPageUI;
    public Button prevPageBtn;
    public Button nextPageBtn;
    public List<Sprite> recipeSprites = new List<Sprite>();
    private int currentSpreadIndex = 0;
 
    // =========================================================
    // 2. CỬA HÀNG 3 MÓN (SUPPLY SHOP)
    // =========================================================
    [Header("Popup 2: Supply Shop (3 Ô Hàng)")]
    public int extraLifeCost = 40;
    public int blenderCost = 60;
    public int doubleStarsCost = 80;

    public Button buyExtraLifeBtn;
    public TextMeshProUGUI shopExtraLifeOwnedText;

    public Button buyBetterBlenderBtn;
    public TextMeshProUGUI shopBlenderOwnedText;

    public Button buyDoubleStarsBtn;
    public TextMeshProUGUI shopDoubleStarsOwnedText;

    // =========================================================
    // 3. KỆ HUY HIỆU CUỘN DỌC (TROPHY SHELF)
    // =========================================================
    [System.Serializable]
    public class TrophyItemUI
    {
        public string trophyTitle;
        public string description;
        public int requiredStars;
        public Image badgeIcon;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI descText;
        public Slider progressSlider;
        public TextMeshProUGUI progressText;
        public Image statusIcon;
    }

    [Header("Popup 3: Trophy Shelf (Scroll View)")]
    public ScrollRect trophyScrollRect;
    public Sprite unlockedTickSprite;
    public Sprite lockedPadlockSprite;
    public List<TrophyItemUI> trophyItems = new List<TrophyItemUI>();

    // =========================================================
    // 4. CÀI ĐẶT (SETTINGS: SLIDER SOUND + CÔNG TẮC MUSIC)
    // =========================================================
    [Header("Popup 4: Settings")]
    public Slider sfxSlider;
    public Image sfxHandleImage;
    public Button musicToggleBtn;
    public RectTransform musicKnobTransform;
    public Image musicKnobImage;

    private readonly Color activeKnobColor = new Color(0.35f, 0.78f, 0.25f, 1f); // Xanh lá mạ ấm
    private readonly Color mutedKnobColor = new Color(0.82f, 0.28f, 0.24f, 1f); // Đỏ gạch giống nút QUIT

    // =========================================================
    // 5. BẢNG CHUẨN BỊ VÀO CA (PRE-GAME POPUP)
    // =========================================================
    [Header("Popup 5: Pre-Game Popup")]
    public TextMeshProUGUI preGameDayTitleText;
    public TextMeshProUGUI preGameMissionText;

    [Header("Booster 1: Better Blender")]
    public TextMeshProUGUI preBlenderCountText;     // Text hiện số lượng đang có (VD: 0, 1, 2...)
    public GameObject preBlenderCheckIcon;          // Icon dấu tích xanh (bật khi chọn USE)
    public Button preBlenderUseBtn;                 // Nút USE ở dưới
    public TextMeshProUGUI preBlenderUseBtnText;    // Text trên nút (USE / EQUIPPED)

    [Header("Booster 2: Double Stars")]
    public TextMeshProUGUI preDoubleStarsCountText;  // Text hiện số lượng đang có
    public GameObject preDoubleStarsCheckIcon;       // Icon dấu tích xanh
    public Button preDoubleStarsUseBtn;              // Nút USE ở dưới
    public TextMeshProUGUI preDoubleStarsUseBtnText; // Text trên nút (USE / EQUIPPED)

    private bool useBlenderThisRun = false;
    private bool useDoubleStarsThisRun = false;

    [Header("Popup 6: Thông báo Công thức mới mở khóa")]
    public GameObject newRecipeUnlockedPopup;       // Bảng thông báo "NEW RECIPE UNLOCKED!"
    public Image newRecipeIcon;                     // Ảnh ly nước mới mở khóa
    public TextMeshProUGUI newRecipeNameText;       // Tên món mới
    public TextMeshProUGUI newRecipeIngredientsText;// Nguyên liệu món mới
    public Button closeNewRecipePopupBtn;           // Nút OK / Đóng bảng này

    private int newlyUnlockedRecipeIndex = -1;      // Lưu vị trí món mới để lật đúng trang Sổ tay

    // =========================================================
    // VÒNG ĐỜI & CẬP NHẬT UI CHUNG
    // =========================================================
    private void Start()
    {
        AudioManager.Instance?.PlayMenuMusic();
        Time.timeScale = 1f;
        CloseAllPopups();
        if (subButtonsContainer != null) subButtonsContainer.SetActive(false);

        if (closeNewRecipePopupBtn != null)
        {
            closeNewRecipePopupBtn.onClick.RemoveAllListeners();
            closeNewRecipePopupBtn.onClick.AddListener(OnCloseNewRecipeUnlockedPopup);
        }

        InitSettingsControls();
        RefreshAllUI();

        if (brokenHeartTransform != null) brokenHeartTransform.gameObject.SetActive(false);

        if (PlayerData.IsContinuingFromWin && PlayerData.CurrentDay > 1)
        {
            StartCoroutine(AnimateDayTransition(PlayerData.CurrentDay - 1, PlayerData.CurrentDay));
        }
        else
        {
            // Nếu không qua hiệu ứng đổi ngày vẫn đảm bảo mở khóa các món đủ sao
            CheckAndUnlockNewRecipes(showPopup: false);

            if (PlayerData.IsReturningFromLose)
            {
                PlayerData.IsReturningFromLose = false;
                StartCoroutine(AnimateHeartBreak());
            }
        }
    }

    private void Update()
    {
        if (!isAnimatingHeart) UpdateHeartHUD();
        EnergyManager.UpdateEnergy();
        UpdateHeartHUD();
    }

    public void RefreshAllUI()
    {
        int day = PlayerData.CurrentDay;
        if (dayBadgeText != null) dayBadgeText.text = $"DAY {day}";
        if (playDayBtnText != null) playDayBtnText.text = $"PLAY DAY {day}";
        if (walletMoneyText != null) walletMoneyText.text = PlayerData.WalletMoney.ToString("N0");
        if (totalStarsText != null) totalStarsText.text = PlayerData.TotalStars.ToString();

        UpdateHeartHUD();
    }

    private void UpdateHeartHUD()
    {
        int currentHearts = EnergyManager.CurrentHearts;

        // Chỉ hiện mỗi con số (1, 2, 3, 4, 5) thay vì "5/5"
        if (heartCountText != null)
            heartCountText.text = currentHearts.ToString();

        if (heartTimerText != null)
        {
            if (currentHearts >= EnergyManager.MAX_HEARTS)
            {
                heartTimerText.text = "Full";
            }
            else
            {
                float remaining = EnergyManager.GetSecondsUntilNextHeart();
                int mins = Mathf.FloorToInt(remaining / 60f);
                int secs = Mathf.FloorToInt(remaining % 60f);
                heartTimerText.text = $"{mins:00}:{secs:00}";
            }
        }
}

    // =========================================================
    // ĐIỀU KHIỂN ĐÓNG / MỞ POPUP & MENU THU GỌN
    // =========================================================
    public void ToggleSubMenu()
    {
        isMenuExpanded = !isMenuExpanded;
        if (subButtonsContainer != null)
        {
            subButtonsContainer.SetActive(isMenuExpanded);
            if (isMenuExpanded)
                StartCoroutine(PopInAnimation(subButtonsContainer.transform));
        }
    }

    public void CloseAllPopups()
    {
        if (recipeBookPopup != null) recipeBookPopup.SetActive(false);
        if (supplyShopPopup != null) supplyShopPopup.SetActive(false);
        if (trophyShelfPopup != null) trophyShelfPopup.SetActive(false);
        if (settingsPopup != null) settingsPopup.SetActive(false);
        if (preGamePopup != null) preGamePopup.SetActive(false);
        if (newRecipeUnlockedPopup != null) newRecipeUnlockedPopup.SetActive(false);
    }

    private void OpenPopupWithEffect(GameObject popupOverlay)
    {
        CloseAllPopups();
        if (popupOverlay == null) return;

        popupOverlay.SetActive(true);
        if (popupOverlay.transform.childCount > 0)
            StartCoroutine(PopInAnimation(popupOverlay.transform.GetChild(0)));
    }

    private IEnumerator AnimateHeartBreak()
    {
        if (heartIconTransform == null || brokenHeartTransform == null) yield break;

        isAnimatingHeart = true;

        // 1. Hiện tạm số tim cũ trong 0.7s để người chơi kịp nhìn thấy
        int newHearts = EnergyManager.CurrentHearts;
        if (heartCountText != null) heartCountText.text = (newHearts + 1).ToString();

        yield return new WaitForSeconds(0.7f);

        // 2. Phát âm thanh vỡ tim & đổi số tim sang số mới
        AudioManager.Instance?.PlayHeartLose();
        if (heartCountText != null) heartCountText.text = newHearts.ToString();

        // Đặt hình trái tim vỡ trùng khít vị trí trái tim chính
        Vector2 startPos = heartIconTransform.anchoredPosition;
        brokenHeartTransform.anchoredPosition = startPos;
        brokenHeartTransform.localRotation = Quaternion.identity;
        brokenHeartTransform.localScale = heartIconTransform.localScale * 1.15f; // Phóng nhẹ lúc mới vỡ
        brokenHeartTransform.gameObject.SetActive(true);

        Image brokenImg = brokenHeartTransform.GetComponent<Image>();
        if (brokenImg != null)
        {
            Color c = brokenImg.color;
            c.a = 1f;
            brokenImg.color = c;
        }

        // 3. Rung nứt trong 0.45s đầu, sau đó xoay nghiêng và rơi rụng xuống trong 1.6s
        float crackDuration = 0.45f;
        float elapsed = 0f;
        while (elapsed < crackDuration)
        {
            elapsed += Time.deltaTime;
            float shake = Random.Range(-6f, 6f);
            brokenHeartTransform.anchoredPosition = startPos + new Vector2(shake, 0f);
            yield return null;
        }

        float fallDuration = 1.6f;
        elapsed = 0f;
        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / fallDuration;

            // Rơi nhanh dần theo gia tốc trọng trường (t * t) xuống 140px
            float dropY = -140f * (t * t);
            float driftX = 18f * t; // Hơi lệch nhẹ sang phải khi rơi
            brokenHeartTransform.anchoredPosition = startPos + new Vector2(driftX, dropY);
            brokenHeartTransform.localRotation = Quaternion.Euler(0f, 0f, -35f * t); // Nghiêng dần 35 độ

            if (brokenImg != null)
            {
                Color c = brokenImg.color;
                c.a = t < 0.4f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.4f) / 0.6f);
                brokenImg.color = c;
            }

            yield return null;
        }

        // 4. Dọn dẹp trả về trạng thái ban đầu
        brokenHeartTransform.anchoredPosition = startPos;
        brokenHeartTransform.localRotation = Quaternion.identity;
        brokenHeartTransform.gameObject.SetActive(false);
        isAnimatingHeart = false;
    }
    private IEnumerator AnimateDayTransition(int oldDay, int newDay)
    {
        if (dayBadgeText != null && dayBannerTransform != null)
        {
            dayBadgeText.text = $"DAY {oldDay}";
            Color originalColor = dayBadgeText.color;
            Vector3 originalScale = dayBannerTransform.localScale;

            yield return new WaitForSeconds(0.6f);

            float shakeDuration = 0.35f;
            float elapsed = 0f;
            Vector3 originalPos = dayBannerTransform.anchoredPosition;

            while (elapsed < shakeDuration)
            {
                elapsed += Time.deltaTime;
                float offsetX = Random.Range(-6f, 6f);
                dayBannerTransform.anchoredPosition = originalPos + new Vector3(offsetX, 0f, 0f);
                dayBannerTransform.localScale = Vector3.Lerp(originalScale, originalScale * 0.85f, elapsed / shakeDuration);
                yield return null;
            }
            dayBannerTransform.anchoredPosition = originalPos;

            dayBadgeText.text = $"DAY {newDay}";
            dayBadgeText.color = new Color(1f, 0.9f, 0.2f);
            AudioManager.Instance?.PlayDayUp();

            float popDuration = 0.45f;
            elapsed = 0f;
            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popDuration;
                float scaleMultiplier = 1f + Mathf.Sin(t * Mathf.PI) * 0.35f;
                dayBannerTransform.localScale = originalScale * scaleMultiplier;
                dayBadgeText.color = Color.Lerp(new Color(1f, 0.9f, 0.2f), originalColor, t);
                yield return null;
            }

            dayBannerTransform.localScale = originalScale;
            dayBadgeText.color = originalColor;
        }
        else if (dayBadgeText != null)
        {
            dayBadgeText.text = $"DAY {newDay}";
        }

        yield return new WaitForSeconds(0.3f);
        CheckAndUnlockNewRecipes(showPopup: true);
    }
    private IEnumerator PopInAnimation(Transform target)
    {
        float duration = 0.12f;
        float elapsed = 0f;
        Vector3 startScale = Vector3.one * 0.85f;
        target.localScale = startScale;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            target.localScale = Vector3.Lerp(startScale, Vector3.one, elapsed / duration);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    public void OpenRecipeBook()
    {
        OpenPopupWithEffect(recipeBookPopup);
        PopulateRecipeBook();
    }

    public void OpenSupplyShop()
    {
        OpenPopupWithEffect(supplyShopPopup);
        RefreshSupplyShopUI();
    }

    public void OpenTrophyShelf()
    {
        OpenPopupWithEffect(trophyShelfPopup);
        RefreshTrophyShelf();
        if (trophyScrollRect != null) trophyScrollRect.verticalNormalizedPosition = 1f;
    }

    public void OpenSettings()
    {
        OpenPopupWithEffect(settingsPopup);
        InitSettingsControls();
    }

    public void OpenPreGamePopup()
    {
        CloseAllPopups();
        useBlenderThisRun = false;      // Mặc định chưa tích chọn để người chơi tự bấm USE
        useDoubleStarsThisRun = false;

        if (preGamePopup != null)
        {
            preGamePopup.SetActive(true);
            RefreshPreGamePopupUI();
        }
    }

    // =========================================================
    // LOGIC POPUP 1: RECIPE BOOK (LẬT TRANG)
    // =========================================================
    private void PopulateRecipeBook()
    {
        int totalRecipes = RecipeDatabase.AllRecipes.Count;
        int totalSpreads = Mathf.CeilToInt(totalRecipes / 2f);
        currentSpreadIndex = Mathf.Clamp(currentSpreadIndex, 0, Mathf.Max(0, totalSpreads - 1));

        int leftIdx = currentSpreadIndex * 2;
        BindRecipeToPage(leftPageUI, leftIdx < totalRecipes ? RecipeDatabase.AllRecipes[leftIdx] : null, leftIdx);

        int rightIdx = leftIdx + 1;
        BindRecipeToPage(rightPageUI, rightIdx < totalRecipes ? RecipeDatabase.AllRecipes[rightIdx] : null, rightIdx);

        if (prevPageBtn != null) prevPageBtn.interactable = currentSpreadIndex > 0;
        if (nextPageBtn != null) nextPageBtn.interactable = currentSpreadIndex < totalSpreads - 1;
    }

    private void BindRecipeToPage(RecipePageUI page, DrinkRecipe recipe, int recipeIndex)
    {
        if (page == null || page.pageRoot == null) return;
        if (recipe == null) { page.pageRoot.SetActive(false); return; }

        page.pageRoot.SetActive(true);
        bool unlocked = RecipeDatabase.IsUnlocked(recipe);

        // Đổi ảnh ly sinh tố tương ứng với từng món
        if (page.drinkIcon != null && recipeIndex < recipeSprites.Count && recipeSprites[recipeIndex] != null)
        {
            page.drinkIcon.sprite = recipeSprites[recipeIndex];
            page.drinkIcon.preserveAspect = true;
            // Tùy chọn: Nếu món chưa mở khóa thì làm tối mờ icon đi một chút cho đẹp
            page.drinkIcon.color = unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f, 1f);
        }

        if (page.nameAndPriceText != null)
            page.nameAndPriceText.text = $"<b>{recipe.drinkName}</b>\n<size=80%>Price: ${recipe.sellPrice}</size>";

        if (page.ingredientsText != null)
            page.ingredientsText.text = string.Join(" + ", recipe.ingredients);

        if (page.actionBtn != null && page.actionBtnText != null)
        {
            page.actionBtn.onClick.RemoveAllListeners();
            page.actionBtn.gameObject.SetActive(!unlocked);

            if (unlocked)
            {
                page.actionBtnText.text = "UNLOCKED";
                if (page.actionStarIcon != null) page.actionStarIcon.SetActive(false);
                page.actionBtn.interactable = false;
            }
            else if (recipe.autoUnlockDay > 0)
            {
                // Món mở khóa tự động theo mốc ngày -> Chỉ hiện thông báo ngày mở
                page.actionBtnText.text = $"DAY {recipe.autoUnlockDay}";
                if (page.actionStarIcon != null) page.actionStarIcon.SetActive(false);
                page.actionBtn.interactable = false;
            }
            else
            {
                // Món cao cấp bán giá cao -> Cho phép dùng Sao để mua trong Sổ tay
                page.actionBtnText.text = $"UNLOCK {recipe.unlockStarCost}";
                if (page.actionStarIcon != null) page.actionStarIcon.SetActive(true);
                page.actionBtn.interactable = PlayerData.TotalStars >= recipe.unlockStarCost;

                DrinkRecipe captured = recipe;
                page.actionBtn.onClick.AddListener(() =>
                {
                    if (PlayerData.TotalStars >= captured.unlockStarCost)
                    {
                        AudioManager.Instance?.PlayRecipeUnlock();
                        PlayerData.TotalStars -= captured.unlockStarCost;
                        PlayerData.UnlockRecipe(captured.id);
                        RefreshAllUI();
                        PopulateRecipeBook();
                    }
                });
            }
        }
    }

    public void OnClickPrevRecipePage()
    {
        if (currentSpreadIndex > 0) { currentSpreadIndex--; PopulateRecipeBook(); }
    }

    public void OnClickNextRecipePage()
    {
        int totalSpreads = Mathf.CeilToInt(RecipeDatabase.AllRecipes.Count / 2f);
        if (currentSpreadIndex < totalSpreads - 1) { currentSpreadIndex++; PopulateRecipeBook(); }
    }

    // =========================================================
    // LOGIC POPUP 2: SUPPLY SHOP (3 MÓN)
    // =========================================================
    public void RefreshSupplyShopUI()
    {
        bool canBuyHeart = EnergyManager.CurrentHearts < EnergyManager.MAX_HEARTS && PlayerData.WalletMoney >= extraLifeCost;
        if (buyExtraLifeBtn != null) buyExtraLifeBtn.interactable = canBuyHeart;
        if (shopExtraLifeOwnedText != null) shopExtraLifeOwnedText.text = $"{EnergyManager.CurrentHearts}/{EnergyManager.MAX_HEARTS}";

        if (buyBetterBlenderBtn != null) buyBetterBlenderBtn.interactable = PlayerData.WalletMoney >= blenderCost;
        if (shopBlenderOwnedText != null) shopBlenderOwnedText.text = $"x{PlayerData.BetterBlenderCount}";

        if (buyDoubleStarsBtn != null) buyDoubleStarsBtn.interactable = PlayerData.WalletMoney >= doubleStarsCost;
        if (shopDoubleStarsOwnedText != null) shopDoubleStarsOwnedText.text = $"x{PlayerData.DoubleStarsCount}";
    }

    public void BuyExtraLife()
    {
        if (PlayerData.WalletMoney >= extraLifeCost && EnergyManager.AddOneHeart())
        {
            PlayerData.WalletMoney -= extraLifeCost;
            RefreshAllUI();
            RefreshSupplyShopUI();
        }
    }

    public void BuyBetterBlender()
    {
        if (PlayerData.WalletMoney >= blenderCost)
        {
            PlayerData.WalletMoney -= blenderCost;
            PlayerData.BetterBlenderCount++;
            RefreshAllUI();
            RefreshSupplyShopUI();
            RefreshPreGamePopupUI();
        }
    }

    public void BuyDoubleStars()
    {
        if (PlayerData.WalletMoney >= doubleStarsCost)
        {
            PlayerData.WalletMoney -= doubleStarsCost;
            PlayerData.DoubleStarsCount++;
            RefreshAllUI();
            RefreshSupplyShopUI();
            RefreshPreGamePopupUI();
        }
    }

    // =========================================================
    // LOGIC POPUP 3: TROPHY SHELF
    // =========================================================
    public void RefreshTrophyShelf()
    {
        int earnedStars = PlayerData.LifetimeStarsEarned;
        foreach (var item in trophyItems)
        {
            bool isUnlocked = earnedStars >= item.requiredStars;
            if (item.titleText != null) item.titleText.text = item.trophyTitle;
            if (item.descText != null) item.descText.text = item.description;

            if (item.badgeIcon != null)
                item.badgeIcon.color = isUnlocked ? Color.white : new Color(0.12f, 0.12f, 0.12f, 0.85f);

            if (item.progressSlider != null)
            {
                item.progressSlider.maxValue = item.requiredStars;
                item.progressSlider.value = Mathf.Min(earnedStars, item.requiredStars);
            }

            if (item.progressText != null)
                item.progressText.text = isUnlocked ? $"{item.requiredStars} / {item.requiredStars} <voffset=0.1em><sprite=0></voffset>" : $"{earnedStars} / {item.requiredStars} <voffset=0.1em><sprite=0></voffset>";

            if (item.statusIcon != null)
                item.statusIcon.sprite = isUnlocked ? unlockedTickSprite : lockedPadlockSprite;
        }
    }

    // =========================================================
    // LOGIC POPUP 4: SETTINGS (SOUND SLIDER + MUSIC SWITCH)
    // =========================================================
    private void InitSettingsControls()
    {
        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerData.SfxVolume;
            if (sfxHandleImage != null)
                sfxHandleImage.color = sfxSlider.value > 0.01f ? activeKnobColor : mutedKnobColor;

            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.onValueChanged.AddListener(val =>
            {
                AudioManager.Instance?.SetSfxVolume(val);
                if (sfxHandleImage != null)
                    sfxHandleImage.color = val > 0.01f ? activeKnobColor : mutedKnobColor;
            });
        }

        if (musicToggleBtn != null)
        {
            musicToggleBtn.onClick.RemoveAllListeners();
            musicToggleBtn.onClick.AddListener(OnClickToggleMusic);
        }
        UpdateMusicSwitchUI();
    }

    public void OnClickToggleMusic()
    {
        bool isTurningOn = PlayerData.MusicVolume <= 0.01f;
        AudioManager.Instance?.SetMusicVolume(isTurningOn ? 0.8f : 0f);
        UpdateMusicSwitchUI();
    }
    private void UpdateMusicSwitchUI()
    {
        bool isOn = PlayerData.MusicVolume > 0.01f;
        if (musicKnobTransform != null)
            musicKnobTransform.anchoredPosition = new Vector2(isOn ? 30f : -30f, 0f);
        if (musicKnobImage != null)
            musicKnobImage.color = isOn ? activeKnobColor : mutedKnobColor;
    }

    public void OnClickRestartProgress()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        RefreshAllUI();
        CloseAllPopups();
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    // =========================================================
    // LOGIC POPUP 5: PRE-GAME & VÀO MÀN CHƠI
    // =========================================================
   
    public void RefreshPreGamePopupUI()
    {
        int day = PlayerData.CurrentDay;
        if (preGameDayTitleText != null) preGameDayTitleText.text = $"DAY {day}";
        int targetMoney = 40 + (day-1) * 30;
        if (preGameMissionText != null) preGameMissionText.text = $"Target: {targetMoney}$";

        // --- Ô 1: BETTER BLENDER ---
        int blenderCount = PlayerData.BetterBlenderCount;
        if (preBlenderCountText != null) preBlenderCountText.text = blenderCount.ToString();
        if (preBlenderCheckIcon != null) preBlenderCheckIcon.SetActive(useBlenderThisRun);

        if (preBlenderUseBtn != null)
            preBlenderUseBtn.interactable = blenderCount > 0; // Chỉ bấm được khi trong túi có >= 1 món

        if (preBlenderUseBtnText != null)
            preBlenderUseBtnText.text = useBlenderThisRun ? "USING" : "USE";

        // --- Ô 2: DOUBLE STARS ---
        int starsCount = PlayerData.DoubleStarsCount;
        if (preDoubleStarsCountText != null) preDoubleStarsCountText.text = starsCount.ToString();
        if (preDoubleStarsCheckIcon != null) preDoubleStarsCheckIcon.SetActive(useDoubleStarsThisRun);

        if (preDoubleStarsUseBtn != null)
            preDoubleStarsUseBtn.interactable = starsCount > 0;

        if (preDoubleStarsUseBtnText != null)
            preDoubleStarsUseBtnText.text = useDoubleStarsThisRun ? "USING" : "USE";
    }
    private void UpdatePreGameSlot(int count, TextMeshProUGUI countTxt, GameObject checkIcon, Button buyBtn, int cost)
    {
        bool hasItem = count > 0;
        if (countTxt != null) countTxt.text = hasItem ? count.ToString() : "+";
        if (checkIcon != null) checkIcon.SetActive(hasItem);
        if (buyBtn != null) buyBtn.interactable = PlayerData.WalletMoney >= cost;
    }
    public void OnClickToggleUseBlender()
    {
        if (PlayerData.BetterBlenderCount <= 0) return;
        useBlenderThisRun = !useBlenderThisRun; // Bật / Tắt icon dấu tích
        RefreshPreGamePopupUI();
    }

    // Gắn vào OnClick của nút USE bên Double Stars
    public void OnClickToggleUseDoubleStars()
    {
        if (PlayerData.DoubleStarsCount <= 0) return;
        useDoubleStarsThisRun = !useDoubleStarsThisRun; // Bật / Tắt icon dấu tích
        RefreshPreGamePopupUI();
    }

    // Khi bấm nút START mới trừ 1 tim và trừ 1 lượt vật phẩm đang được tích chọn
    public void OnClickConfirmStartDay()
    {
        if (EnergyManager.CurrentHearts <= 0)
        {
            OpenSupplyShop();
            return;
        }

        PlayerData.IsContinuingFromWin = false;
        PlayerData.IsReturningFromLose = false;

        if (useBlenderThisRun && PlayerData.BetterBlenderCount > 0)
            PlayerData.BetterBlenderCount -= 1;

        if (useDoubleStarsThisRun && PlayerData.DoubleStarsCount > 0)
            PlayerData.DoubleStarsCount -= 1;

        PlayerPrefs.SetInt("Active_BetterBlender", useBlenderThisRun ? 1 : 0);
        PlayerPrefs.SetInt("Active_DoubleStars", useDoubleStarsThisRun ? 1 : 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameplaySceneName);
    }

    //Mở món khi đúng day chia hết cho 3
    private void CheckAndUnlockNewRecipes(bool showPopup)
    {
        if (RecipeDatabase.AllRecipes == null) return;

        newlyUnlockedRecipeIndex = -1;
        DrinkRecipe firstNewRecipe = null;

        for (int i = 0; i < RecipeDatabase.AllRecipes.Count; i++)
        {
            DrinkRecipe recipe = RecipeDatabase.AllRecipes[i];
            if (recipe == null) continue;

            // Chỉ tự động mở khóa các món được gán mốc ngày (Day 3, Day 6...)
            if (recipe.autoUnlockDay > 0
                && !RecipeDatabase.IsUnlocked(recipe)
                && PlayerData.CurrentDay >= recipe.autoUnlockDay)
            {
                PlayerData.UnlockRecipe(recipe.id);
                if (firstNewRecipe == null)
                {
                    firstNewRecipe = recipe;
                    newlyUnlockedRecipeIndex = i;
                }
            }
        }

        // Nếu có công thức mới mở khóa theo ngày -> Bật bảng bung nảy & phát nhạc
        if (showPopup && firstNewRecipe != null && newRecipeUnlockedPopup != null)
        {
            AudioManager.Instance?.PlayRecipeUnlock();

            if (newRecipeIcon != null && newlyUnlockedRecipeIndex < recipeSprites.Count && recipeSprites[newlyUnlockedRecipeIndex] != null)
            {
                newRecipeIcon.sprite = recipeSprites[newlyUnlockedRecipeIndex];
                newRecipeIcon.preserveAspect = true;
            }

            if (newRecipeNameText != null)
                newRecipeNameText.text = firstNewRecipe.drinkName;

            if (newRecipeIngredientsText != null)
                newRecipeIngredientsText.text = string.Join(" + ", firstNewRecipe.ingredients);

            newRecipeUnlockedPopup.SetActive(true);

            Transform panelCard = newRecipeUnlockedPopup.transform.childCount > 0
                ? newRecipeUnlockedPopup.transform.GetChild(0)
                : newRecipeUnlockedPopup.transform;

            StartCoroutine(PopBurstAnimation(panelCard));
        }
    }

    //tạo cảm giác bảng bung nở bật ra dứt khoát từ tâm với độ nảy đàn hồi
    private IEnumerator PopBurstAnimation(Transform target)
    {
        if (target == null) yield break;

        // Nhịp 1: Bung vọt từ rất nhỏ (0.2) lên quá cỡ (1.14) trong 0.22s
        float expandDuration = 0.22f;
        float elapsed = 0f;
        Vector3 startScale = Vector3.one * 0.2f;
        Vector3 peakScale = Vector3.one * 1.14f;
        target.localScale = startScale;

        while (elapsed < expandDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / expandDuration;
            // EaseOutQuad giúp tốc độ bung nhanh lúc đầu và hãm êm ở đỉnh
            float eased = 1f - (1f - t) * (1f - t);
            target.localScale = Vector3.LerpUnclamped(startScale, peakScale, eased);
            yield return null;
        }

        // Nhịp 2: Thu hồi nảy nhẹ về kích thước chuẩn (1.0) trong 0.14s
        float settleDuration = 0.14f;
        elapsed = 0f;
        while (elapsed < settleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / settleDuration;
            target.localScale = Vector3.Lerp(peakScale, Vector3.one, t);
            yield return null;
        }
        
        target.localScale = Vector3.one;
    }

    // Gắn vào nút Đóng / OK của bảng công thức mới -> Tự động mở Sổ tay đúng trang món đó
    public void OnCloseNewRecipeUnlockedPopup()
    {
        AudioManager.Instance?.PlayButtonClick();
        if (newRecipeUnlockedPopup != null) newRecipeUnlockedPopup.SetActive(false);

        if (newlyUnlockedRecipeIndex >= 0)
        {
            // Tính số trang đôi (mỗi trang đôi chứa 2 món: index 0-1 là spread 0, 2-3 là spread 1...)
            currentSpreadIndex = newlyUnlockedRecipeIndex / 2;
        }

        OpenRecipeBook();
    }
}
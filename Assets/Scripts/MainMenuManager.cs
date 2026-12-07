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

    // =========================================================
    // VÒNG ĐỜI & CẬP NHẬT UI CHUNG
    // =========================================================
    private void Start()
    {
        AudioManager.Instance?.PlayMenuMusic();
        Time.timeScale = 1f;
        CloseAllPopups();
        if (subButtonsContainer != null) subButtonsContainer.SetActive(false);

        InitSettingsControls();
        RefreshAllUI();

        if (PlayerData.IsContinuingFromWin && PlayerData.CurrentDay > 1)
        {
            StartCoroutine(AnimateDayTransition(PlayerData.CurrentDay - 1, PlayerData.CurrentDay));
        }
    }

    private void Update()
    {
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
    }

    private void OpenPopupWithEffect(GameObject popupOverlay)
    {
        CloseAllPopups();
        if (popupOverlay == null) return;

        popupOverlay.SetActive(true);
        if (popupOverlay.transform.childCount > 0)
            StartCoroutine(PopInAnimation(popupOverlay.transform.GetChild(0)));
    }

    private IEnumerator AnimateDayTransition(int oldDay, int newDay)
    {
        if (dayBadgeText == null || dayBannerTransform == null) yield break;

        // 1. Hiện lại ngày cũ trước để người chơi kịp nhìn thấy
        dayBadgeText.text = $"DAY {oldDay}";
        Color originalColor = dayBadgeText.color;
        Vector3 originalScale = dayBannerTransform.localScale;

        yield return new WaitForSeconds(0.6f);

        // 2. Rung lắc & thu nhỏ lấy đà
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

        // 3. Đổi sang ngày mới + Phát nhạc ngắn + Phóng to & Lóe sáng vàng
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
            if (page.actionBtn != null && page.actionBtnText != null)
            {
                page.actionBtn.onClick.RemoveAllListeners();
                // Ẩn luôn nút nếu đã mở khóa, chỉ hiện nút khi chưa mở khóa
                page.actionBtn.gameObject.SetActive(!unlocked);
                if (unlocked)
                {
                    page.actionBtnText.text = "UNLOCKED";
                    if (page.actionStarIcon != null) page.actionStarIcon.SetActive(false); // Ẩn sao khi đã mở
                    page.actionBtn.interactable = false;
                }
                else
                {
                    page.actionBtnText.text = $"UNLOCK {recipe.unlockStarCost}"; // Bỏ ký tự ★ gây ô vuông
                    if (page.actionStarIcon != null) page.actionStarIcon.SetActive(true);  // Hiện hình sao vàng
                    page.actionBtn.interactable = PlayerData.TotalStars >= recipe.unlockStarCost;

                    DrinkRecipe captured = recipe;
                    page.actionBtn.onClick.AddListener(() =>
                    {
                        if (PlayerData.TotalStars >= captured.unlockStarCost)
                        {
                            PlayerData.TotalStars -= captured.unlockStarCost;
                            PlayerData.UnlockRecipe(captured.id);
                            RefreshAllUI();
                            PopulateRecipeBook();
                        }
                    });
                }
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
        // Chỉ trừ tim nếu KHÔNG phải đi tiếp từ một ván thắng
        if (!PlayerData.IsContinuingFromWin)
        {
            if (!EnergyManager.TryConsumeHeart())
            {
                OpenSupplyShop();
                return;
            }
        }

        // Reset lại cờ sau khi đã vào màn chơi mới
        PlayerData.IsContinuingFromWin = false;

        if (useBlenderThisRun && PlayerData.BetterBlenderCount > 0)
            PlayerData.BetterBlenderCount -= 1;

        if (useDoubleStarsThisRun && PlayerData.DoubleStarsCount > 0)
            PlayerData.DoubleStarsCount -= 1;

        PlayerPrefs.SetInt("Active_BetterBlender", useBlenderThisRun ? 1 : 0);
        PlayerPrefs.SetInt("Active_DoubleStars", useDoubleStarsThisRun ? 1 : 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameplaySceneName);
    }

}
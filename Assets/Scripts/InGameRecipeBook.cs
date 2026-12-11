using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InGameRecipeBook : MonoBehaviour
{
    [Header("UI Điều khiển chính")]
    public Button recipeBookButton;
    public TextMeshProUGUI priceTagText; // Kéo Text nhỏ "-$100" gắn ở góc nút Sổ tay vào đây
    public GameObject recipeBookPopup;
    public GameObject pausePopup; // Để tránh mở đè khi đang Pause
    public Button prevPageBtn;
    public Button nextPageBtn;

    [Header("Cài đặt phí mở sổ")]
    public int openCost = 100;

    [Header("Trang Trái (LeftPage)")]
    public Image leftIcon;
    public TextMeshProUGUI leftNameText;
    public TextMeshProUGUI leftIngredientsText;
    public GameObject leftActionBtn;

    [Header("Trang Phải (RightPage)")]
    public Image rightIcon;
    public TextMeshProUGUI rightNameText;
    public TextMeshProUGUI rightIngredientsText;
    public GameObject rightActionBtn;

    private bool hasOpenedThisDay = false;
    private List<DrinkRecipe> recipesToShow = new List<DrinkRecipe>();
    private int currentPageIndex = 0;

    private void Start()
    {
        hasOpenedThisDay = false;

        if (recipeBookButton != null)
        {
            recipeBookButton.onClick.RemoveAllListeners();
            recipeBookButton.onClick.AddListener(OpenRecipeBookOnce);
        }

        if (prevPageBtn != null)
        {
            prevPageBtn.onClick.RemoveAllListeners();
            prevPageBtn.onClick.AddListener(PrevPage);
        }

        if (nextPageBtn != null)
        {
            nextPageBtn.onClick.RemoveAllListeners();
            nextPageBtn.onClick.AddListener(NextPage);
        }

        if (recipeBookPopup != null)
            recipeBookPopup.SetActive(false);

        UpdateButtonState();
    }

    private void Update()
    {
        if (!hasOpenedThisDay)
            UpdateButtonState();
    }

    private void UpdateButtonState()
    {
        bool canAfford = PlayerData.WalletMoney >= openCost;

        if (recipeBookButton != null)
            recipeBookButton.interactable = !hasOpenedThisDay && canAfford;

        if (priceTagText != null)
        {
            if (hasOpenedThisDay)
                priceTagText.text = "USED";
            else
            {
                priceTagText.text = $"-${openCost}";
                priceTagText.color = canAfford ? new Color(1f, 0.85f, 0.2f) : new Color(0.9f, 0.3f, 0.3f); // Vàng nếu đủ tiền, đỏ nếu thiếu
            }
        }
    }

    public void OpenRecipeBookOnce()
    {
        if (pausePopup != null && pausePopup.activeSelf) return;
        if (hasOpenedThisDay) return;

        if (PlayerData.WalletMoney < openCost)
        {
            AudioManager.Instance?.PlayWrongSlice();
            return;
        }

        // Trừ $100 và khóa luôn nút cho cả màn (Cách 2)
        PlayerData.WalletMoney -= openCost;
        if (MoneyManager.Instance != null)
        {
            MoneyManager.Instance.walletMoney = PlayerData.WalletMoney;
        }
        DayManager.Instance?.UpdateGoalUI();

        hasOpenedThisDay = true;
        UpdateButtonState();
        AudioManager.Instance?.PlayButtonClick();

        recipesToShow = RecipeDatabase.GetUnlockedRecipes(false);
        currentPageIndex = 0;
        RefreshPages();

        if (recipeBookPopup != null)
            recipeBookPopup.SetActive(true);

        Time.timeScale = 0f;
    }

    public void CloseRecipeBook()
    {
        AudioManager.Instance?.PlayButtonClick();
        if (recipeBookPopup != null)
            recipeBookPopup.SetActive(false);

        Time.timeScale = 1f;
    }

    public void NextPage()
    {
        if (currentPageIndex + 2 < recipesToShow.Count)
        {
            currentPageIndex += 2;
            RefreshPages();
        }
    }

    public void PrevPage()
    {
        if (currentPageIndex - 2 >= 0)
        {
            currentPageIndex -= 2;
            RefreshPages();
        }
    }

    private void RefreshPages()
    {
        if (leftActionBtn != null) leftActionBtn.SetActive(false);
        if (rightActionBtn != null) rightActionBtn.SetActive(false);

        if (currentPageIndex < recipesToShow.Count)
        {
            DrinkRecipe leftRecipe = recipesToShow[currentPageIndex];
            if (leftIcon != null)
            {
                leftIcon.gameObject.SetActive(true);
                Sprite sp = Resources.Load<Sprite>("Drinks/" + leftRecipe.id) ?? Resources.Load<Sprite>(leftRecipe.id);
                if (sp != null) leftIcon.sprite = sp;
            }
            if (leftNameText != null) leftNameText.text = leftRecipe.drinkName;
            if (leftIngredientsText != null) leftIngredientsText.text = string.Join("\n", leftRecipe.ingredients);
        }

        if (currentPageIndex + 1 < recipesToShow.Count)
        {
            DrinkRecipe rightRecipe = recipesToShow[currentPageIndex + 1];
            if (rightIcon != null)
            {
                rightIcon.gameObject.SetActive(true);
                Sprite sp = Resources.Load<Sprite>("Drinks/" + rightRecipe.id) ?? Resources.Load<Sprite>(rightRecipe.id);
                if (sp != null) rightIcon.sprite = sp;
            }
            if (rightNameText != null) rightNameText.text = rightRecipe.drinkName;
            if (rightIngredientsText != null) rightIngredientsText.text = string.Join("\n", rightRecipe.ingredients);
        }
        else
        {
            if (rightIcon != null) rightIcon.gameObject.SetActive(false);
            if (rightNameText != null) rightNameText.text = "";
            if (rightIngredientsText != null) rightIngredientsText.text = "";
        }

        if (prevPageBtn != null) prevPageBtn.interactable = (currentPageIndex > 0);
        if (nextPageBtn != null) nextPageBtn.interactable = (currentPageIndex + 2 < recipesToShow.Count);
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InGameRecipeBook : MonoBehaviour
{
    [Header("UI Điều khiển chính")]
    public Button recipeBookButton;
    public GameObject recipeBookPopup;
    public Button prevPageBtn;
    public Button nextPageBtn;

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
            recipeBookButton.interactable = true;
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
    }

    public void OpenRecipeBookOnce()
    {
        if (hasOpenedThisDay) return;
        hasOpenedThisDay = true;

        if (recipeBookButton != null)
            recipeBookButton.interactable = false;

        // Lấy danh sách các món đã mở khóa (hoặc toàn bộ công thức từ RecipeDatabase)
        recipesToShow = RecipeDatabase.GetUnlockedRecipes(false);
        currentPageIndex = 0;
        RefreshPages();

        if (recipeBookPopup != null)
            recipeBookPopup.SetActive(true);

        Time.timeScale = 0f;
    }

    public void CloseRecipeBook()
    {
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
        // Ẩn 2 nút mua/mở khóa khi đang ở trong màn chơi
        if (leftActionBtn != null) leftActionBtn.SetActive(false);
        if (rightActionBtn != null) rightActionBtn.SetActive(false);

        // Hiển thị Trang Trái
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

        // Hiển thị Trang Phải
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

        // Bật/tắt nút lật trang ở đầu hoặc cuối sách
        if (prevPageBtn != null) prevPageBtn.interactable = (currentPageIndex > 0);
        if (nextPageBtn != null) nextPageBtn.interactable = (currentPageIndex + 2 < recipesToShow.Count);
    }
}
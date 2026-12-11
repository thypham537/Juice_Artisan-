using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OrderManager : MonoBehaviour
{
    public static OrderManager Instance { get; private set; }

    [Header("Cài đặt thời gian & Đơn hàng")]
    public float timePerFruit = 7f;
    public float randomTimeVariance = 3f;
    public OrderBillUI orderBillUI;

    [Header("Trạng thái Đơn hiện tại")]
    public DrinkRecipe currentRecipe;
    public List<string> remainingIngredients = new List<string>();
    public bool isVipOrder = false;
    public int serveCombo = 0;

    private float maxOrderTimer;
    private float currentTimer;
    private bool isOrderActive = false;
    private bool isProcessingFail = false;
    private int lastTickSecond = -1; // Chống phát tiếng tích tắc 60 lần/giây

    // Theo dõi One-Slice Combo cho Khách VIP
    private int lastSliceStrokeId = -1;
    private List<string> currentStrokeSliced = new List<string>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void StartNewOrderLoop()
    {
        StopAllCoroutines();
        serveCombo = 0;
        DayManager.Instance?.UpdateComboUI(serveCombo);
        isProcessingFail = false;
        GenerateNewOrder();
    }

    public void StopOrderLoop()
    {
        isOrderActive = false;
        StopAllCoroutines();
    }

    private void Update()
    {
        if (!isOrderActive || isProcessingFail || (DayManager.Instance != null && !DayManager.Instance.isDayActive))
            return;

        currentTimer -= Time.deltaTime;
        if (orderBillUI != null)
            orderBillUI.UpdateTimer(currentTimer, maxOrderTimer);

        // Phát tiếng đồng hồ tích tắc khi còn 3 giây cuối (ở các mốc 3s, 2s, 1s)
        if (currentTimer > 0f && currentTimer <= 3f)
        {
            int currentSec = Mathf.CeilToInt(currentTimer);
            if (currentSec != lastTickSecond)
            {
                lastTickSecond = currentSec;
                AudioManager.Instance?.PlayCountdownTick();
            }
        }

        // Trễ đơn (Burned Order)
        if (currentTimer <= 0f)
        {
            FailCurrentOrder("HẾT GIỜ!");
        }
    }

    public void GenerateNewOrder()
    {
        if (DayManager.Instance != null && !DayManager.Instance.isDayActive) return;

        // Cứ sau 3 đơn thành công liên tiếp -> xuất hiện Khách VIP (chỉ chọn món 1 nhát chém)
        isVipOrder = (serveCombo > 0 && serveCombo % 3 == 0);

        List<DrinkRecipe> pool = RecipeDatabase.GetUnlockedRecipes(onlyOneSliceCompatible: isVipOrder);
        if (pool.Count == 0) pool = RecipeDatabase.GetUnlockedRecipes(false);

        currentRecipe = pool[Random.Range(0, pool.Count)];
        remainingIngredients = new List<string>(currentRecipe.ingredients);
        int day = PlayerData.CurrentDay;
        // Mỗi ngày giảm 0.35s cho mỗi loại trái cây, thấp nhất là 3.5s/trái
        float scaledTimePerFruit = Mathf.Max(3.5f, timePerFruit - (day - 1) * 0.35f);

        maxOrderTimer = (currentRecipe.ingredients.Count * scaledTimePerFruit) + Random.Range(0f, randomTimeVariance);
        currentTimer = maxOrderTimer;
        lastTickSecond = -1; // Reset bộ đếm tích tắc cho đơn mới
        isOrderActive = true;
        isProcessingFail = false;
        currentStrokeSliced.Clear();

        if (orderBillUI != null)
        {
            orderBillUI.ShowSecretDrinkBill(currentRecipe, isVipOrder, maxOrderTimer);
        }

        DialogueTutorial.Instance?.TryTriggerVipTutorial(isVipOrder);
    }

    private int FindIngredientIndex(List<string> list, string ingredientName)
    {
        if (list == null || string.IsNullOrWhiteSpace(ingredientName)) return -1;
        string target = ingredientName.Trim();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].Trim().Equals(target, System.StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    public void OnIngredientCompleted(string ingredientName, Vector3 worldPos, int strokeId)
    {
        if (!isOrderActive || isProcessingFail) return;

        // Xử lý riêng cho Đơn Khách VIP (One-Slice Combo)
        if (isVipOrder)
        {
            if (strokeId != lastSliceStrokeId)
            {
                lastSliceStrokeId = strokeId;
                currentStrokeSliced.Clear();
                remainingIngredients = new List<string>(currentRecipe.ingredients);
            }

            int vipIdx = FindIngredientIndex(remainingIngredients, ingredientName);
            if (vipIdx >= 0)
            {
                remainingIngredients.RemoveAt(vipIdx);
                currentStrokeSliced.Add(ingredientName);

                if (remainingIngredients.Count == 0)
                    CompleteCurrentOrder(worldPos);
            }
            else
            {
                FailCurrentOrder("SPOILED!");
            }
            return;
        }

        // Xử lý Đơn Thường (chém quả nào trước cũng được)
        int idx = FindIngredientIndex(remainingIngredients, ingredientName);
        if (idx >= 0)
        {
            remainingIngredients.RemoveAt(idx);
            int doneCount = currentRecipe.ingredients.Count - remainingIngredients.Count;

            if (orderBillUI != null)
                orderBillUI.UpdateSecretProgress(doneCount, currentRecipe.ingredients.Count);

            if (remainingIngredients.Count == 0)
                CompleteCurrentOrder(worldPos);
        }
        else
        {
            FailCurrentOrder("SPOILED!");
        }
    }
    public void OnBombSliced()
    {
        if (!isOrderActive || isProcessingFail) return;
        FailCurrentOrder("BOOM!");
    }

    // Nút gợi ý nhanh (-$20) trên Bill nếu người chơi quên công thức
    public void UseRecipeHint()
    {
        if (!isOrderActive || isProcessingFail || currentRecipe == null) return;
        if (PlayerData.WalletMoney < 20) return;

        PlayerData.WalletMoney -= 20;
        if (MoneyManager.Instance != null) MoneyManager.Instance.walletMoney = PlayerData.WalletMoney;

        if (orderBillUI != null)
            orderBillUI.RevealHintTemporarily(currentRecipe.ingredients, 2.5f);
    }

    private void CompleteCurrentOrder(Vector3 slicePos)
    {
        AudioManager.Instance?.PlayServeDrink();
        isOrderActive = false;
        serveCombo++;
        DayManager.Instance?.UpdateComboUI(serveCombo);
        bool isFastDelivery = currentTimer > (maxOrderTimer * 0.5f);
        int tip = isFastDelivery ? (MoneyManager.Instance != null ? MoneyManager.Instance.GetTipBonus() : 5) : 0;
        int price = isVipOrder ? Mathf.RoundToInt(currentRecipe.sellPrice * 1.5f) : currentRecipe.sellPrice;

        if (isVipOrder)
        {
            PlayerData.TotalStars += 1;
        }

        MoneyManager.Instance?.AddOrderIncome(price, tip, slicePos);

        if (DayManager.Instance != null && DayManager.Instance.isDayActive)
            GenerateNewOrder();
    }

    private void FailCurrentOrder(string reason)
    {
        isOrderActive = false;
        isProcessingFail = true;
        serveCombo = 0;
        DayManager.Instance?.UpdateComboUI(serveCombo);

        // Phát tiếng báo hiệu chém sai (nếu không phải bom nổ vì bom đã có tiếng nổ riêng)
        if (reason != "BOOM!")
            AudioManager.Instance?.PlayWrongSlice();

        DayManager.Instance?.LoseOneLife();

        // Sinh đơn mới ngay lập tức (không chờ 2s nữa) nếu người chơi vẫn còn mạng & còn giờ
        if (DayManager.Instance != null && DayManager.Instance.isDayActive)
            GenerateNewOrder();
        else if (orderBillUI != null)
            orderBillUI.ShowSpoiledAndHide(reason);
    }
}
using UnityEngine;
using TMPro;

public class MoneyManager : MonoBehaviour
{
    public static MoneyManager Instance { get; private set; }

    [Header("Doanh thu & Ví")]
    public int dailyRevenue = 0;
    public int dailyTips = 0;
    public int walletMoney = 0;
    public bool hasBetterBlenderToday = false;

    [Header("Hiệu ứng Đồng xu bay")]
    public GameObject flyingCoinPrefab;
    public Transform canvasTransform;
    public TextMeshProUGUI floatingScoreText;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        walletMoney = PlayerData.WalletMoney;
    }

    public void ResetDailyRevenue()
    {
        dailyRevenue = 0;
        dailyTips = 0;
    }

    public int GetTipBonus()
    {
        // Better Blender tăng gấp đôi tiền thưởng Tip trong ngày hôm nay
        return hasBetterBlenderToday ? 10 : 5;
    }

    public void AddOrderIncome(int basePrice, int tipAmount, Vector3 sliceWorldPos)
    {
        int total = basePrice + tipAmount;

        if (flyingCoinPrefab != null && canvasTransform != null && DayManager.Instance?.goalNoteRect != null)
        {
            Vector2 screenPos = Camera.main.WorldToScreenPoint(sliceWorldPos);
            GameObject coin = Instantiate(flyingCoinPrefab, canvasTransform);
            coin.GetComponent<RectTransform>().position = screenPos;

            FlyingCoin fc = coin.GetComponent<FlyingCoin>();
            if (fc != null)
            {
                fc.Initialize(DayManager.Instance.goalNoteRect, () => ApplyEarnedMoney(basePrice, tipAmount));
                return;
            }
        }

        ApplyEarnedMoney(basePrice, tipAmount);
    }

    private void ApplyEarnedMoney(int basePrice, int tipAmount)
    {
        int total = basePrice + tipAmount;
        dailyRevenue += total;
        dailyTips += tipAmount;
        walletMoney += total;

        // Lưu vĩnh viễn vào PlayerData để ra MainMenu mở khóa công thức / mua Buff
        PlayerData.WalletMoney = walletMoney;

        GameManager.Instance?.IncreaseScore(total);
        DayManager.Instance?.UpdateGoalUI();
        DayManager.Instance?.CheckDayWinCondition(dailyRevenue);
    }
}
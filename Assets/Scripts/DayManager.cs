using UnityEngine;
using TMPro;

public class DayManager : MonoBehaviour
{
    public static DayManager Instance { get; private set; }

    [Header("Cấu hình Ngày & Mục tiêu")]
    public int currentDay = 1;
    public int baseTargetMoney = 60;
    public int currentTargetMoney = 60;

    [Header("Mạng chơi (Lives)")]
    public int baseMaxLives = 3;
    public int maxLives = 3;
    public int currentLives = 3;
    public bool isDayActive = false;

    [Header("UI Giấy Note Góc Trái")]
    public RectTransform goalNoteRect;
    public TextMeshProUGUI dayTitleText;
    public TextMeshProUGUI levelGoalText;
    public TextMeshProUGUI comboText;
    private Coroutine comboPunchRoutine;

    [Header("Tham chiếu hệ thống")]
    public Spawner spawner;

    public bool doubleStarsActiveToday = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        AudioManager.Instance?.PlayGameplayMusic();
        // Đọc đúng ngày hiện tại đang lưu trong PlayerData thay vì luôn bắt đầu từ 1
        currentDay = PlayerData.CurrentDay;
        StartDay(currentDay);
    }

    public void StartDay(int day)
    {
        currentTargetMoney = PlayerData.GetDailyTargetMoney(day);

        // Kích hoạt Buff tiêu hao 1 ngày từ Shop (nếu người chơi đã mua)
        maxLives = baseMaxLives + (PlayerData.HasExtraLifeBuff ? 1 : 0);
        doubleStarsActiveToday = PlayerData.HasDoubleStarsBuff;
        if (MoneyManager.Instance != null)
            MoneyManager.Instance.hasBetterBlenderToday = PlayerData.HasBetterBlenderBuff;

        // Tiêu hao Buff ngay khi bắt đầu ca làm việc (chỉ có hiệu lực 1 ngày)
        PlayerData.ConsumeDailyBoosters();

        currentLives = maxLives;
        isDayActive = true;

        MoneyManager.Instance?.ResetDailyRevenue();
        UpdateGoalUI();

        if (spawner != null) spawner.enabled = true;
        OrderManager.Instance?.StartNewOrderLoop();
    }

    public void UpdateGoalUI()
    {
        int rev = MoneyManager.Instance != null ? MoneyManager.Instance.dailyRevenue : 0;
        if (dayTitleText != null) dayTitleText.text = $"DAY {currentDay}";
        if (levelGoalText != null) levelGoalText.text = $"${rev} / ${currentTargetMoney}";
    }

    public void CheckDayWinCondition(int currentRevenue)
    {
        if (!isDayActive) return;

        if (currentRevenue >= currentTargetMoney)
        {
            isDayActive = false;
            if (spawner != null) spawner.enabled = false;
            OrderManager.Instance?.StopOrderLoop();

            // Đánh dấu vừa thắng màn để MainMenu chạy hiệu ứng lên ngày và bật bảng mở khóa công thức
            PlayerData.IsContinuingFromWin = true;
            PlayerData.IsReturningFromLose = false;

            // Tính số sao đạt được (tối đa 3 sao, nhân đôi nếu có Buff Double Stars)
            int baseStars = Mathf.Clamp(currentLives, 1, 3);
            int earnedStars = doubleStarsActiveToday ? baseStars * 2 : baseStars;

            ResultManager.Instance?.ShowResult(true, currentDay, currentRevenue, currentTargetMoney, baseStars, earnedStars);
        }
    }

    public void LoseOneLife()
    {
        if (!isDayActive) return;

        currentLives--;
        GameManager.Instance?.LoseLife(); // Giữ hiệu ứng dấu X đỏ của game gốc

        if (currentLives <= 0)
        {
            isDayActive = false;
            if (spawner != null) spawner.enabled = false;
            OrderManager.Instance?.StopOrderLoop();

            PlayerData.IsContinuingFromWin = false;
            PlayerData.IsReturningFromLose = true;

            int rev = MoneyManager.Instance != null ? MoneyManager.Instance.dailyRevenue : 0;
            ResultManager.Instance?.ShowResult(false, currentDay, rev, currentTargetMoney, 0, 0);
        }
    }

    public void UpdateComboUI(int combo)
    {
        if (comboText == null) return;

        if (combo <= 0)
        {
            comboText.gameObject.SetActive(false);
            return;
        }

        comboText.gameObject.SetActive(true);
        int stepsToVip = combo % 3;

        if (stepsToVip == 0)
            comboText.text = $"<color=#D84315>COMBO x{combo} (VIP!)</color>";
        else
            comboText.text = $"<color=#E65100>COMBO x{combo} ({stepsToVip}/3)</color>";

        if (comboPunchRoutine != null) StopCoroutine(comboPunchRoutine);
        comboPunchRoutine = StartCoroutine(PunchComboScale());

        FlameAnimationUI flame = comboText.GetComponentInChildren<FlameAnimationUI>();
        if (flame != null)
        {
            flame.frameRate = (stepsToVip == 0) ? 20f : (stepsToVip == 2 ? 15f : 10f);
            flame.transform.localScale = (stepsToVip == 0) ? Vector3.one * 1.25f : Vector3.one;
        }
    }

    private System.Collections.IEnumerator PunchComboScale()
    {
        Transform t = comboText.transform;
        t.localScale = Vector3.one * 1.3f;

        float elapsed = 0f;
        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;
            t.localScale = Vector3.Lerp(Vector3.one * 1.3f, Vector3.one, elapsed / 0.25f);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
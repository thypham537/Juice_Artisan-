using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class ResultManager : MonoBehaviour
{
    public static ResultManager Instance { get; private set; }

    [Header("UI Bảng Tổng Kết")]
    public GameObject resultPanel;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI summaryText;

    [Header("Đánh giá 3 Ngôi Sao")]
    public Image[] starImages;
    public Color activeStarColor = Color.white;
    public Color inactiveStarColor = new Color(0.25f, 0.25f, 0.25f, 0.45f);

    [Header("Nút điều hướng")]
    public GameObject nextDayButton;
    public TextMeshProUGUI nextDayButtonText; // Kéo Text (TMP) bên trong NextDayButton vào đây (hoặc tự sửa chữ thành NEXT)

    private int completedDay = 1;
    private bool isCurrentDayWon = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (resultPanel != null) resultPanel.SetActive(false);
    }

    public void ShowResult(bool isWin, int day, int revenue, int target, int visualStars, int totalEarnedStars)
    {
        completedDay = day;
        isCurrentDayWon = isWin;

        if (resultPanel != null) resultPanel.SetActive(true);

        // Luôn bật nút NEXT dù thắng hay thua
        if (nextDayButton != null) nextDayButton.SetActive(true);
        if (nextDayButtonText != null) nextDayButtonText.text = "NEXT";

        int tips = MoneyManager.Instance != null ? MoneyManager.Instance.dailyTips : 0;
        int wallet = PlayerData.WalletMoney;

        if (isWin)
        {
            PlayerData.IsContinuingFromWin = true;
            PlayerData.IsReturningFromLose = false;
            AudioManager.Instance?.PlayWin();
            // Cộng dồn số sao đạt được (đã tính x2 nếu có Buff) vào kho sao vĩnh viễn
            PlayerData.TotalStars += totalEarnedStars;

            if (titleText != null) titleText.text = $"HOÀN THÀNH NGÀY {day}!";
            UpdateStars(visualStars);
            if (summaryText != null)
            {
                summaryText.text = $"Doanh thu: ${revenue} / ${target}  (Tip: +${tips})\n" +
                                   $"Sao nhận được: +{totalEarnedStars}<voffset=0.15em><sprite=0></voffset>  (Tổng: {PlayerData.TotalStars}<voffset=0.15em><sprite=0></voffset>)\n" +
                                   $"Ví hiện có: ${wallet}";
            }
        }
        else
        {
            AudioManager.Instance?.PlayLose();
            PlayerData.IsContinuingFromWin = false;

            // Thua mới trừ 1 Tim và bật cờ để MainMenu chạy hiệu ứng vỡ tim (-1)
            EnergyManager.TryConsumeHeart();
            PlayerData.IsReturningFromLose = true;

            if (titleText != null) titleText.text = $"THẤT BẠI Ở NGÀY {day}!";
            UpdateStars(0);

            if (summaryText != null)
            {
                summaryText.text = $"Doanh thu đạt được: ${revenue} / ${target}\n" +
                                   $"Lý do: Hết lượt phục vụ!";
            }
        }
    }

    private void UpdateStars(int earnedStars)
    {
        if (starImages == null) return;
        for (int i = 0; i < starImages.Length; i++)
        {
            if (starImages[i] == null) continue;
            starImages[i].color = (i < earnedStars) ? activeStarColor : inactiveStarColor;
        }
    }

    public void OnNextDayClicked()
    {
        Time.timeScale = 1f;

        // Chỉ khi thắng mới mở khóa sang ngày tiếp theo
        if (isCurrentDayWon)
        {
            PlayerData.CurrentDay = completedDay + 1;
        }

        SceneManager.LoadScene("MainMenu");
    }

    public void OnBackToMenuClicked()
    {
        Time.timeScale = 1f;

        if (isCurrentDayWon)
        {
            PlayerData.CurrentDay = completedDay + 1;
        }

        SceneManager.LoadScene("MainMenu");
    }
}
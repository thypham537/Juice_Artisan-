using System;
using UnityEngine;

public static class EnergyManager
{
    public const int MAX_HEARTS = 5;
    public const float REGEN_SECONDS = 900f; // 15 phút = 900 giây

    private const string HEARTS_KEY = "CurrentHearts";
    private const string NEXT_TIME_KEY = "NextHeartTime";

    public static int CurrentHearts
    {
        get => PlayerPrefs.GetInt(HEARTS_KEY, MAX_HEARTS);
        private set
        {
            PlayerPrefs.SetInt(HEARTS_KEY, Mathf.Clamp(value, 0, MAX_HEARTS));
            PlayerPrefs.Save();
        }
    }

    // 1. Hàm cập nhật hồi Tim theo thời gian thực (hết lỗi 1)
    public static void UpdateEnergy()
    {
        int hearts = CurrentHearts;
        if (hearts >= MAX_HEARTS)
        {
            if (PlayerPrefs.HasKey(NEXT_TIME_KEY))
                PlayerPrefs.DeleteKey(NEXT_TIME_KEY);
            return;
        }

        string savedTimeStr = PlayerPrefs.GetString(NEXT_TIME_KEY, "");
        if (string.IsNullOrEmpty(savedTimeStr))
        {
            SetNextHeartTimer(DateTime.UtcNow.AddSeconds(REGEN_SECONDS));
            return;
        }

        if (long.TryParse(savedTimeStr, out long binaryTime))
        {
            DateTime nextHeartTime = DateTime.FromBinary(binaryTime);
            DateTime now = DateTime.UtcNow;

            while (now >= nextHeartTime && hearts < MAX_HEARTS)
            {
                hearts++;
                nextHeartTime = nextHeartTime.AddSeconds(REGEN_SECONDS);
            }

            CurrentHearts = hearts;

            if (hearts >= MAX_HEARTS)
                PlayerPrefs.DeleteKey(NEXT_TIME_KEY);
            else
                SetNextHeartTimer(nextHeartTime);
        }
    }

    // 2. Hàm lấy số giây còn lại để đếm ngược lên UI (hết lỗi 2)
    public static float GetSecondsUntilNextHeart()
    {
        UpdateEnergy();
        if (CurrentHearts >= MAX_HEARTS) return 0f;

        string savedTimeStr = PlayerPrefs.GetString(NEXT_TIME_KEY, "");
        if (long.TryParse(savedTimeStr, out long binaryTime))
        {
            DateTime nextHeartTime = DateTime.FromBinary(binaryTime);
            double remaining = (nextHeartTime - DateTime.UtcNow).TotalSeconds;
            return Mathf.Max(0f, (float)remaining);
        }
        return REGEN_SECONDS;
    }

    // 3. Hàm cộng +1 Tim khi mua ở Shop (hết lỗi 3)
    public static bool AddOneHeart()
    {
        UpdateEnergy();
        if (CurrentHearts >= MAX_HEARTS) return false;

        CurrentHearts++;
        if (CurrentHearts >= MAX_HEARTS)
            PlayerPrefs.DeleteKey(NEXT_TIME_KEY);

        return true;
    }

    // Hàm trừ 1 Tim khi bấm START vào màn chơi
    public static bool TryConsumeHeart()
    {
        UpdateEnergy();
        if (CurrentHearts <= 0) return false;

        bool wasFull = CurrentHearts >= MAX_HEARTS;
        CurrentHearts--;

        // Nếu đang đầy 3/3 mà vừa dùng 1 Tim -> bắt đầu đếm ngược 15 phút
        if (wasFull)
            SetNextHeartTimer(DateTime.UtcNow.AddSeconds(REGEN_SECONDS));

        return true;
    }

    // Hàm hồi đầy 3/3 Tim ngay lập tức (nếu cần dùng)
    public static void RefillAllHearts()
    {
        CurrentHearts = MAX_HEARTS;
        PlayerPrefs.DeleteKey(NEXT_TIME_KEY);
        PlayerPrefs.Save();
    }

    private static void SetNextHeartTimer(DateTime targetUtc)
    {
        PlayerPrefs.SetString(NEXT_TIME_KEY, targetUtc.ToBinary().ToString());
        PlayerPrefs.Save();
    }
}
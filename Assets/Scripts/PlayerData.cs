using System.Collections.Generic;
using UnityEngine;

public static class PlayerData
{
    public static bool IsReturningFromLose = false;
    // --- TIẾN ĐỘ NGÀY CHƠI ---
    public static int CurrentDay
    {
        get => PlayerPrefs.GetInt("CurrentDay", 1);
        set { PlayerPrefs.SetInt("CurrentDay", Mathf.Max(1, value)); PlayerPrefs.Save(); }
    }

    // --- TIỀN TỆ KÉP (LƯU VĨNH VIỄN) ---
    public static int WalletMoney
    {
        get => PlayerPrefs.GetInt("WalletMoney", 0);
        set { PlayerPrefs.SetInt("WalletMoney", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Số Sao hiện có để tiêu mở khóa công thức
    public static int TotalStars
    {
        get => PlayerPrefs.GetInt("TotalStars", 0);
        set { PlayerPrefs.SetInt("TotalStars", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Tổng Sao tích lũy trọn đời (không giảm khi tiêu Sao -> dùng để xét mở khóa Cúp)
    public static int LifetimeStarsEarned
    {
        get => PlayerPrefs.GetInt("LifetimeStarsEarned", TotalStars);
        set { PlayerPrefs.SetInt("LifetimeStarsEarned", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // Hàm tiện ích cộng sao cuối ngày (cộng cả Sao tiêu dùng lẫn Sao xét Cúp)
    public static void AddEarnedStars(int amount)
    {
        if (amount <= 0) return;
        TotalStars += amount;
        LifetimeStarsEarned += amount;
    }

    // --- MỞ KHÓA CÔNG THỨC ---
    public static void UnlockRecipe(string recipeId)
    {
        PlayerPrefs.SetInt("Recipe_" + recipeId, 1);
        PlayerPrefs.Save();
    }

    // --- CÀI ĐẶT ÂM THANH ---
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("MusicVolume", 0.8f);
        set { PlayerPrefs.SetFloat("MusicVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("SfxVolume", 1.0f);
        set { PlayerPrefs.SetFloat("SfxVolume", Mathf.Clamp01(value)); PlayerPrefs.Save(); }
    }

    // --- KHO VẬT PHẨM HỖ TRỢ (LƯU SỐ LƯỢNG ĐÃ MUA) ---
    public static int ExtraLifeCount
    {
        get => PlayerPrefs.GetInt("Count_ExtraLife", 0);
        set { PlayerPrefs.SetInt("Count_ExtraLife", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int BetterBlenderCount
    {
        get => PlayerPrefs.GetInt("Count_BetterBlender", 0);
        set { PlayerPrefs.SetInt("Count_BetterBlender", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int DoubleStarsCount
    {
        get => PlayerPrefs.GetInt("Count_DoubleStars", 0);
        set { PlayerPrefs.SetInt("Count_DoubleStars", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    // --- TƯƠNG THÍCH NGƯỢC VỚI CODE GAMEPLAY CŨ ---
    // Gameplay đọc các biến bool này: tự động True nếu trong kho còn ít nhất 1 cái
    public static bool HasExtraLifeBuff
    {
        get => ExtraLifeCount > 0;
        set => ExtraLifeCount = value ? Mathf.Max(1, ExtraLifeCount) : 0;
    }

    public static bool HasBetterBlenderBuff
    {
        get => BetterBlenderCount > 0;
        set => BetterBlenderCount = value ? Mathf.Max(1, BetterBlenderCount) : 0;
    }

    public static bool HasDoubleStarsBuff
    {
        get => DoubleStarsCount > 0;
        set => DoubleStarsCount = value ? Mathf.Max(1, DoubleStarsCount) : 0;
    }
    public static int GetDailyTargetMoney(int day)
    {
        return 40 +(day -1)*30; // (ví dụ: 40 + (day - 1) * 30 nếu muốn Day 3 là 100$)
    }

    // Gọi hàm này sau khi tổng kết cuối ngày: Trừ đi 1 đơn vị mỗi vật phẩm đã mang vào ca
    public static void ConsumeDailyBoosters()
    {
        if (ExtraLifeCount > 0) ExtraLifeCount--;
        if (BetterBlenderCount > 0) BetterBlenderCount--;
        if (DoubleStarsCount > 0) DoubleStarsCount--;
    }
    public static bool IsContinuingFromWin = false;
}

[System.Serializable]
public class DrinkRecipe
{
    public string id;
    public string drinkName;
    public List<string> ingredients;
    public int sellPrice;
    public int unlockMoneyCost;
    public int unlockStarCost;
    public bool isUnlockedByDefault;
    public bool requiresMultiHit; // True nếu có Đá lạnh / Dừa (loại khỏi đơn VIP)

    // 0 = Món phải mua bằng Sao trong Sổ tay (Giá bán cao)
    // > 0 (VD: 3, 6, 9) = Tự động mở khóa khi tới ngày đó (Giá bán thấp)
    public int autoUnlockDay = 0;
}

public static class RecipeDatabase
{
    public static List<DrinkRecipe> AllRecipes = new List<DrinkRecipe>()
    {
        // --- MÓN MẶC ĐỊNH (DAY 1) ---
        new DrinkRecipe {
            id = "sunny_citrus", drinkName = "Sunny Citrus",
            ingredients = new List<string> { "Orange", "Lemon" },
            sellPrice = 5, unlockMoneyCost = 0, unlockStarCost = 0,
            isUnlockedByDefault = true, requiresMultiHit = false,
            autoUnlockDay = 1
        },
        new DrinkRecipe {
            id = "sweet_duo", drinkName = "Sweet Duo",
            ingredients = new List<string> { "Apple", "Strawberry" },
            sellPrice = 10, unlockMoneyCost = 0, unlockStarCost = 0,
            isUnlockedByDefault = true, requiresMultiHit = false,
            autoUnlockDay = 1
        },

        // --- MÓN TỰ ĐỘNG MỞ KHÓA THEO NGÀY (GIÁ BÁN VỪA) ---
        new DrinkRecipe {
            id = "kiwi_splash", drinkName = "Kiwi Splash",
            ingredients = new List<string> { "Kiwi", "Apple","Ice"},
            sellPrice = 12 , unlockMoneyCost = 0, unlockStarCost = 0,
            isUnlockedByDefault = false, requiresMultiHit = false,
            autoUnlockDay = 3
        },
        new DrinkRecipe {
            id = "melon_breeze", drinkName = "Melon Breeze",
            ingredients = new List<string> { "Watermelon", "Lemon", "Kiwi" },
            sellPrice = 15, unlockMoneyCost = 0, unlockStarCost = 0,
            isUnlockedByDefault = false, requiresMultiHit = false,
            autoUnlockDay = 6
        },
        new DrinkRecipe {
            id = "berry_banana", drinkName = "Berry Banana",
            ingredients = new List<string> { "Banana", "Strawberry", "Blueberry" ,"Apple"},
            sellPrice = 20, unlockMoneyCost = 0, unlockStarCost = 0,
            isUnlockedByDefault = false, requiresMultiHit = false,
            autoUnlockDay = 9
        },

        // --- MÓN CAO CẤP MUA BẰNG SAO TRONG SỔ TAY (GIÁ BÁN CAO) ---
        new DrinkRecipe {
            id = "tropical_mix", drinkName = "Tropical Mix",
            ingredients = new List<string> { "Banana", "Orange", "Watermelon" },
            sellPrice = 45, unlockMoneyCost = 100, unlockStarCost = 15,
            isUnlockedByDefault = false, requiresMultiHit = false,
            autoUnlockDay = 0
        },
        new DrinkRecipe {
            id = "iced_berry", drinkName = "Iced Berry",
            ingredients = new List<string> { "Strawberry", "Blueberry", "Ice" },
            sellPrice = 55, unlockMoneyCost = 180, unlockStarCost = 20,
            isUnlockedByDefault = false, requiresMultiHit = true,
            autoUnlockDay = 0
        },
    };

    public static bool IsUnlocked(DrinkRecipe recipe)
    {
        if (recipe == null) return false;
        if (recipe.isUnlockedByDefault) return true;

        return PlayerPrefs.GetInt("Recipe_" + recipe.id, 0) == 1;
    }

    public static List<DrinkRecipe> GetUnlockedRecipes(bool onlyOneSliceCompatible = false)
    {
        List<DrinkRecipe> list = new List<DrinkRecipe>();
        foreach (var r in AllRecipes)
        {
            if (!IsUnlocked(r)) continue;
            if (onlyOneSliceCompatible && r.requiresMultiHit) continue;
            list.Add(r);
        }
        return list;
    }
}
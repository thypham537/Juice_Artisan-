using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;

public class OrderBillUI : MonoBehaviour
{
    [Header("Thành phần trên tờ Bill")]
    public RectTransform billRect;
    public TextMeshProUGUI priceText;
    public TextMeshProUGUI orderListText;
    public Image timerFillBar;
    public TextMeshProUGUI timerText;

    [Header("Hiệu ứng trượt Bill (Anchored Position Y)")]
    public float hiddenY = 200f;   // Nằm khuất hẳn phía trên mép màn hình
    public float shownY = -105f;   // Vị trí hiển thị trên màn hình
    public float slideSpeed = 12f;

    [Header("Hiệu ứng rung cảnh báo hết giờ")]
    public float shakeIntensity = 5f;
    public float shakeSpeed = 45f;
    [Header("Hiệu ứng Bling Bling Khách VIP")]
    public Image billBackground;          // Kéo Image nền của OrderBillPanel vào đây
    public Outline vipGoldOutline;        // Thêm component Outline vào OrderBillPanel rồi kéo vào đây
    public RectTransform vipShineBar;     // Kéo VipShineBar vào đây
    public Color normalBillColor = Color.white;
    public Color vipBillColor = new Color(1f, 0.96f, 0.8f); // Vàng kem hoàng kim

    private Vector3 baseScale = Vector3.one;
    private float targetY;
    private float baseX;
    private bool isUrgent = false;

    private DrinkRecipe activeRecipe;
    private bool activeIsVip;
    private int currentDoneCount = 0;

    private Coroutine transitionRoutine;
    private Coroutine hintRoutine;

    private void Awake()
    {
        if (billRect == null) billRect = GetComponent<RectTransform>();
        baseX = billRect.anchoredPosition.x;

        Vector2 pos = billRect.anchoredPosition;
        pos.y = hiddenY;
        billRect.anchoredPosition = pos;
        targetY = shownY;
    }

    private void Update()
    {
        if (billRect == null) return;

        Vector2 pos = billRect.anchoredPosition;
        pos.y = Mathf.Lerp(pos.y, targetY, Time.deltaTime * slideSpeed);

        // Rung lắc ngang khi thanh thời gian tụt xuống vùng đỏ (< 25%)
        if (isUrgent && Mathf.Abs(pos.y - shownY) < 15f)
            pos.x = baseX + Mathf.Sin(Time.time * shakeSpeed) * shakeIntensity;
        else
            pos.x = Mathf.Lerp(pos.x, baseX, Time.deltaTime * 20f);

        billRect.anchoredPosition = pos;
        if (activeIsVip)
        {
            // Nhịp đập phóng to/thu nhỏ nhẹ thu hút sự chú ý
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
            billRect.localScale = baseScale * pulse;

            // Viền vàng phát sáng nhấp nháy liên tục
            if (vipGoldOutline != null)
            {
                vipGoldOutline.enabled = true;
                float alpha = 0.45f + Mathf.PingPong(Time.time * 2.5f, 0.55f);
                vipGoldOutline.effectColor = new Color(1f, 0.7f, 0f, alpha);
            }
        }
        else
        {
            billRect.localScale = baseScale;
            if (vipGoldOutline != null) vipGoldOutline.enabled = false;
        }
    }

    // 1. Hiện Bill bí mật (chỉ hiện tên thức uống + nhãn VIP nếu có, ẩn nguyên liệu)
    public void ShowSecretDrinkBill(DrinkRecipe recipe, bool isVip, float maxTime)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        transitionRoutine = StartCoroutine(SlideOutAndInSecretBill(recipe, isVip));
    }

    private IEnumerator SlideOutAndInSecretBill(DrinkRecipe recipe, bool isVip)
    {
        isUrgent = false;

        if (billRect != null && billRect.anchoredPosition.y < hiddenY - 20f)
        {
            targetY = hiddenY;
            yield return new WaitForSeconds(0.25f);
        }

        activeRecipe = recipe;
        activeIsVip = isVip;
        currentDoneCount = 0;
        if (billBackground != null)
            billBackground.color = isVip ? vipBillColor : normalBillColor;

        int displayPrice = isVip ? Mathf.RoundToInt(recipe.sellPrice * 1.5f) : recipe.sellPrice;
        if (priceText != null)
            priceText.text = isVip ? $"<color=#FFB300>${displayPrice} <sprite=0> </color>" : $"${displayPrice}";

        if (timerFillBar != null)
        {
            timerFillBar.fillAmount = 1f;
            timerFillBar.color = new Color(0.26f, 0.63f, 0.28f);
        }

        RefreshSecretDisplay();
        targetY = shownY;
    }

    // 2. Cập nhật tiến độ khi chém đúng từng nguyên liệu (0/3 -> 1/3 -> 2/3)
    public void UpdateSecretProgress(int doneCount, int totalCount)
    {
        currentDoneCount = doneCount;
        RefreshSecretDisplay();
    }

    private void RefreshSecretDisplay()
    {
        if (orderListText == null || activeRecipe == null) return;

        if (activeIsVip)
        {
            orderListText.text = $"<color=#E65100><b>[VIP - 1 SLICE]</b></color>\n" +
                                 $"<b>{activeRecipe.drinkName}</b>\n" +
                                 $"<size=85%>({activeRecipe.ingredients.Count} nguyên liệu)</size>";
        }
        else
        {
            orderListText.text = $"<b>{activeRecipe.drinkName}</b>\n" +
                                 $"Progress: <b>{currentDoneCount} / {activeRecipe.ingredients.Count}</b>";
        }
    }

    // 3. Hiện gợi ý công thức trong 2.5 giây khi bấm nút Gợi ý (-$5)
    public void RevealHintTemporarily(List<string> ingredients, float duration)
    {
        if (hintRoutine != null) StopCoroutine(hintRoutine);
        hintRoutine = StartCoroutine(HintCoroutine(ingredients, duration));
    }

    private IEnumerator HintCoroutine(List<string> ingredients, float duration)
    {
        if (orderListText != null && activeRecipe != null)
        {
            string ingList = string.Join(" + ", ingredients);
            orderListText.text = $"<b>{activeRecipe.drinkName}</b>\n" +
                                 $"<color=#1565C0>Hint: {ingList}</color>";
        }

        yield return new WaitForSeconds(duration);
        RefreshSecretDisplay();
    }

    // 4. Báo lỗi (SPOILED! / BOOM! / HẾT GIỜ!) rồi tự kéo Bill lên ẩn sau 1.5s
    public void ShowSpoiledAndHide(string reason)
    {
        isUrgent = false;
        if (hintRoutine != null) StopCoroutine(hintRoutine);

        if (orderListText != null)
            orderListText.text = $"<color=#D32F2F><b>{reason}\n-1 LIFE</b></color>";

        StartCoroutine(HideAfterDelay(1.5f));
    }

    private IEnumerator HideAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideBill();
    }

    public void HideBill()
    {
        isUrgent = false;
        targetY = hiddenY;
    }

    // 5. Thanh thời gian đổi màu & kích hoạt trạng thái rung cảnh báo
    public void UpdateTimer(float current, float max)
    {
        if (max <= 0) return;

        if (timerText != null)
        {
            int secondsLeft = Mathf.Max(0, Mathf.CeilToInt(current));
            timerText.text = $"{secondsLeft}s";
        }

        if (timerFillBar != null)
        {
            float ratio = Mathf.Clamp01(current / max);
            timerFillBar.fillAmount = ratio;

            if (ratio > 0.5f)
            {
                timerFillBar.color = new Color(0.26f, 0.63f, 0.28f); // Xanh lá (Tip Bonus)
                isUrgent = false;
            }
            else if (ratio > 0.25f)
            {
                timerFillBar.color = new Color(0.98f, 0.75f, 0.18f); // Vàng cam
                isUrgent = false;
            }
            else
            {
                timerFillBar.color = new Color(0.85f, 0.2f, 0.2f);   // Đỏ + Rung lắc!
                isUrgent = true;
            }
        }
    }
}
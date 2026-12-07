using UnityEngine;
using UnityEngine.UI;

public class FlameAnimationUI : MonoBehaviour
{
    [Header("Danh sách các Sprite ngọn lửa đã cắt")]
    public Sprite[] flameFrames;

    [Header("Tốc độ cháy (khung hình/giây)")]
    public float frameRate = 12f;

    private Image targetImage;
    private int currentFrame = 0;
    private float timer = 0f;

    private void Awake()
    {
        targetImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        currentFrame = 0;
        timer = 0f;
        if (targetImage != null && flameFrames != null && flameFrames.Length > 0)
            targetImage.sprite = flameFrames[0];
    }

    private void Update()
    {
        if (flameFrames == null || flameFrames.Length == 0 || targetImage == null)
            return;

        timer += Time.deltaTime;
        if (timer >= 1f / frameRate)
        {
            timer -= 1f / frameRate;
            currentFrame = (currentFrame + 1) % flameFrames.Length;
            targetImage.sprite = flameFrames[currentFrame];
        }
    }
}
using UnityEngine;
using UnityEngine.UI;

public class SpinningCoinUI : MonoBehaviour
{
    public Sprite[] coinFrames; // Kéo 4 sprite (CoinSparkle_0 đến _3) vào đây
    public float frameRate = 10f; // Tốc độ xoay (10 khung hình/giây)

    private Image coinImage;
    private int currentFrame = 0;
    private float timer = 0f;

    private void Awake()
    {
        coinImage = GetComponent<Image>();
    }

    private void Update()
    {
        if (coinFrames == null || coinFrames.Length == 0) return;

        timer += Time.deltaTime;
        if (timer >= 1f / frameRate)
        {
            timer = 0f;
            currentFrame = (currentFrame + 1) % coinFrames.Length;
            coinImage.sprite = coinFrames[currentFrame];
        }
    }
}
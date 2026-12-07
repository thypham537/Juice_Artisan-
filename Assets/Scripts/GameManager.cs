using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public TextMeshProUGUI scoreText;
    public Image fadeImage;

    [Header("Lives UI (3 Dau X)")]
    public Image[] lifeIcons;
    public Sprite normalLifeSprite; // Kéo ảnh dấu X xanh vào đây
    public Sprite lostLifeSprite;   // Kéo ảnh dấu X đỏ (CalligraphyCrossRed) vào đây

    private Blade blade;
    private Spawner spawner;
    public int score;
    private int lives;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        blade = FindFirstObjectByType<Blade>();
        spawner = FindFirstObjectByType<Spawner>();
    }

    private void Start()
    {
        NewGame();
    }

    private void NewGame()
    {
        Time.timeScale = 1f;
        blade.enabled = true;
        spawner.enabled = true;

        score = 0;
        lives = 3;
        UpdateScoreText();

        // Reset 3 dấu X về Sprite xanh ban đầu và giữ màu trắng nguyên bản
        if (lifeIcons != null)
        {
            foreach (Image icon in lifeIcons)
            {
                if (icon != null)
                {
                    icon.sprite = normalLifeSprite;
                    icon.color = Color.white;
                    icon.transform.localScale = Vector3.one;
                }
            }
        }
        ClearScene();
    }

    private void ClearScene()
    {
        Fruit[] fruits = FindObjectsByType<Fruit>(FindObjectsSortMode.None);
        foreach (Fruit fruit in fruits)
        {
            Destroy(fruit.gameObject);
        }

        Bomb[] bombs = FindObjectsByType<Bomb>(FindObjectsSortMode.None);
        foreach (Bomb bomb in bombs)
        {
            Destroy(bomb.gameObject);
        }
    }

    public void IncreaseScore(int amount)
    {
        score += amount;
        UpdateScoreText();
        if (scoreText != null)
        {
            StartCoroutine(PopIcon(scoreText.transform, 1.25f));
        }
    }

    public void LoseLife()
    {
        if (lives <= 0) return;

        // Tính vị trí dấu X từ trái sang phải (mạng 3 -> index 0, mạng 2 -> index 1, mạng 1 -> index 2)
        int iconIndex = lifeIcons.Length - lives;
        if (lifeIcons != null && iconIndex >= 0 && iconIndex < lifeIcons.Length)
        {
            Image targetIcon = lifeIcons[iconIndex];
            targetIcon.sprite = lostLifeSprite; // Đổi sang ảnh dấu X đỏ
            targetIcon.color = Color.white;     // Đảm bảo màu hiển thị chuẩn 100% như ảnh gốc
            StartCoroutine(PopIcon(targetIcon.transform, 1.5f));
        }

        lives--;

        if (lives <= 0)
        {
            GameOver();
        }
    }

    private IEnumerator PopIcon(Transform targetTransform, float scaleMultiplier)
    {
        Vector3 originalScale = Vector3.one;
        Vector3 targetScale = Vector3.one * scaleMultiplier;
        float halfDuration = 0.1f;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            targetTransform.localScale = Vector3.Lerp(originalScale, targetScale, elapsed / halfDuration);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            targetTransform.localScale = Vector3.Lerp(targetScale, originalScale, elapsed / halfDuration);
            yield return null;
        }

        targetTransform.localScale = originalScale;
    }

    private void UpdateScoreText()
    {
        if (scoreText != null)
        {
            scoreText.text = score.ToString();
        }
    }

    public void Explode()
    {
        blade.enabled = false;
        spawner.enabled = false;
        StartCoroutine(ExplodeSequence());
    }

    public void GameOver()
    {
        blade.enabled = false;
        spawner.enabled = false;
        StartCoroutine(GameOverSequence());
    }

    private IEnumerator ExplodeSequence()
    {
        float elapsed = 0f;
        float duration = 0.5f;
        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            fadeImage.color = Color.Lerp(Color.white, Color.clear, t);
            Time.timeScale = 1f - t;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(1f);
        NewGame();
        elapsed = 0f;
        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            fadeImage.color = Color.Lerp(Color.white, Color.clear, t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private IEnumerator GameOverSequence()
    {
        float elapsed = 0f;
        float duration = 0.5f;
        Color darkFade = new Color(0f, 0f, 0f, 0.7f);

        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            fadeImage.color = Color.Lerp(Color.clear, darkFade, t);
            Time.timeScale = 1f - t;
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        yield return new WaitForSecondsRealtime(1.5f);

        NewGame();

        elapsed = 0f;
        while (elapsed < duration)
        {
            float t = Mathf.Clamp01(elapsed / duration);
            fadeImage.color = Color.Lerp(darkFade, Color.clear, t);
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }
    }
}
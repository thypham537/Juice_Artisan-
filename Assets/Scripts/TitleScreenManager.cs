using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleScreenManager : MonoBehaviour
{
    [Header("Cấu hình chuyển Scene")]
    public string mainMenuSceneName = "MainMenu";
    public float minLoadingTime = 1.8f; // Thời gian tối thiểu để thanh loading chạy mượt mắt

    [Header("Nút PLAY")]
    public Button playButton;
    public RectTransform playButtonRect;
    public bool pulsePlayButton = true;

    [Header("Cụm Thanh Loading")]
    public GameObject loadingGroup;
    public Slider loadingSlider;
    public TextMeshProUGUI loadingText;

    private Vector3 defaultPlayScale = Vector3.one;
    private bool isLoadingStarted = false;

    private void Start()
    {
        Time.timeScale = 1f;
        // Phát nhạc nền ngoài sảnh/menu (tự động tôn trọng trạng thái tắt/bật nhạc trong Settings)
        AudioManager.Instance?.PlayMenuMusic();

        if (loadingGroup != null) loadingGroup.SetActive(false);
        if (loadingSlider != null) loadingSlider.value = 0f;

        if (playButtonRect != null)
            defaultPlayScale = playButtonRect.localScale;
        else if (playButton != null)
        {
            playButtonRect = playButton.GetComponent<RectTransform>();
            defaultPlayScale = playButtonRect.localScale;
        }

        if (playButton != null)
        {
            playButton.gameObject.SetActive(true);
            playButton.onClick.RemoveAllListeners();
            playButton.onClick.AddListener(OnClickPlay);
        }
    }

    private void Update()
    {
        // Hiệu ứng nút PLAY phập phồng nhẹ nhàng trước khi bấm
        if (!isLoadingStarted && pulsePlayButton && playButtonRect != null)
        {
            float scale = 1f + Mathf.Sin(Time.time * 3.5f) * 0.05f;
            playButtonRect.localScale = defaultPlayScale * scale;
        }
    }

    public void OnClickPlay()
    {
        if (isLoadingStarted) return;
        isLoadingStarted = true;

        AudioManager.Instance?.PlayButtonClick();

        if (playButton != null) playButton.gameObject.SetActive(false);
        if (loadingGroup != null) loadingGroup.SetActive(true);

        StartCoroutine(LoadMainMenuRoutine());
    }

    private IEnumerator LoadMainMenuRoutine()
    {
        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(mainMenuSceneName);
        asyncLoad.allowSceneActivation = false;

        float elapsed = 0f;

        while (!asyncLoad.isDone)
        {
            elapsed += Time.deltaTime;

            // Unity nạp scene tới 0.9 là xong, chia cho 0.9 để quy về thang 0 -> 1
            float sceneProgress = Mathf.Clamp01(asyncLoad.progress / 0.9f);
            float timeProgress = Mathf.Clamp01(elapsed / minLoadingTime);

            // Lấy giá trị nhỏ hơn để thanh loading chạy đều, không bị nhảy cóc 100% quá nhanh
            float displayProgress = Mathf.Min(sceneProgress, timeProgress);

            if (loadingSlider != null) loadingSlider.value = displayProgress;
            if (loadingText != null) loadingText.text = $"Loading... {Mathf.RoundToInt(displayProgress * 100f)}%";

            if (displayProgress >= 1f)
            {
                asyncLoad.allowSceneActivation = true;
            }

            yield return null;
        }
    }
}
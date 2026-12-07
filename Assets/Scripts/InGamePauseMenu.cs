using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class InGamePauseMenu : MonoBehaviour
{
    [Header("UI Điều khiển chính")]
    public Button pauseButton;
    public GameObject pausePopup;
    public GameObject recipeBookPopup; // Kéo RecipeBookPopup vào để tránh mở đè 2 bảng cùng lúc

    [Header("Âm thanh (Đồng bộ với MainMenu)")]
    public Slider sfxSlider;
    public Image sfxHandleImage;
    public Button musicToggleBtn;
    public RectTransform musicKnobTransform;
    public Image musicKnobImage;

    [Header("Các nút chức năng")]
    public Button resumeBtn;
    public Button mainMenuBtn;
    public Button closeBtn;
    public string mainMenuSceneName = "MainMenu";

    private readonly Color activeKnobColor = new Color(0.35f, 0.78f, 0.25f, 1f);
    private readonly Color mutedKnobColor = new Color(0.82f, 0.28f, 0.24f, 1f);
    private bool isPaused = false;

    private void Start()
    {
        isPaused = false;
        if (pausePopup != null) pausePopup.SetActive(false);
        if (closeBtn != null)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(ResumeGame);
        }

        if (pauseButton != null)
        {
            pauseButton.onClick.RemoveAllListeners();
            pauseButton.onClick.AddListener(PauseGame);
        }

        if (resumeBtn != null)
        {
            resumeBtn.onClick.RemoveAllListeners();
            resumeBtn.onClick.AddListener(ResumeGame);
        }


        if (mainMenuBtn != null)
        {
            mainMenuBtn.onClick.RemoveAllListeners();
            mainMenuBtn.onClick.AddListener(ReturnToMainMenu);
        }

        InitAudioControls();
    }

    private void InitAudioControls()
    {
        if (sfxSlider != null)
        {
            sfxSlider.value = PlayerData.SfxVolume;
            if (sfxHandleImage != null)
                sfxHandleImage.color = sfxSlider.value > 0.01f ? activeKnobColor : mutedKnobColor;

            sfxSlider.onValueChanged.RemoveAllListeners();
            sfxSlider.onValueChanged.AddListener(val =>
            {
                AudioManager.Instance?.SetSfxVolume(val);
                if (sfxHandleImage != null)
                    sfxHandleImage.color = val > 0.01f ? activeKnobColor : mutedKnobColor;
            });
        }

        if (musicToggleBtn != null)
        {
            musicToggleBtn.onClick.RemoveAllListeners();
            musicToggleBtn.onClick.AddListener(ToggleMusic);
        }
        UpdateMusicSwitchUI();
    }

    public void ToggleMusic()
    {
        bool isTurningOn = PlayerData.MusicVolume <= 0.01f;
        AudioManager.Instance?.SetMusicVolume(isTurningOn ? 0.8f : 0f);
        UpdateMusicSwitchUI();
    }

    private void UpdateMusicSwitchUI()
    {
        bool isOn = PlayerData.MusicVolume > 0.01f;
        if (musicKnobTransform != null)
            musicKnobTransform.anchoredPosition = new Vector2(isOn ? 30f : -30f, 0f);
        if (musicKnobImage != null)
            musicKnobImage.color = isOn ? activeKnobColor : mutedKnobColor;
    }

    public void PauseGame()
    {
        // Không mở Pause nếu Sổ công thức đang mở
        if (recipeBookPopup != null && recipeBookPopup.activeSelf) return;

        isPaused = true;
        InitAudioControls();
        if (pausePopup != null) pausePopup.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (pausePopup != null) pausePopup.SetActive(false);
        Time.timeScale = 1f;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        PlayerData.IsContinuingFromWin = false; // Thoát ngang giữa chừng tính như chưa thắng
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
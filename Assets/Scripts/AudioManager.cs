using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("2 Kênh Phát Âm Thanh")]
    public AudioSource bgmSource;
    public AudioSource sfxSource;

    [Header("Nhạc Nền (BGM)")]
    public AudioClip mainMenuMusic;
    public AudioClip gameplayMusic;

    [Header("Hiệu Ứng (SFX)")]
    public AudioClip buttonClickClip;
    public AudioClip sliceFruitClip;
    public AudioClip bombExplodeClip;
    public AudioClip serveDrinkClip;
    public AudioClip winDayClip;
    public AudioClip loseDayClip;
    public AudioClip countdownTickClip; // Tiếng đồng hồ tích tắc 3s cuối
    public AudioClip wrongSliceClip;    // Tiếng báo hiệu chém sai nguyên liệu (SPOILED!)

    public AudioClip dayUpClip;//Thêm âm thanh vào chuyển day
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        ApplyVolumes();
        PlayMenuMusic();
    }
    public void ApplyVolumes()
    {
        float master = PlayerData.SfxVolume; // Thanh SOUND là âm lượng tổng
        bool isMusicOn = PlayerData.MusicVolume > 0.01f;

        if (bgmSource != null)
            bgmSource.volume = isMusicOn ? (master * PlayerData.MusicVolume) : 0f;

        if (sfxSource != null)
            sfxSource.volume = master;
    }
    private void Update()
    {
        // Đồng bộ liên tục với thanh trượt SFX và công tắc Music trong Settings / PauseMenu
        if (bgmSource != null) bgmSource.volume = PlayerData.MusicVolume;
        if (sfxSource != null) sfxSource.volume = PlayerData.SfxVolume;
    }

    

    public void PlayMenuMusic()
    {
        PlayBGM(mainMenuMusic);
    }

    public void PlayGameplayMusic()
    {
        PlayBGM(gameplayMusic);
    }

    private void PlayBGM(AudioClip clip)
    {
        if (bgmSource == null || clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null && sfxSource != null && PlayerData.SfxVolume > 0.01f)
        {
            sfxSource.PlayOneShot(clip, PlayerData.SfxVolume);
        }
    }
    public void SetSfxVolume(float volume)
    {
        PlayerData.SfxVolume = volume;
        ApplyVolumes(); // Cập nhật đồng thời cả tiếng nhạc nền lẫn SFX ngay khi kéo
    }

    public void SetMusicVolume(float volume)
    {
        PlayerData.MusicVolume = volume;
        ApplyVolumes();
    }


    // Các hàm gọi nhanh từ bất kỳ script nào
    public void PlayButtonClick() => PlaySFX(buttonClickClip);
    public void PlaySlice() => PlaySFX(sliceFruitClip);
    public void PlayBomb() => PlaySFX(bombExplodeClip);
    public void PlayServeDrink() => PlaySFX(serveDrinkClip);
    public void PlayWin() => PlaySFX(winDayClip);
    public void PlayLose() => PlaySFX(loseDayClip);
    public void PlayCountdownTick() => PlaySFX(countdownTickClip);
    public void PlayWrongSlice() => PlaySFX(wrongSliceClip);

    public void PlayDayUp() => PlaySFX(dayUpClip);
}
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueTutorial : MonoBehaviour
{
    public static DialogueTutorial Instance { get; private set; }

    [Header("Chế độ Scene")]
    public bool isGameplayScene = false; // Tắt ở MainMenu, Bật tích ở Scene FruitNinja

    [Header("Thành phần UI Khung Thoại")]
    public GameObject dialogueOverlay;
    public RectTransform dialogueBoxRect;
    public Image characterPortrait;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI dialogueText;
    public GameObject nextArrowIcon;
    public Button advanceDialogueBtn;

    [Header("Hiệu ứng Xuất Hiện (Animation)")]
    public float appearDuration = 0.35f;
    public float characterSlideOffset = -450f;

    [Header("Âm thanh gõ chữ (Audio)")]
    public AudioSource dialogueAudioSource;
    public AudioClip typingSoundClip;
    [Range(0.1f, 1.0f)] public float soundVolume = 0.5f;
    [Range(0.8f, 1.2f)] public float basePitch = 1.0f;
    public bool playOnEveryCharacter = false;

    [Header("Cấu hình Lời thoại Menu (Day 1)")]
    public string characterName = "Sakura";
    public float introDelay = 1.5f;
    public float typingSpeed = 0.05f;
    [TextArea(2, 4)]
    public List<string> introLines = new List<string>()
    {
        "Welcome to the Juice Artisan! I'm Sakura, and I'll be here to assist you.",
        "Open the Recipe Book to check the ingredients, then press PLAY DAY 1 to open the shop!"
    };

    [Header("Cấu hình Lời thoại Gameplay (Day 1 & Khách VIP)")]
    [TextArea(2, 4)]
    public List<string> gameplayDay1Lines = new List<string>()
    {
        "Look at the order bill at the top! Swipe to slice only the fruits listed in the recipe.",
        "Be careful! Slicing the wrong fruit or hitting a bomb will cost you 1 life.",
        "If you forget a recipe, tap the Hint button (-$100) on the bill. Reach the daily goal to win!"
    };

    [TextArea(2, 4)]
    public List<string> vipCustomerLines = new List<string>()
    {
        "A VIP Customer just arrived! Slice ALL required ingredients in ONE single swipe!",
        "Complete the VIP order in one clean cut to earn 1.5x Cash and +1 Bonus Star!"
    };

    private Queue<string> sentences = new Queue<string>();
    private Coroutine typingCoroutine;
    private Coroutine appearCoroutine;
    private string currentSentence = "";
    private bool isTyping = false;
    private bool pauseGameWhileTalking = false;
    private int charSoundCounter = 0;

    private Vector2 defaultPortraitPos;
    private Vector3 defaultBoxScale = Vector3.one;
    private bool hasCachedDefaults = false;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (dialogueAudioSource == null)
        {
            dialogueAudioSource = gameObject.AddComponent<AudioSource>();
            dialogueAudioSource.playOnAwake = false;
            dialogueAudioSource.loop = false;
        }

        CacheDefaultTransforms();
    }

    private void CacheDefaultTransforms()
    {
        if (hasCachedDefaults) return;

        if (characterPortrait != null)
            defaultPortraitPos = characterPortrait.rectTransform.anchoredPosition;

        if (dialogueBoxRect != null)
            defaultBoxScale = dialogueBoxRect.localScale;

        hasCachedDefaults = true;
    }

    private void Start()
    {
        if (dialogueOverlay != null) dialogueOverlay.SetActive(false);

        if (advanceDialogueBtn != null)
        {
            advanceDialogueBtn.onClick.RemoveAllListeners();
            advanceDialogueBtn.onClick.AddListener(OnClickAdvance);
        }

        if (!isGameplayScene)
        {
            // Nhịp 1: Ở MainMenu (Day 1)
            if (PlayerData.CurrentDay == 1 && PlayerPrefs.GetInt("Dialogue_MenuIntro_Done", 0) == 0)
            {
                StartCoroutine(DelayedMenuIntroRoutine());
            }
        }
        else
        {
            // Nhịp 2: Ở Gameplay (Day 1)
            if (PlayerData.CurrentDay == 1 && PlayerPrefs.GetInt("Dialogue_GameplayDay1_Done", 0) == 0)
            {
                StartCoroutine(DelayedGameplayIntroRoutine());
            }
        }
    }

    private IEnumerator DelayedMenuIntroRoutine()
    {
        yield return new WaitForSecondsRealtime(introDelay);

        if (PlayerData.CurrentDay == 1 && PlayerPrefs.GetInt("Dialogue_MenuIntro_Done", 0) == 0)
        {
            StartDialogue(introLines, pauseGameplay: false);
            PlayerPrefs.SetInt("Dialogue_MenuIntro_Done", 1);
            PlayerPrefs.Save();
        }
    }

    private IEnumerator DelayedGameplayIntroRoutine()
    {
        // Chờ 0.6s để Bill đơn đầu tiên rơi xuống rồi mới tạm dừng hướng dẫn
        yield return new WaitForSecondsRealtime(0.6f);

        if (PlayerData.CurrentDay == 1 && PlayerPrefs.GetInt("Dialogue_GameplayDay1_Done", 0) == 0)
        {
            StartDialogue(gameplayDay1Lines, pauseGameplay: true);
            PlayerPrefs.SetInt("Dialogue_GameplayDay1_Done", 1);
            PlayerPrefs.Save();
        }
    }

    // Gọi hàm này từ OrderManager khi có đơn hàng mới
    public void TryTriggerVipTutorial(bool isVipOrder)
    {
        if (!isVipOrder) return;
        if (PlayerPrefs.GetInt("Dialogue_VIP_Done", 0) == 1) return;

        PlayerPrefs.SetInt("Dialogue_VIP_Done", 1);
        PlayerPrefs.Save();

        StartCoroutine(DelayedVipRoutine());
    }

    private IEnumerator DelayedVipRoutine()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        StartDialogue(vipCustomerLines, pauseGameplay: true);
    }

    public void StartDialogue(List<string> lines, bool pauseGameplay = false)
    {
        if (lines == null || lines.Count == 0 || dialogueOverlay == null) return;

        CacheDefaultTransforms();

        pauseGameWhileTalking = pauseGameplay;
        if (pauseGameWhileTalking) Time.timeScale = 0f;

        if (nameText != null) nameText.text = characterName;
        if (dialogueText != null) dialogueText.text = "";
        if (nextArrowIcon != null) nextArrowIcon.SetActive(false);

        sentences.Clear();
        foreach (string line in lines)
            sentences.Enqueue(line);

        dialogueOverlay.SetActive(true);
        dialogueOverlay.transform.SetAsLastSibling();

        if (appearCoroutine != null) StopCoroutine(appearCoroutine);
        appearCoroutine = StartCoroutine(PlayEntranceAndStartTyping());
    }

    private IEnumerator PlayEntranceAndStartTyping()
    {
        RectTransform portraitRect = characterPortrait != null ? characterPortrait.rectTransform : null;

        Vector2 startPortraitPos = defaultPortraitPos + new Vector2(characterSlideOffset, 0f);
        Vector3 startBoxScale = defaultBoxScale * 0.25f;
        Vector3 peakBoxScale = defaultBoxScale * 1.08f;

        if (portraitRect != null) portraitRect.anchoredPosition = startPortraitPos;
        if (dialogueBoxRect != null) dialogueBoxRect.localScale = startBoxScale;

        float elapsed = 0f;
        while (elapsed < appearDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / appearDuration);

            if (portraitRect != null)
            {
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);
                portraitRect.anchoredPosition = Vector2.LerpUnclamped(startPortraitPos, defaultPortraitPos, easeOut);
            }

            if (dialogueBoxRect != null)
            {
                if (t < 0.75f)
                {
                    float subT = t / 0.75f;
                    float easeQuad = 1f - (1f - subT) * (1f - subT);
                    dialogueBoxRect.localScale = Vector3.LerpUnclamped(startBoxScale, peakBoxScale, easeQuad);
                }
                else
                {
                    float subT = (t - 0.75f) / 0.25f;
                    dialogueBoxRect.localScale = Vector3.Lerp(peakBoxScale, defaultBoxScale, subT);
                }
            }

            yield return null;
        }

        if (portraitRect != null) portraitRect.anchoredPosition = defaultPortraitPos;
        if (dialogueBoxRect != null) dialogueBoxRect.localScale = defaultBoxScale;

        appearCoroutine = null;
        DisplayNextSentence();
    }

    public void OnClickAdvance()
    {
        AudioManager.Instance?.PlayButtonClick();
        dialogueAudioSource?.Stop();

        if (appearCoroutine != null)
        {
            StopCoroutine(appearCoroutine);
            appearCoroutine = null;
            if (characterPortrait != null) characterPortrait.rectTransform.anchoredPosition = defaultPortraitPos;
            if (dialogueBoxRect != null) dialogueBoxRect.localScale = defaultBoxScale;
            DisplayNextSentence();
            return;
        }

        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            if (dialogueText != null) dialogueText.text = currentSentence;
            if (nextArrowIcon != null) nextArrowIcon.SetActive(true);
            isTyping = false;
            return;
        }

        DisplayNextSentence();
    }

    private void DisplayNextSentence()
    {
        if (sentences.Count == 0)
        {
            EndDialogue();
            return;
        }

        currentSentence = sentences.Dequeue();
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeSentence(currentSentence));
    }

    private IEnumerator TypeSentence(string sentence)
    {
        isTyping = true;
        if (nextArrowIcon != null) nextArrowIcon.SetActive(false);
        if (dialogueText != null) dialogueText.text = "";
        charSoundCounter = 0;

        foreach (char letter in sentence.ToCharArray())
        {
            if (dialogueText != null) dialogueText.text += letter;

            if (typingSoundClip != null && dialogueAudioSource != null && !char.IsWhiteSpace(letter))
            {
                charSoundCounter++;
                if (playOnEveryCharacter || charSoundCounter % 2 == 0)
                {
                    dialogueAudioSource.pitch = basePitch + Random.Range(-0.05f, 0.05f);
                    dialogueAudioSource.PlayOneShot(typingSoundClip, soundVolume);
                }
            }

            yield return new WaitForSecondsRealtime(typingSpeed);
        }

        isTyping = false;
        if (nextArrowIcon != null) nextArrowIcon.SetActive(true);
    }

    private void EndDialogue()
    {
        dialogueAudioSource?.Stop();
        if (dialogueOverlay != null) dialogueOverlay.SetActive(false);

        if (pauseGameWhileTalking)
        {
            Time.timeScale = 1f;
            pauseGameWhileTalking = false;
        }
    }
}
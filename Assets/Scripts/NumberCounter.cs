using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class NumberCounter : MonoBehaviour
{
    [Header("Settings")]
    public TextMeshProUGUI counterText;
    public TextMeshProUGUI FVT_text;

    [Tooltip("Use negative values for BCE/FVT years (e.g., -4000 displays as 4000 FVT).")]
    public int currentValue = -4000;
    public int targetValue = -4000;
    public float duration = 3f;

    [Header("Fade In Settings")]
    [Tooltip("Toggle whether the counter fades in when a scene change triggers a new count.")]
    public bool enableFadeIn = true;
    [Tooltip("Optional CanvasGroup on the counter UI container (auto-fetched from Canvas/Placement if left empty).")]
    public CanvasGroup counterCanvasGroup;
    [Tooltip("How fast the counter fades in after a scene change.")]
    public float fadeInDuration = 0.5f;

    [Header("Trigger")]
    public bool testBool = false;

    private bool hasTriggered4000;
    private bool hasTriggered1130;
    private bool hasTriggered1620;

    private int startValue;
    private float timer = 0f;
    private bool isCounting = false;
    private bool previousTestBool = false;

    private bool isFadingIn = false;
    private float fadeTimer = 0f;

    void Awake()
    {
        if (counterText == null)
            counterText = transform.Find("Canvas/Placement/Number").GetComponent<TextMeshProUGUI>();

        if (FVT_text == null)
            FVT_text = transform.Find("Canvas/Placement/FVT").GetComponent<TextMeshProUGUI>();

        if (counterCanvasGroup == null)
        {
            Transform placement = transform.Find("Canvas/Placement");
            if (placement != null)
            {
                counterCanvasGroup = placement.GetComponent<CanvasGroup>();
                if (counterCanvasGroup == null)
                    counterCanvasGroup = placement.gameObject.AddComponent<CanvasGroup>();
            }
        }
    }

    void Start()
    {
        FVT_text.gameObject.SetActive(true);
        UpdateDisplay();
        FVT_text.alpha = currentValue < 0 ? 1f : 0f;

        if (counterCanvasGroup != null)
            counterCanvasGroup.alpha = enableFadeIn ? 0f : 1f;
    }

    void Update()
    {
        int activeScene = SceneManager.GetActiveScene().buildIndex;

        if (activeScene == 1 && !hasTriggered4000)
        {
            targetValue = -4000; // Negative = FVT (BCE)
            hasTriggered4000 = true;
            hasTriggered1130 = false;
            hasTriggered1620 = false;
            OnSceneTriggeredCount();
        }
        else if (activeScene == 2 && !hasTriggered1130)
        {
            targetValue = 1130;
            hasTriggered4000 = false;
            hasTriggered1130 = true;
            hasTriggered1620 = false;
            OnSceneTriggeredCount();
        }
        else if (activeScene == 3 && !hasTriggered1620)
        {
            targetValue = 1620;
            hasTriggered4000 = false;
            hasTriggered1130 = false;
            hasTriggered1620 = true;
            OnSceneTriggeredCount();
        }

        // Detect when testBool is enabled in the Inspector
        if (testBool && !previousTestBool)
        {
            OnSceneTriggeredCount();
            testBool = false;
        }
        previousTestBool = testBool;

        // Handle optional fade-in after scene change
        if (isFadingIn && counterCanvasGroup != null)
        {
            fadeTimer += Time.deltaTime;
            float fadeProgress = fadeInDuration <= 0f ? 1f : Mathf.Clamp01(fadeTimer / fadeInDuration);
            counterCanvasGroup.alpha = fadeProgress;

            if (fadeProgress >= 1f)
                isFadingIn = false;
        }

        if (isCounting)
        {
            timer += Time.deltaTime;
            float progress = duration <= 0f ? 1f : Mathf.Clamp01(timer / duration);

            currentValue = Mathf.RoundToInt(Mathf.Lerp(startValue, targetValue, progress));
            UpdateDisplay();

            if (progress >= 1f)
            {
                currentValue = targetValue;
                UpdateDisplay();
                isCounting = false;
            }
        }

        // Show FVT whenever we are in negative (BCE) years, hide at 0 and above
        float targetFvtAlpha = currentValue < 0 ? 1f : 0f;
        FVT_text.alpha = Mathf.MoveTowards(FVT_text.alpha, targetFvtAlpha, Time.deltaTime * 6f);
    }

    private void OnSceneTriggeredCount()
    {
        StartCounting();

        if (counterCanvasGroup == null) return;

        if (enableFadeIn)
        {
            counterCanvasGroup.alpha = 0f;
            fadeTimer = 0f;
            isFadingIn = true;
        }
        else
        {
            counterCanvasGroup.alpha = 1f;
            isFadingIn = false;
        }
    }

    private void UpdateDisplay()
    {
        counterText.text = Mathf.Abs(currentValue).ToString();
    }

    public void StartCounting()
    {
        startValue = currentValue;
        timer = 0f;
        isCounting = true;
    }
}
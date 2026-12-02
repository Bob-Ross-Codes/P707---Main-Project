using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneFader : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private CanvasGroup fadeCanvasGroup;
    [SerializeField] private GameObject loadingSpinner;

    [Header("Timing Settings")]
    [Tooltip("Seconds to fade from clear to full black.")]
    [SerializeField] private float fadeToBlackDuration = 2.0f;

    [Tooltip("Minimum seconds to stay completely black while the scene swaps and age counts.")]
    [SerializeField] private float blackHoldDuration = 3.0f;

    [Tooltip("Seconds to fade from full black back to clear.")]
    [SerializeField] private float fadeFromBlackDuration = 2.0f;

    [Tooltip("Only show the loading indicator if loading takes longer than this many seconds.")]
    [SerializeField] private float showLoadingDelay = 0.3f;

    public bool IsTransitioning { get; private set; }

    private void Awake()
    {
        if (fadeCanvasGroup != null)
        {
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;
        }

        if (loadingSpinner != null)
        {
            loadingSpinner.SetActive(false);
        }
    }

    public void FadeToScene(int buildIndex)
    {
        if (IsTransitioning) return;
        StartCoroutine(TransitionRoutine(SceneManager.LoadSceneAsync(buildIndex)));
    }

    public void FadeToScene(string sceneName)
    {
        if (IsTransitioning) return;
        StartCoroutine(TransitionRoutine(SceneManager.LoadSceneAsync(sceneName)));
    }

    private IEnumerator TransitionRoutine(AsyncOperation loadOperation)
    {
        IsTransitioning = true;
        fadeCanvasGroup.blocksRaycasts = true;
        loadOperation.allowSceneActivation = false;

        // 1. Fade to black (2s) - old scene stays visible while fading out
        yield return StartCoroutine(Fade(1f, fadeToBlackDuration));

        // 2. Right after 2s: start timing the 3s blackness window and wait for background load
        float blackTimer = 0f;
        while (loadOperation.progress < 0.9f)
        {
            blackTimer += Time.unscaledDeltaTime;
            if (blackTimer >= showLoadingDelay && loadingSpinner != null && !loadingSpinner.activeSelf)
            {
                loadingSpinner.SetActive(true);
            }
            yield return null;
        }

        // 3. Activate the new scene right after the 2s fade completes (triggers SceneManager.sceneLoaded)
        loadOperation.allowSceneActivation = true;
        while (!loadOperation.isDone)
        {
            blackTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        if (loadingSpinner != null)
        {
            loadingSpinner.SetActive(false);
        }

        // 4. Hold in blackness until the full 3s window has elapsed
        while (blackTimer < blackHoldDuration)
        {
            blackTimer += Time.unscaledDeltaTime;
            yield return null;
        }

        // 5. Fade back to clear (2s)
        yield return StartCoroutine(Fade(0f, fadeFromBlackDuration));

        fadeCanvasGroup.blocksRaycasts = false;
        IsTransitioning = false;
    }

    private IEnumerator Fade(float targetAlpha, float duration)
    {
        if (duration <= 0f)
        {
            fadeCanvasGroup.alpha = targetAlpha;
            yield break;
        }

        float startAlpha = fadeCanvasGroup.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }

        fadeCanvasGroup.alpha = targetAlpha;
    }
}
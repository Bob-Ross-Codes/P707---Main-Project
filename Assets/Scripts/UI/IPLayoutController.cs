using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using UnityEngine;

/// <summary>
/// Stores two visual layouts for a collection of uGUI elements and interpolates between them.
/// Text and image content are intentionally not part of a layout preset.
/// </summary>
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public sealed class IPLayoutController : MonoBehaviour
{
    [Serializable]
    public sealed class LayoutState
    {
        public Vector2 anchoredPosition;
        public Vector2 sizeDelta;
        public Vector3 localScale = Vector3.one;
        [Range(0f, 1f)] public float opacity = 1f;
        [Min(0f)] public float fontSize = 36f;

        public LayoutState Copy()
        {
            return new LayoutState
            {
                anchoredPosition = anchoredPosition,
                sizeDelta = sizeDelta,
                localScale = localScale,
                opacity = opacity,
                fontSize = fontSize
            };
        }
    }

    [Serializable]
    public sealed class ElementLayout
    {
        [Tooltip("The RectTransform whose position, size, and scale are controlled.")]
        public RectTransform target;

        [Tooltip("Optional. Assign a CanvasGroup to capture and animate this element's opacity.")]
        public CanvasGroup canvasGroup;

        [Tooltip("Optional. Assign a TMP component to capture and animate its font size.")]
        public TMP_Text text;

        [SerializeField, HideInInspector] public bool hasStreakerPreset;
        [SerializeField, HideInInspector] public bool hasStudierPreset;
        [SerializeField, HideInInspector] public RectTransform streakerTarget;
        [SerializeField, HideInInspector] public CanvasGroup streakerCanvasGroup;
        [SerializeField, HideInInspector] public TMP_Text streakerText;
        [SerializeField, HideInInspector] public RectTransform studierTarget;
        [SerializeField, HideInInspector] public CanvasGroup studierCanvasGroup;
        [SerializeField, HideInInspector] public TMP_Text studierText;
        public LayoutState streaker = new LayoutState();
        public LayoutState studier = new LayoutState();
    }

    [SerializeField, Min(0f)]
    private float transitionDuration = 0.8f;

    [SerializeField]
    private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [SerializeField]
    private List<ElementLayout> elements = new List<ElementLayout>();

    [Header("Runtime Debug Controls")]
    [SerializeField]
    private bool debugDwellTimerEnabled = true;

    [SerializeField, Min(0.1f)]
    private float debugDwellDuration = 10f;

    [Header("Player Score Scaling (reads PlayerStats)")]
    [Tooltip("ON: Cooker/Studier players see Studier immediately with no timer. Streaker players get a timer scaled by Playerpoints. OFF: always starts as Streaker and uses the fallback duration above.")]
    public bool usePlayerStats = true;

    [Tooltip("Timer length (seconds) when Playerpoints is at 'Points For Shortest Timer' (barely a Streaker).")]
    [Min(0.1f)] public float shortestTimerSeconds = 10f;

    [Tooltip("Timer length (seconds) when Playerpoints is at 'Points For Longest Timer' (a very strong Streaker).")]
    [Min(0.1f)] public float longestTimerSeconds = 20f;

    [Tooltip("Playerpoints value that gives the shortest timer.")]
    public float pointsForShortestTimer = 0f;

    [Tooltip("Playerpoints value that gives the longest timer.")]
    public float pointsForLongestTimer = -5f;

    [Header("Runtime Debug UI")]
    [SerializeField]
    private TMP_Text debugTimerLabel;

    [SerializeField]
    private Image debugTimerFill;

    [SerializeField]
    private Button debugStreakerButton;

    [SerializeField]
    private Button debugStudierButton;

    [SerializeField]
    private Button debugRestartTimerButton;

    private Coroutine activeTransition;
    private float debugDwellElapsed;
    private bool debugDwellRunning;
    private bool debugDwellComplete;
    private float currentDwellDuration = 10f;
    private static readonly AnimationCurve FallbackCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public float TransitionDuration { get { return transitionDuration; } }
    public AnimationCurve TransitionCurve { get { return transitionCurve != null ? transitionCurve : FallbackCurve; } }
    public IReadOnlyList<ElementLayout> Elements { get { return elements; } }

    private void OnEnable()
    {
        BindDebugButtons();

        if (!Application.isPlaying)
            return;

        // The layout belongs to the IP zone root. Re-apply the default each time that root is enabled.
        if (IsLayoutReady(false))
            ResetLayout();

        StartForPlayerCategory();
    }

    private void OnDisable()
    {
        UnbindDebugButtons();
        CancelActiveTransition();
        debugDwellRunning = false;
        debugDwellElapsed = 0f;
        debugDwellComplete = false;
        UpdateDebugTimerVisual();
    }

    private void Update()
    {
        if (!Application.isPlaying || !debugDwellTimerEnabled || !debugDwellRunning)
            return;

        debugDwellElapsed += Time.deltaTime;
        float duration = currentDwellDuration;
        if (debugDwellElapsed >= duration)
        {
            debugDwellElapsed = duration;
            debugDwellRunning = false;
            debugDwellComplete = true;
            ShowStudier();
        }

        UpdateDebugTimerVisual();
    }

    /// <summary>Save the current visual properties as the Streaker preset for every assigned element.</summary>
    public bool CaptureStreakerLayout()
    {
        return CaptureLayout(false);
    }

    /// <summary>Save the current visual properties as the Studier preset for every assigned element.</summary>
    public bool CaptureStudierLayout()
    {
        return CaptureLayout(true);
    }

    /// <summary>Immediately apply the saved Streaker layout. This is also the default reset behaviour.</summary>
    public void ResetLayout()
    {
        CancelActiveTransition();
        ApplySavedLayout(false);
    }

    /// <summary>Immediately apply the saved Streaker layout.</summary>
    public void ApplyStreakerLayout()
    {
        CancelActiveTransition();
        ApplySavedLayout(false);
    }

    /// <summary>Immediately apply the saved Studier layout.</summary>
    public void ApplyStudierLayout()
    {
        CancelActiveTransition();
        ApplySavedLayout(true);
    }

    /// <summary>Animate from the current visual state to the saved Streaker layout.</summary>
    public void ShowStreaker()
    {
        TransitionTo(false);
    }

    /// <summary>Animate from the current visual state to the saved Studier layout.</summary>
    public void ShowStudier()
    {
        TransitionTo(true);
    }

    /// <summary>
    /// Apply a point between the saved Streaker (0) and Studier (1) layouts.
    /// The shared animation curve is applied to the supplied progress value.
    /// </summary>
    public void SetLayoutProgress(float progress)
    {
        CancelActiveTransition();
        if (!AreBothLayoutsReady())
            return;

        float easedProgress = EvaluateCurve(progress);
        for (int i = 0; i < elements.Count; i++)
            ApplyInterpolatedElement(elements[i], elements[i].streaker, elements[i].studier, easedProgress);
    }

    /// <summary>Stop an in-progress runtime transition without changing the current visual state.</summary>
    public void CancelTransition()
    {
        CancelActiveTransition();
    }

    /// <summary>Restart the runtime test dwell timer from zero.</summary>
    public void DebugRestartDwellTimer()
    {
        if (!Application.isPlaying || !debugDwellTimerEnabled)
            return;

        ApplyStreakerLayout();
        ResetDebugDwellTimer();
    }

    /// <summary>Manually preview the Streaker version and restart the test dwell timer.</summary>
    public void DebugSelectStreaker()
    {
        ShowStreaker();
        ResetDebugDwellTimer();
    }

    /// <summary>Manually preview the Studier version and pause the test dwell timer.</summary>
    public void DebugSelectStudier()
    {
        ShowStudier();
        debugDwellElapsed = currentDwellDuration;
        debugDwellRunning = false;
        debugDwellComplete = true;
        UpdateDebugTimerVisual();
    }

    /// <summary>Whether every list entry has a target and a captured preset for the requested layout.</summary>
    public bool IsLayoutReady(bool studierLayout)
    {
        if (elements == null || elements.Count == 0)
            return false;

        for (int i = 0; i < elements.Count; i++)
        {
            ElementLayout element = elements[i];
            if (element == null || element.target == null)
                return false;

            if (studierLayout)
            {
                if (!element.hasStudierPreset || element.studierTarget != element.target ||
                    element.studierCanvasGroup != element.canvasGroup || element.studierText != element.text)
                    return false;
            }
            else if (!element.hasStreakerPreset || element.streakerTarget != element.target ||
                     element.streakerCanvasGroup != element.canvasGroup || element.streakerText != element.text)
                return false;
        }

        return true;
    }

    /// <summary>All Unity objects whose visual properties may be changed by this controller.</summary>
    public UnityEngine.Object[] GetControlledObjects()
    {
        List<UnityEngine.Object> objects = new List<UnityEngine.Object>();
        if (elements == null)
            return objects.ToArray();

        for (int i = 0; i < elements.Count; i++)
        {
            ElementLayout element = elements[i];
            if (element == null)
                continue;

            AddUnique(objects, element.target);
            AddUnique(objects, element.canvasGroup);
            AddUnique(objects, element.text);
        }

        return objects.ToArray();
    }

    private bool CaptureLayout(bool studierLayout)
    {
        CancelActiveTransition();
        if (elements == null || elements.Count == 0)
            return false;

        bool allCaptured = true;
        for (int i = 0; i < elements.Count; i++)
        {
            ElementLayout element = elements[i];
            if (element == null || element.target == null)
            {
                allCaptured = false;
                continue;
            }

            LayoutState state = studierLayout ? element.studier : element.streaker;
            if (state == null)
                state = new LayoutState();

            state.anchoredPosition = element.target.anchoredPosition;
            state.sizeDelta = element.target.sizeDelta;
            state.localScale = element.target.localScale;
            if (element.canvasGroup != null)
                state.opacity = element.canvasGroup.alpha;
            if (element.text != null)
                state.fontSize = element.text.fontSize;

            if (studierLayout)
            {
                element.studier = state;
                element.hasStudierPreset = true;
                element.studierTarget = element.target;
                element.studierCanvasGroup = element.canvasGroup;
                element.studierText = element.text;
            }
            else
            {
                element.streaker = state;
                element.hasStreakerPreset = true;
                element.streakerTarget = element.target;
                element.streakerCanvasGroup = element.canvasGroup;
                element.streakerText = element.text;
            }
        }

        return allCaptured;
    }

    private bool AreBothLayoutsReady()
    {
        return IsLayoutReady(false) && IsLayoutReady(true);
    }

    private void ApplySavedLayout(bool studierLayout)
    {
        if (!IsLayoutReady(studierLayout))
            return;

        for (int i = 0; i < elements.Count; i++)
        {
            ElementLayout element = elements[i];
            ApplyState(element, studierLayout ? element.studier : element.streaker);
        }
    }

    private void TransitionTo(bool studierLayout)
    {
        if (!IsLayoutReady(studierLayout))
            return;

        // In edit mode, public layout methods are useful for simple immediate previews.
        if (!Application.isPlaying || transitionDuration <= 0f)
        {
            if (studierLayout)
                ApplyStudierLayout();
            else
                ApplyStreakerLayout();
            return;
        }

        CancelActiveTransition();
        List<LayoutState> startStates = new List<LayoutState>(elements.Count);
        List<LayoutState> endStates = new List<LayoutState>(elements.Count);
        for (int i = 0; i < elements.Count; i++)
        {
            ElementLayout element = elements[i];
            startStates.Add(CaptureCurrentState(element));
            endStates.Add((studierLayout ? element.studier : element.streaker).Copy());
        }

        activeTransition = StartCoroutine(Animate(startStates, endStates));
    }

    private IEnumerator Animate(List<LayoutState> startStates, List<LayoutState> endStates)
    {
        float duration = Mathf.Max(0f, transitionDuration);
        if (duration <= 0f)
        {
            ApplyStates(startStates, endStates, 1f);
            activeTransition = null;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(elapsed / duration);
            ApplyStates(startStates, endStates, EvaluateCurve(normalizedTime));
            yield return null;
        }

        ApplyStates(startStates, endStates, 1f);
        activeTransition = null;
    }

    private void ApplyStates(List<LayoutState> startStates, List<LayoutState> endStates, float progress)
    {
        for (int i = 0; i < elements.Count; i++)
            ApplyInterpolatedElement(elements[i], startStates[i], endStates[i], progress);
    }

    private static LayoutState CaptureCurrentState(ElementLayout element)
    {
        LayoutState state = new LayoutState
        {
            anchoredPosition = element.target.anchoredPosition,
            sizeDelta = element.target.sizeDelta,
            localScale = element.target.localScale
        };

        if (element.canvasGroup != null)
            state.opacity = element.canvasGroup.alpha;
        if (element.text != null)
            state.fontSize = element.text.fontSize;

        return state;
    }

    private static void ApplyInterpolatedElement(ElementLayout element, LayoutState from, LayoutState to, float progress)
    {
        if (element == null || element.target == null || from == null || to == null)
            return;

        element.target.anchoredPosition = Vector2.Lerp(from.anchoredPosition, to.anchoredPosition, progress);
        element.target.sizeDelta = Vector2.Lerp(from.sizeDelta, to.sizeDelta, progress);
        element.target.localScale = Vector3.Lerp(from.localScale, to.localScale, progress);

        if (element.canvasGroup != null)
            element.canvasGroup.alpha = Mathf.Lerp(from.opacity, to.opacity, progress);
        if (element.text != null)
            element.text.fontSize = Mathf.Lerp(from.fontSize, to.fontSize, progress);
    }

    private static void ApplyState(ElementLayout element, LayoutState state)
    {
        if (element == null || element.target == null || state == null)
            return;

        element.target.anchoredPosition = state.anchoredPosition;
        element.target.sizeDelta = state.sizeDelta;
        element.target.localScale = state.localScale;

        if (element.canvasGroup != null)
            element.canvasGroup.alpha = state.opacity;
        if (element.text != null)
            element.text.fontSize = state.fontSize;
    }

    private float EvaluateCurve(float progress)
    {
        float normalizedProgress = Mathf.Clamp01(progress);
        return Mathf.Clamp01(TransitionCurve.Evaluate(normalizedProgress));
    }

    private void CancelActiveTransition()
    {
        if (activeTransition == null)
            return;

        StopCoroutine(activeTransition);
        activeTransition = null;
    }

    /// <summary>
    /// Timer length for the current Playerpoints. 0 points = shortest, -5 points = longest,
    /// linearly in between (values outside the range are clamped).
    /// </summary>
    public float GetDwellDuration()
    {
        float fallback = Mathf.Max(0.1f, debugDwellDuration);
        PlayerStats stats = PlayerStats.Instance;
        if (!usePlayerStats || stats == null)
            return fallback;

        float t = Mathf.InverseLerp(pointsForShortestTimer, pointsForLongestTimer, stats.Playerpoints);
        return Mathf.Max(0.1f, Mathf.Lerp(shortestTimerSeconds, longestTimerSeconds, t));
    }

    // Decides the starting version from PlayerStats when the IP parent is enabled.
    private void StartForPlayerCategory()
    {
        PlayerStats stats = PlayerStats.Instance;
        bool isStudier = usePlayerStats && stats != null && stats.Cookercategorization;

        if (isStudier)
        {
            // Studier: show the Studier version straight away, no timer.
            if (IsLayoutReady(true))
                ApplyStudierLayout();

            currentDwellDuration = GetDwellDuration();
            debugDwellElapsed = currentDwellDuration;
            debugDwellRunning = false;
            debugDwellComplete = true;
            UpdateDebugTimerVisual();
            return;
        }

        // Streaker: Streaker version first, timer length scaled by Playerpoints.
        ResetDebugDwellTimer();
    }

    private void ResetDebugDwellTimer()
    {
        // Duration is locked in when the timer starts so it does not change mid-run.
        currentDwellDuration = GetDwellDuration();
        debugDwellElapsed = 0f;
        debugDwellComplete = false;
        debugDwellRunning = Application.isPlaying && debugDwellTimerEnabled;
        UpdateDebugTimerVisual();
    }

    private void BindDebugButtons()
    {
        if (debugStreakerButton != null)
        {
            debugStreakerButton.onClick.RemoveListener(DebugSelectStreaker);
            debugStreakerButton.onClick.AddListener(DebugSelectStreaker);
        }

        if (debugStudierButton != null)
        {
            debugStudierButton.onClick.RemoveListener(DebugSelectStudier);
            debugStudierButton.onClick.AddListener(DebugSelectStudier);
        }

        if (debugRestartTimerButton != null)
        {
            debugRestartTimerButton.onClick.RemoveListener(DebugRestartDwellTimer);
            debugRestartTimerButton.onClick.AddListener(DebugRestartDwellTimer);
        }
    }

    private void UnbindDebugButtons()
    {
        if (debugStreakerButton != null)
            debugStreakerButton.onClick.RemoveListener(DebugSelectStreaker);
        if (debugStudierButton != null)
            debugStudierButton.onClick.RemoveListener(DebugSelectStudier);
        if (debugRestartTimerButton != null)
            debugRestartTimerButton.onClick.RemoveListener(DebugRestartDwellTimer);
    }

    private void UpdateDebugTimerVisual()
    {
        float duration = currentDwellDuration;
        float progress = Mathf.Clamp01(debugDwellElapsed / duration);
        if (debugTimerFill != null)
            debugTimerFill.fillAmount = progress;

        if (debugTimerLabel == null)
            return;

        if (debugDwellComplete)
        {
            debugTimerLabel.text = "STUDIER";
            return;
        }

        int remainingSeconds = Mathf.CeilToInt(Mathf.Max(0f, duration - debugDwellElapsed));
        debugTimerLabel.text = string.Format("{0:00}:{1:00}", remainingSeconds / 60, remainingSeconds % 60);
    }

    private static void AddUnique(List<UnityEngine.Object> objects, UnityEngine.Object candidate)
    {
        if (candidate != null && !objects.Contains(candidate))
            objects.Add(candidate);
    }
}

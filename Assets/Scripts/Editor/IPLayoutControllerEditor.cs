using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(IPLayoutController))]
public sealed class IPLayoutControllerEditor : Editor
{
    private SerializedProperty durationProperty;
    private SerializedProperty curveProperty;
    private SerializedProperty elementsProperty;
    private SerializedProperty debugTimerEnabledProperty;
    private SerializedProperty debugDwellDurationProperty;
    private SerializedProperty usePlayerStatsProperty;
    private SerializedProperty shortestTimerProperty;
    private SerializedProperty longestTimerProperty;
    private SerializedProperty pointsShortestProperty;
    private SerializedProperty pointsLongestProperty;
    private SerializedProperty debugTimerLabelProperty;
    private SerializedProperty debugTimerFillProperty;
    private SerializedProperty debugStreakerButtonProperty;
    private SerializedProperty debugStudierButtonProperty;
    private SerializedProperty debugRestartButtonProperty;
    private float previewProgress;
    private double animationStartTime;
    private float animationDuration;
    private int sliderUndoGroup = -1;
    private bool animatedPreviewRunning;

    private IPLayoutController Controller { get { return (IPLayoutController)target; } }

    private void OnEnable()
    {
        durationProperty = serializedObject.FindProperty("transitionDuration");
        curveProperty = serializedObject.FindProperty("transitionCurve");
        elementsProperty = serializedObject.FindProperty("elements");
        debugTimerEnabledProperty = serializedObject.FindProperty("debugDwellTimerEnabled");
        debugDwellDurationProperty = serializedObject.FindProperty("debugDwellDuration");
        usePlayerStatsProperty = serializedObject.FindProperty("usePlayerStats");
        shortestTimerProperty = serializedObject.FindProperty("shortestTimerSeconds");
        longestTimerProperty = serializedObject.FindProperty("longestTimerSeconds");
        pointsShortestProperty = serializedObject.FindProperty("pointsForShortestTimer");
        pointsLongestProperty = serializedObject.FindProperty("pointsForLongestTimer");
        debugTimerLabelProperty = serializedObject.FindProperty("debugTimerLabel");
        debugTimerFillProperty = serializedObject.FindProperty("debugTimerFill");
        debugStreakerButtonProperty = serializedObject.FindProperty("debugStreakerButton");
        debugStudierButtonProperty = serializedObject.FindProperty("debugStudierButton");
        debugRestartButtonProperty = serializedObject.FindProperty("debugRestartTimerButton");
        previewProgress = 0f;
    }

    private void OnDisable()
    {
        StopAnimatedPreview();
        FinishSliderUndoGroup();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("Transition Settings", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(durationProperty, new GUIContent("Duration (seconds)"));
        EditorGUILayout.PropertyField(curveProperty, new GUIContent("Animation Curve"));
        EditorGUILayout.Space(4f);
        EditorGUILayout.HelpBox(
            "Anchors and pivots are not stored. Keep them the same for each element in both layouts. " +
            "Assign a CanvasGroup to animate opacity, and a TMP component to animate font size. Leave the fixed panel/background outside this list; avoid Layout Groups or Content Size Fitters on controlled elements.",
            MessageType.Info);

        EditorGUILayout.LabelField("Controlled UI Elements", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(elementsProperty, GUIContent.none, true);
        serializedObject.ApplyModifiedProperties();

        DrawPresetStatus();
        EditorGUILayout.Space(6f);
        DrawAuthoringControls();
        EditorGUILayout.Space(6f);
        DrawPreviewControls();
        EditorGUILayout.Space(6f);
        DrawRuntimeDebugControls();
        serializedObject.ApplyModifiedProperties();
    }

    private void DrawRuntimeDebugControls()
    {
        EditorGUILayout.LabelField("Player Score Scaling", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(usePlayerStatsProperty, new GUIContent("Use PlayerStats"));
        using (new EditorGUI.DisabledScope(!usePlayerStatsProperty.boolValue))
        {
            EditorGUILayout.PropertyField(pointsShortestProperty, new GUIContent("Points For Shortest Timer"));
            EditorGUILayout.PropertyField(shortestTimerProperty, new GUIContent("Shortest Timer (seconds)"));
            EditorGUILayout.PropertyField(pointsLongestProperty, new GUIContent("Points For Longest Timer"));
            EditorGUILayout.PropertyField(longestTimerProperty, new GUIContent("Longest Timer (seconds)"));
        }

        EditorGUILayout.HelpBox(
            "Streaker (Lookercategorization): starts as Streaker and the timer length is scaled by Playerpoints. " +
            "Studier (Cookercategorization): shows Studier immediately, no timer.",
            MessageType.Info);
        EditorGUILayout.Space(6f);

        EditorGUILayout.LabelField("Runtime Debug Controls", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(debugTimerEnabledProperty, new GUIContent("Enable Dwell Timer"));
        using (new EditorGUI.DisabledScope(!debugTimerEnabledProperty.boolValue))
        {
            EditorGUILayout.PropertyField(debugDwellDurationProperty, new GUIContent("Fallback timer (seconds)"));
            EditorGUILayout.PropertyField(debugTimerLabelProperty, new GUIContent("Timer label"));
            EditorGUILayout.PropertyField(debugTimerFillProperty, new GUIContent("Timer fill"));
            EditorGUILayout.PropertyField(debugStreakerButtonProperty, new GUIContent("Streaker test button"));
            EditorGUILayout.PropertyField(debugStudierButtonProperty, new GUIContent("Studier test button"));
            EditorGUILayout.PropertyField(debugRestartButtonProperty, new GUIContent("Restart timer button"));
        }

        EditorGUILayout.HelpBox(
            "When the IP parent is enabled in Play Mode, the controller resets to Streaker and starts this timer. " +
            "The timer transitions to Studier at the configured threshold; the scene buttons let you switch versions or restart the timer manually.",
            MessageType.Info);
    }

    private void DrawPresetStatus()
    {
        IPLayoutController controller = Controller;
        if (controller.Elements == null || controller.Elements.Count == 0)
        {
            EditorGUILayout.HelpBox("Add at least one UI element, then assign its RectTransform.", MessageType.Warning);
            return;
        }

        int missingTargets = 0;
        int missingCanvasGroups = 0;
        int autoSizedTexts = 0;
        for (int i = 0; i < controller.Elements.Count; i++)
        {
            IPLayoutController.ElementLayout element = controller.Elements[i];
            if (element == null || element.target == null)
            {
                missingTargets++;
                continue;
            }

            if (element.canvasGroup == null)
                missingCanvasGroups++;
            if (element.text != null && element.text.enableAutoSizing)
                autoSizedTexts++;
        }

        if (missingTargets > 0)
            EditorGUILayout.HelpBox(missingTargets + " element(s) need a RectTransform. Presets cannot be captured until these are assigned.", MessageType.Warning);
        if (missingCanvasGroups > 0)
            EditorGUILayout.HelpBox(missingCanvasGroups + " element(s) have no CanvasGroup. Their opacity will not be captured or animated.", MessageType.None);
        if (autoSizedTexts > 0)
            EditorGUILayout.HelpBox(autoSizedTexts + " TMP component(s) use Auto Size. TMP may override the captured font size while Auto Size is enabled.", MessageType.Warning);
    }

    private void DrawAuthoringControls()
    {
        EditorGUILayout.LabelField("Layout Authoring", EditorStyles.boldLabel);
        using (new EditorGUI.DisabledScope(Application.isPlaying || animatedPreviewRunning || Controller.Elements == null || Controller.Elements.Count == 0))
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Save Current Layout as Streaker"))
                CapturePreset(false);
            if (GUILayout.Button("Save Current Layout as Studier"))
                CapturePreset(true);
            EditorGUILayout.EndHorizontal();
        }

        if (Application.isPlaying)
            EditorGUILayout.HelpBox("Stop Play Mode to author or preview saved layouts in the scene.", MessageType.Info);
    }

    private void DrawPreviewControls()
    {
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
        bool streakerReady = Controller.IsLayoutReady(false);
        bool studierReady = Controller.IsLayoutReady(true);
        bool bothReady = streakerReady && studierReady;

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(!streakerReady))
            {
                if (GUILayout.Button("Preview Streaker Layout"))
                {
                    StopAnimatedPreview();
                    ApplyPreview("Preview Streaker Layout", Controller.ApplyStreakerLayout);
                    previewProgress = 0f;
                }
            }

            using (new EditorGUI.DisabledScope(!studierReady))
            {
                if (GUILayout.Button("Preview Studier Layout"))
                {
                    StopAnimatedPreview();
                    ApplyPreview("Preview Studier Layout", Controller.ApplyStudierLayout);
                    previewProgress = 1f;
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(!bothReady))
            {
                if (GUILayout.Button(animatedPreviewRunning ? "Restart Animated Preview" : "Preview Animated Transition"))
                    StartAnimatedPreview();
            }

            using (new EditorGUI.DisabledScope(!streakerReady))
            {
                if (GUILayout.Button("Reset Layout"))
                {
                    StopAnimatedPreview();
                    ApplyPreview("Reset to Streaker Layout", Controller.ResetLayout);
                    previewProgress = 0f;
                }
            }
            EditorGUILayout.EndHorizontal();

            Rect sliderRect = EditorGUILayout.GetControlRect();
            Event currentEvent = Event.current;
            bool sliderMouseDown = currentEvent.type == EventType.MouseDown && sliderRect.Contains(currentEvent.mousePosition);
            bool sliderMouseUp = currentEvent.type == EventType.MouseUp;
            if (sliderMouseDown)
                BeginSliderUndoGroup();

            using (new EditorGUI.DisabledScope(!bothReady))
            {
                float nextProgress = EditorGUI.Slider(sliderRect, "Transition Preview", previewProgress, 0f, 1f);
                if (!Mathf.Approximately(nextProgress, previewProgress))
                {
                    StopAnimatedPreview();
                    if (sliderUndoGroup < 0)
                        BeginSliderUndoGroup();
                    Controller.SetLayoutProgress(nextProgress);
                    MarkControlledObjectsDirty();
                    previewProgress = nextProgress;
                    SceneView.RepaintAll();
                }
            }

            if (sliderMouseUp)
                FinishSliderUndoGroup();
        }

        if (!bothReady)
            EditorGUILayout.HelpBox("Capture both presets for every assigned element to preview the transition.", MessageType.Info);
    }

    private void CapturePreset(bool studierLayout)
    {
        string action = studierLayout ? "Save Studier Layout" : "Save Streaker Layout";
        Undo.RecordObject(Controller, action);
        bool captured = studierLayout ? Controller.CaptureStudierLayout() : Controller.CaptureStreakerLayout();
        EditorUtility.SetDirty(Controller);
        PrefabUtility.RecordPrefabInstancePropertyModifications(Controller);
        serializedObject.Update();

        if (!captured)
            Debug.LogWarning("IPLayoutController could not capture every element. Assign a RectTransform to each list entry and save the preset again.", Controller);
        else
            Debug.Log(action + " saved for " + Controller.Elements.Count + " element(s).", Controller);

        Repaint();
    }

    private void ApplyPreview(string undoName, System.Action apply)
    {
        UnityEngine.Object[] objects = Controller.GetControlledObjects();
        if (objects.Length > 0)
            Undo.RegisterCompleteObjectUndo(objects, undoName);

        apply();
        MarkControlledObjectsDirty();
        SceneView.RepaintAll();
    }

    private void StartAnimatedPreview()
    {
        StopAnimatedPreview();
        FinishSliderUndoGroup();

        UnityEngine.Object[] objects = Controller.GetControlledObjects();
        if (objects.Length > 0)
            Undo.RegisterCompleteObjectUndo(objects, "Preview Layout Transition");

        animationDuration = Mathf.Max(0f, Controller.TransitionDuration);
        animationStartTime = EditorApplication.timeSinceStartup;
        animatedPreviewRunning = true;
        previewProgress = 0f;
        Controller.SetLayoutProgress(0f);
        MarkControlledObjectsDirty();

        if (animationDuration <= 0f)
        {
            Controller.SetLayoutProgress(1f);
            previewProgress = 1f;
            animatedPreviewRunning = false;
            MarkControlledObjectsDirty();
            SceneView.RepaintAll();
            return;
        }

        EditorApplication.update += UpdateAnimatedPreview;
    }

    private void UpdateAnimatedPreview()
    {
        if (this == null || Controller == null || Application.isPlaying)
        {
            StopAnimatedPreview();
            return;
        }

        float progress = Mathf.Clamp01((float)((EditorApplication.timeSinceStartup - animationStartTime) / animationDuration));
        Controller.SetLayoutProgress(progress);
        previewProgress = progress;
        MarkControlledObjectsDirty();
        SceneView.RepaintAll();
        Repaint();

        if (progress >= 1f)
            StopAnimatedPreview();
    }

    private void StopAnimatedPreview()
    {
        if (animatedPreviewRunning)
            EditorApplication.update -= UpdateAnimatedPreview;
        animatedPreviewRunning = false;
    }

    private void BeginSliderUndoGroup()
    {
        if (sliderUndoGroup >= 0)
            return;

        Undo.IncrementCurrentGroup();
        sliderUndoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Scrub Layout Preview");
        UnityEngine.Object[] objects = Controller.GetControlledObjects();
        if (objects.Length > 0)
            Undo.RegisterCompleteObjectUndo(objects, "Scrub Layout Preview");
    }

    private void FinishSliderUndoGroup()
    {
        if (sliderUndoGroup < 0)
            return;

        Undo.CollapseUndoOperations(sliderUndoGroup);
        sliderUndoGroup = -1;
    }

    private void MarkControlledObjectsDirty()
    {
        UnityEngine.Object[] objects = Controller.GetControlledObjects();
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] == null)
                continue;

            EditorUtility.SetDirty(objects[i]);
            PrefabUtility.RecordPrefabInstancePropertyModifications(objects[i]);
        }
    }
}

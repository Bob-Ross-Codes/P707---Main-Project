
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class CategorizeUserPoint : MonoBehaviour
{
    [System.Serializable]
    public class ScenePointState
    {
        [Header("Timer Settings")]

        [Tooltip("How many seconds the player must stay inside this point.")]
        public float DwellTime = 5f;

        [Header("Runtime State")]

        public float DwellTimer;

        public bool IsInside;

        public bool TimerCompleted;

        public bool HasInteracted;

        public bool HasReceivedCompletionBonus;
    }

    [Header("Interest Point ID")]

    [Tooltip("Unique ID for this interest point. Use the same ID for this point in different scenes.")]
    public string PointID;

    [Header("Scene Setup")]

    public string[] SceneNames;

    public ScenePointState[] SceneStates;

    private ScenePointState CurrentState;

    private int CurrentSceneIndex = -1;

    [Header("Points")]

    [Tooltip("Points awarded when entering an interest point.")]
    public float EnterBonus = 1f;

    [Tooltip("Points lost if the player exits before completing the timer.")]
    public float Penalty = 1f;

    [Tooltip("Points lost if the player interacts with nothing and leaves.")]
    public float PenaltyNoInteract = 1f;

    [Tooltip("Points gained when the timer is completed. Set equal to Penalty if desired.")]
    public float CompletionBonus = 1f;

    private PlayerStats playerStats;

    // Shared interaction tracking across all instances.
    private static HashSet<string> InteractedPointIDs = new HashSet<string>();

    private static string TrackedSceneName;

    private void Start()
    {
        playerStats = FindFirstObjectByType<PlayerStats>();

        UpdateSceneState();
    }

    private void Update()
    {
        UpdateSceneState();

        if (CurrentState == null)
            return;

        if (!CurrentState.IsInside)
            return;

        // Increase the timer while the player is inside.
        if (!CurrentState.TimerCompleted)
        {
            CurrentState.DwellTimer += Time.deltaTime;

            if (CurrentState.DwellTimer >= CurrentState.DwellTime)
            {
                CurrentState.DwellTimer = CurrentState.DwellTime;

                CurrentState.TimerCompleted = true;

                // Player stayed long enough: award completion bonus.
                if (!CurrentState.HasReceivedCompletionBonus)
                {
                    CurrentState.HasReceivedCompletionBonus = true;

                    GainPoints(CompletionBonus);
                }
            }
        }
    }

    private void UpdateSceneState()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        // Detect a scene change and check the previous scene.
        if (TrackedSceneName != sceneName)
        {
            TrackedSceneName = sceneName;
        }

        int sceneIndex = -1;

        for (int i = 0; i < SceneNames.Length; i++)
        {
            if (SceneNames[i] == sceneName)
            {
                sceneIndex = i;
                break;
            }
        }

        if (sceneIndex == -1)
        {
            CurrentState = null;
            CurrentSceneIndex = -1;
            return;
        }

        if (sceneIndex == CurrentSceneIndex)
            return;

        if (SceneStates == null || sceneIndex >= SceneStates.Length)
        {
            Debug.LogError("SceneStates is missing an entry for " + sceneName);
            CurrentState = null;
            return;
        }

        CurrentState = SceneStates[sceneIndex];

        CurrentSceneIndex = sceneIndex;
    }

    // Called when the player enters the collider.
    public void WithinInterestPoint()
    {
        if (CurrentState == null)
            return;

        // Prevent multiple calls while already inside.
        if (CurrentState.IsInside)
            return;

        CurrentState.IsInside = true;

        // Only award the entry bonus once per collider per scene.
        if (!CurrentState.HasInteracted)
        {
            PlayerStats.Instance.RegisterInterestPointInteraction(PointID);

            CurrentState.HasInteracted = true;

            GainPoints(EnterBonus);

            InteractedPointIDs.Add(PointID);

            // Start the timer for the first interaction.
            CurrentState.DwellTimer = 0f;
            CurrentState.TimerCompleted = false;
        }
    }

    // Called when the player exits the collider.
    public void Cooldownperiod()
    {
        if (CurrentState == null)
            return;

        if (!CurrentState.IsInside)
            return;

        CurrentState.IsInside = false;

        // Only apply the penalty if the player has not completed
        // the timer and has not already received the completion bonus.
        if (!CurrentState.TimerCompleted &&
            !CurrentState.HasReceivedCompletionBonus)
        {
            LosePoints(Penalty);
        }

        // Reset timer for the next interaction.
        CurrentState.DwellTimer = 0f;

        CurrentState.TimerCompleted = false;

        // Round the final score.
        if (playerStats != null)
            playerStats.Playerpoints = Mathf.Round(playerStats.Playerpoints * 2f) / 2f;
    }

    // Returns how many unique interest points were interacted with
    // in the currently tracked scene.
    public int GetInteractedPointCount()
    {
        return InteractedPointIDs.Count;
    }

    public void GainPoints(float amountGain)
    {
        if (playerStats == null)
            return;

        playerStats.Playerpoints += amountGain;
    }

    public void LosePoints(float amountLose)
    {
        if (playerStats == null)
            return;

        playerStats.Playerpoints -= amountLose;
    }
}

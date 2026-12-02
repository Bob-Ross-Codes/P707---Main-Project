
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class CategorizeUserPoint : MonoBehaviour
{
    [System.Serializable]
    public class ScenePointState
    {
        [Header("Dwell Timer Settings")]

        [Tooltip("How many seconds the player must stay inside this point.")]
        public float DwellTime = 5f;

        [Header("Cooldown Settings")]

        [Tooltip("How many seconds after exiting before the player can receive the cooldown bonus.")]
        public float CooldownTimer = 10f;

        [Tooltip("Points awarded when entering after the cooldown has finished.")]
        public float CooldownBonus = 1f;

        [Header("Runtime State")]

        public float DwellTimer;

        public float CooldownTimerCurrent;

        public bool CooldownReady;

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

    [Tooltip("Points awarded when entering an interest point for the first time.")]
    public float EnterBonus = 1f;

    [Tooltip("Points awarded when returning.")]
    public float ReturnBonus = 2f;

    [Tooltip("Points lost if the player exits before completing the timer.")]
    public float Penalty = 1f;

    [Tooltip("Points gained when the timer is completed.")]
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

        // COOLDOWN TIMER
        // Counts while outside the interest point.
        if (!CurrentState.IsInside && !CurrentState.CooldownReady)
        {
            CurrentState.CooldownTimerCurrent += Time.deltaTime;

            if (CurrentState.CooldownTimerCurrent >= CurrentState.CooldownTimer)
            {
                CurrentState.CooldownTimerCurrent = CurrentState.CooldownTimer;

                CurrentState.CooldownReady = true;
            }
        }

        // Stop here if the player is outside.
        if (!CurrentState.IsInside)
            return;

        // DWELL TIMER
        // Counts while the player is inside.
        if (!CurrentState.TimerCompleted)
        {
            CurrentState.DwellTimer += Time.deltaTime;

            if (CurrentState.DwellTimer >= CurrentState.DwellTime)
            {
                CurrentState.DwellTimer = CurrentState.DwellTime;

                CurrentState.TimerCompleted = true;

                // Award completion bonus only once per state.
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
            CurrentSceneIndex = -1;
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

        if (CurrentState.IsInside)
            return;

        CurrentState.IsInside = true;

        // COOLDOWN BONUS
        // Award only if the cooldown finished while outside.
        if (CurrentState.CooldownReady)
        {
            GainPoints(CurrentState.CooldownBonus);

            // Reset cooldown for the next exit.
            CurrentState.CooldownReady = false;
            CurrentState.CooldownTimerCurrent = 0f;
        }

        // FIRST INTERACTION BONUS
        if (!CurrentState.HasInteracted)
        {
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.RegisterInterestPointInteraction(PointID);
            }

            CurrentState.HasInteracted = true;

            GainPoints(EnterBonus);

            InteractedPointIDs.Add(PointID);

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

        // Start the cooldown timer on exit.
        CurrentState.CooldownTimerCurrent = 0f;
        CurrentState.CooldownReady = false;

        // Apply penalty if the dwell timer was not completed.
        if (!CurrentState.TimerCompleted &&
            !CurrentState.HasReceivedCompletionBonus)
        {
            LosePoints(Penalty);
        }

        // Reset dwell timer.
        CurrentState.DwellTimer = 0f;
        CurrentState.TimerCompleted = false;

        // Round the final score to the nearest 0.5.
        if (playerStats != null)
        {
            playerStats.Playerpoints =
                Mathf.Round(playerStats.Playerpoints * 2f) / 2f;
        }
    }

    // Returns the number of unique interest points interacted with.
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

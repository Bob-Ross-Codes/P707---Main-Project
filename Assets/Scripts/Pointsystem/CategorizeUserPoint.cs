
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public class CategorizeUserPoint : MonoBehaviour
{
    [System.Serializable]
    public class ScenePointState
    {
        [Header("Timer Settings Within InterestPoint")]

        [Tooltip("How many seconds the player must stay inside the current interestpoint to recieve point bonus.")]
        public float InterestPoint_TimeAmount;

        [Tooltip("The timer itself, counting while within interestpoint, working with InterestPoint_TimeAmount. Counting Up")]
        public float TimeAmount_Timer;

        [Tooltip("State Which checks if the player within the interestpoint were able to finish/go over the threshold")]
        public bool TimerCompleted;

        [Tooltip("State Which checks if the player has recieved the CompletionBonus for the current interestpoint (AKA. read all and stayed thorugh the whole TimeAmount)")]
        public bool HasReadAndRecievedPoints;

        [Header("Cooldown Settings")]

        [Tooltip("How many seconds needs to pass before the player can receive the cooldown bonus.")]
        public float CooldownTimer;

        [Tooltip("The timer itself, counting while outside interestpoint, working with CooldownTimer. Counting Up")]
        public float CooldownTimerCurrent;

        [Tooltip("Points awarded when entering after the cooldown has finished")]
        public float CooldownBonus;

        [Tooltip("State Checking if the Cooldown is ready, so next time it enters the player gets a bonus")]
        public bool CooldownReady;

        [Tooltip("State Checking if player has recieved CooldownBonus")]
        public bool CoolDownBonusRecieved;

        [Header("Runtime State")]

        [Tooltip("State Which checks if the player has left the current Interestpoint")]
        public bool HasExitedInterestPoint;

        [Tooltip("State Which checks if the player is inside the current Interestpoint")]
        public bool IsInsideInterestPoint;
        [Tooltip("State Which checks if the player has interacted with the current Interestpoint")]
        public bool HasInteracted;
        [Tooltip("State Which checks if the player has recieved penalty for the current interestpoint")]
        public bool HasPenalty;

        [Tooltip("Total points gained or lost by this interest point state.")]
        public float PointsEarnedOrLost;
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
    public float EnterBonus;

    [Tooltip("Points lost if the player exits before completing the timer.")]
    public float Penalty;

    [Tooltip("Points gained when the timer is completed.")]
    public float CompletionBonus;

    private PlayerStats playerStats;

    // Shared interaction tracking across all instances.
    private static HashSet<string> InteractedPointIDs = new HashSet<string>();

    private static string TrackedSceneName;


    private void OnApplicationQuit()
    {
        if (SceneStates == null || SceneNames == null)
            return;

        int count = Mathf.Min(
            SceneStates.Length,
            SceneNames.Length
        );

        for (int i = 0; i < count; i++)
        {
            if (SceneStates[i] == null)
                continue;

            SaveSystem.SavePointValue(
                PointID,
                SceneNames[i],
                SceneStates[i].PointsEarnedOrLost
            );
        }
    }

    private void Start()
    {
        //Find playerstats for safety and Update scenestate to begin with
        playerStats = FindFirstObjectByType<PlayerStats>();

        UpdateSceneState();
    }

    private void Update()
    {
        //Update Scenestate (otherwise return
        UpdateSceneState();

        if (CurrentState == null)
            return;

        // COOLDOWN TIMER
        // Only counts after the player has exited the interest point.
        //Starts if the player has left interestpoint, not inside and cooldown NOT is ready
        if (CurrentState.HasExitedInterestPoint && !CurrentState.IsInsideInterestPoint && !CurrentState.CooldownReady)
        {
            CurrentState.CooldownTimerCurrent += Time.deltaTime;

            if (CurrentState.CooldownTimerCurrent >= CurrentState.CooldownTimer)
            {
                CurrentState.CooldownTimerCurrent = CurrentState.CooldownTimer;

                CurrentState.CooldownReady = true;
            }
        }

        // Stop here if the player is outside.
        if (!CurrentState.IsInsideInterestPoint)
            return;

        // DWELL TIMER
        // Counts while the player is inside.
        if (!CurrentState.TimerCompleted)
        {
            CurrentState.TimeAmount_Timer += Time.deltaTime;

            if (CurrentState.TimeAmount_Timer >= CurrentState.InterestPoint_TimeAmount)
            {
                CurrentState.TimeAmount_Timer = CurrentState.InterestPoint_TimeAmount;

                CurrentState.TimerCompleted = true;

                // Award completion bonus only once per state.
                if (!CurrentState.HasReadAndRecievedPoints)
                {
                    CurrentState.HasReadAndRecievedPoints = true;

                    GainPoints(CompletionBonus);
                }
            }
        }
    }

    //Scenestate. Updates all the time to call which scene is active and change the scipts path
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

        if (CurrentState.IsInsideInterestPoint)
            return;

        CurrentState.IsInsideInterestPoint = true;

        // Stop cooldown until the player exits again.
        CurrentState.HasExitedInterestPoint = false;

        // COOLDOWN BONUS
        //Checks if timer has reached and gives a one time point bonus
        if (CurrentState.CooldownReady)
        {
            if(!CurrentState.CoolDownBonusRecieved)
            {
                GainPoints(CurrentState.CooldownBonus);
                CurrentState.CoolDownBonusRecieved = true;
            }
            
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

            CurrentState.TimeAmount_Timer = 0f;
            CurrentState.TimerCompleted = false;
        }
    }

    // Called when the player exits the collider.
    public void Cooldownperiod()
    {
        if (CurrentState == null)
            return;

        if (!CurrentState.IsInsideInterestPoint)
            return;

        CurrentState.IsInsideInterestPoint = false;

        // Start the cooldown timer on exit.
        CurrentState.CooldownTimerCurrent = 0f;
        CurrentState.CooldownReady = false;

        // Apply penalty if the dwell timer was not completed.
        if (!CurrentState.TimerCompleted && !CurrentState.HasReadAndRecievedPoints)
        {
            if (!CurrentState.HasPenalty)
            {
                LosePoints(Penalty);
                CurrentState.HasPenalty = true;
            }
        }

        // Reset timer.
        CurrentState.TimeAmount_Timer = 0f;
        CurrentState.TimerCompleted = false;

        // Round the final score to the nearest 0.5.
        if (playerStats != null)
        {
            playerStats.Playerpoints =
                Mathf.Round(playerStats.Playerpoints * 2f) / 2f;
        }

        CurrentState.IsInsideInterestPoint = false;

        // Player has now actually exited.
        CurrentState.HasExitedInterestPoint = true;

        // Start cooldown timer from zero.
        CurrentState.CooldownTimerCurrent = 0f;
        CurrentState.CooldownReady = false;
    }

    // Returns the number of unique interest points interacted with. Used to figure out if a penalty should be recived for interacting with no points
    public int GetInteractedPointCount()
    {
        return InteractedPointIDs.Count;
    }

    //Regular PointGain
    public void GainPoints(float amountGain)
    {
        if (playerStats == null)
            return;

        playerStats.Playerpoints += amountGain;

        if (CurrentState != null)
        {
            CurrentState.PointsEarnedOrLost += amountGain;
        }
    }

    //Regular PointLoss
    public void LosePoints(float amountLose)
    {
        if (playerStats == null)
            return;

        playerStats.Playerpoints -= amountLose;

        if (CurrentState != null)
        {
            CurrentState.PointsEarnedOrLost -= amountLose;
            //SaveSystem.SaveLeftScene1(CurrentState.PointsEarnedOrLost);
        }
    }
}

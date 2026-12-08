
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms.Impl;
using static UnityEditor.ShaderGraph.Internal.KeywordDependentCollection;
using static UnityEngine.Rendering.HighDefinition.ScalableSettingLevelParameter;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    [Header("Playerstats and Categorization")]

    [Tooltip("Amount of points")]
    public float Playerpoints;

    [Tooltip("MaxPoint")]
    public float MaxPlayerpoints = 3f;

    [Tooltip("MinPoint")]
    public float MinPlayerpoints = -5f;

    //Dividere samlet point med 2 fra scene til scene så person har en chance for at vende frem eller tilbage fra hare->skilopadde eller omvendt.
    [Tooltip("Divide points with X to go from scene to scene")]
    public float PlayerpointsSceneDivition = 2;

    //Hvor mange point der er threshhold mellem de to grupper (sæt en værdi, den er 0 som standard)
    [Tooltip("Float Threshold between the two types")]
    public float CategorizationDivitionThreshold;

    [Tooltip("Player is classified as a Looker")]
    public bool Lookercategorization;

    [Tooltip("Player is classified as a Cooker")]
    public bool Cookercategorization;

    [Tooltip("How long the player needs to stand still for lowspeed")]
    public float timeThreshold;

    [Header("Interest Point Penalty")]
    public float PenaltyNoInteract = 3f;

    public float PenaltyNoInteractAmount = 0f;

    // Tracks unique interest points interacted with in the current scene.
    private HashSet<string> InteractedPointIDs = new HashSet<string>();

    //Coroutine for speed
    private Coroutine speedCoroutine;
    private bool FirstTimeEnterScene2 = false;
    private bool FirstTimeEnterScene3 = false;
    private float PlayerpointsZero = 0;

    [Header("Playerspeed")]
    public float speed;
    public float smoothing = 5f;
    private Vector3 lastPosition;
    private float smoothSpeed;
    public bool isLowSpeed;
    private int previousSceneIndex;

    private int currentSceneIndex;

    private void OnApplicationQuit()
    {
        Debug.Log("Saving all player data...");

        // Save all interest point values first.
        CategorizeUserPoint[] allPoints =
            FindObjectsByType<CategorizeUserPoint>(
                FindObjectsSortMode.None
            );

        foreach (CategorizeUserPoint point in allPoints)
        {
            point.SaveAllPointValues();
        }

        // Save the current scene score.
        int sceneIndex =
            SceneManager.GetActiveScene().buildIndex;

        if (sceneIndex == 1)
        {
            SaveSystem.SaveStat1(Playerpoints);
        }
        else if (sceneIndex == 2)
        {
            SaveSystem.SaveStat2(Playerpoints);
        }
        else if (sceneIndex == 3)
        {
            SaveSystem.SaveStat3(Playerpoints);
        }

        // Save the penalty amount.
        SaveSystem.SaveNoInteractionAmount(
            PenaltyNoInteractAmount
        );

        // Write everything to the JSON file ONCE.
        SaveSystem.SaveAsNewFile();

        Debug.Log("All stats saved!");
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        previousSceneIndex = SceneManager.GetActiveScene().buildIndex;

        SaveSystem.ResetAllStats();
    }

    void Start()
    {
        // Speed position
        lastPosition = transform.position;
        CategorizeUserPoint[] allPoints = FindObjectsByType<CategorizeUserPoint>(FindObjectsSortMode.None);
    }

    void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    // Called by CategorizeUserPoint when an interest point is successfully interacted with.
    public void RegisterInterestPointInteraction(string pointID)
    {
        if (string.IsNullOrEmpty(pointID))
            return;

        InteractedPointIDs.Add(pointID);
    }


    // Checks whether the player interacted with zero points in the previous scene.
    private void CheckIfZeroInterestPointsInteracted()
{
    float interactedCount = InteractedPointIDs.Count;

    // Calculate penalty.
    float penalty = Mathf.Max(0, PenaltyNoInteract - interactedCount);

    // Update player score.
    Playerpoints -= penalty;

    // Track cumulative score change from this function.
    PenaltyNoInteractAmount -= penalty;

    Debug.Log("Player points: " + Playerpoints);
    Debug.Log("Applied penalty: " + penalty);
    Debug.Log("Total penalty: " + PenaltyNoInteractAmount);
    Debug.Log("Interacted interest points: " + interactedCount);

    // Reset interaction tracking for the next scene.
    InteractedPointIDs.Clear();
}

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        currentSceneIndex = scene.buildIndex;

        // Check the previous scene BEFORE changing scenes.
        if (previousSceneIndex != currentSceneIndex &&
            previousSceneIndex >= 1 && previousSceneIndex <= 3)
        {
            CheckIfZeroInterestPointsInteracted();
        }

        // Scene 1 -> Scene 2
        if (previousSceneIndex == 1 && currentSceneIndex == 2)
        {
            Scene2Forward();
        }

        // Scene 2 -> Scene 3
        else if (previousSceneIndex == 2 && currentSceneIndex == 3)
        {
            Scene3Forward();
        }

        // Scene 3 -> Scene 2
        else if (previousSceneIndex == 3 && currentSceneIndex == 2)
        {
            Scene2Backward();
        }

        // Scene 2 -> Scene 1
        else if (previousSceneIndex == 2 && currentSceneIndex == 1)
        {
            Scene1Backward();
        }

        previousSceneIndex = currentSceneIndex;
    }

    void Scene2Forward()
    {
        Debug.Log("State: Scene 1 to 2 - Forward");

        //Save stats from scene 1
        SaveSystem.SaveStat1(Playerpoints);

        //Subtract point bonus or load stats
        if (FirstTimeEnterScene2)
        {
            Playerpoints = SaveSystem.Load().Scene_2_Score;
        }
        else
        {
            //First time in scene call (otherwise load the value)
            Playerpoints /= PlayerpointsSceneDivition;
            FirstTimeEnterScene2 = true;
        }

        //Show save path 
        Debug.Log(Application.persistentDataPath + "/save.json");

    }

    void Scene3Forward()
    {
        Debug.Log("State: Scene 2 to 3 - Forward");

        //Save stats from scene 1
        SaveSystem.SaveStat2(Playerpoints);

        //Subtract point bonus or load stats
        if (FirstTimeEnterScene3)
        {
            Playerpoints = SaveSystem.Load().Scene_3_Score;
        }
        else
        {
            //First time in scene call (otherwise load the value)
            Playerpoints /= PlayerpointsSceneDivition;
            FirstTimeEnterScene3 = true;
        }

        //Show save path 
        Debug.Log(Application.persistentDataPath + "/save.json");

    }

    void Scene2Backward()
    {
        //Save player points
        SaveSystem.SaveStat3(Playerpoints);

        Debug.Log("State: Scene 3 to 2 - Backward");
        Playerpoints = SaveSystem.Load().Scene_2_Score;
        //Show save path 
        Debug.Log(Application.persistentDataPath + "/save.json");
        
    }

    void Scene1Backward()
    {
        Debug.Log("State: Scene 2 to 1 - Backward");
        Playerpoints = SaveSystem.Load().Scene_1_Score;
        //Show save path 
        Debug.Log(Application.persistentDataPath + "/save.json");
    }

private void Update()
    {
        Playerpoints = Mathf.Clamp(Playerpoints, MinPlayerpoints, MaxPlayerpoints);

        speedCoroutine = StartCoroutine(CheckPlayerSpeed());

        if (Playerpoints < CategorizationDivitionThreshold)
        {
            Lookercategorization = true;
            Cookercategorization = false;
        }
        else if (Playerpoints > CategorizationDivitionThreshold)
        {
            Lookercategorization = false;
            Cookercategorization = true;
        }

        //***********************************
        //ALL BELOW IS PLAYERSPEED
        //***********************************

        // Calculate distance moved this frame
        float distance = Vector3.Distance(
            transform.position,
            lastPosition
        );

        // Calculate raw speed
        float rawSpeed = distance / Time.deltaTime;

        // Smooth the speed
        smoothSpeed = Mathf.Lerp(
            smoothSpeed,
            rawSpeed,
            Time.deltaTime * smoothing
        );

        // Apply deadzone
        if (smoothSpeed < 0.001f)
        {
            smoothSpeed = 0f;
        }

        speed = Mathf.Max(0f, smoothSpeed);

        // Remember position
        lastPosition = transform.position;
    }

    IEnumerator CheckPlayerSpeed()
    {
        float timer = 0f;
        
        while (true)
        {
            if (speed < 1f)
            {
                timer += Time.deltaTime;

                if (timer >= timeThreshold && !isLowSpeed)
                {
                    isLowSpeed = true;
                    OnLowSpeed();
                }
            }
            else
            {
                timer = 0f;

                if (isLowSpeed)
                {
                    isLowSpeed = false;
                    OnSpeedRecovered();
                }
            }

            yield return null;
        }
    }

    private void OnLowSpeed()
    {
        Debug.Log("Lower speed achieved");
    }

    private void OnSpeedRecovered()
    {
        Debug.Log("Speed recovered");
    }
}

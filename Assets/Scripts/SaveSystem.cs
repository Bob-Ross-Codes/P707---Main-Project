
using UnityEngine;
using System.IO;
using System.Collections.Generic;

[System.Serializable]
public class PointValueData
{
    //States
    public bool HasReadAndRecievedPoints;
    public bool ReEnterBonusRecieved;
    public bool HasInteracted;
    public bool HasRecievedPenalty;
    
    //Points
    public string PointID;
    public string SceneName;
    public float PointsEarnedOrLost;
    public float TimeSpentInPoint;
}

[System.Serializable]
public class SaveData
{
    // Scene scores
    public float Scene_1_Score;
    public float Scene_2_Score;
    public float Scene_3_Score;
    
    //Penalty amount (from leaving a scene with NO interactions
    public float PenaltyNoInteractAmount;

    // Individual interest point values
    public List<PointValueData> PointValues =
        new List<PointValueData>();
}

public static class SaveSystem
{
    private static string SavePath =
        @"C:\Users\MED707 - E26\Documents\PointData_Json\save.json";

    // LOAD ALL DATA
    public static SaveData Load()
    {
        if (File.Exists(SavePath))
        {
            string json = File.ReadAllText(SavePath);

            SaveData data =
                JsonUtility.FromJson<SaveData>(json);

            if (data == null)
                data = new SaveData();

            if (data.PointValues == null)
                data.PointValues = new List<PointValueData>();

            return data;
        }

        return new SaveData();
    }

    // SAVE ALL DATA
    private static void SaveAll(SaveData data)
    {
        Directory.CreateDirectory(
            Path.GetDirectoryName(SavePath)
        );

        string json = JsonUtility.ToJson(data, true);

        File.WriteAllText(SavePath, json);

        Debug.Log("SAVED TO: " + SavePath);
    }

    // SAVE INDIVIDUAL INTEREST POINT VALUE
    public static void SavePointValue(
     string pointID,
     string sceneName,
     float points,
     float timespent,
     bool hasReadAndReceivedPoints,
     bool reEnterBonusReceived,
     bool hasInteracted,
     bool hasReceivedPenalty)
    {
        if (string.IsNullOrEmpty(pointID))
        {
            Debug.LogError("PointID is missing!");
            return;
        }

        SaveData data = Load();

        // Find the existing entry for this point and scene.
        PointValueData existing = data.PointValues.Find(
            x => x.PointID == pointID &&
                 x.SceneName == sceneName
        );

        if (existing != null)
        {
            // Update the existing values.
            existing.PointsEarnedOrLost = points;

            existing.TimeSpentInPoint = timespent;

            existing.HasReadAndRecievedPoints =
                hasReadAndReceivedPoints;

            existing.ReEnterBonusRecieved =
                reEnterBonusReceived;

            existing.HasInteracted =
                hasInteracted;

            existing.HasRecievedPenalty =
                hasReceivedPenalty;
        }
        else
        {
            // Create a new entry.
            PointValueData newEntry = new PointValueData();

            newEntry.PointID = pointID;
            newEntry.SceneName = sceneName;

            newEntry.PointsEarnedOrLost = points;

            newEntry.TimeSpentInPoint = timespent;

            newEntry.HasReadAndRecievedPoints =
                hasReadAndReceivedPoints;

            newEntry.ReEnterBonusRecieved =
                reEnterBonusReceived;

            newEntry.HasInteracted =
                hasInteracted;

            newEntry.HasRecievedPenalty =
                hasReceivedPenalty;

            data.PointValues.Add(newEntry);
        }

        SaveAll(data);

        Debug.Log(
            "Saved point: " + pointID +
            " | Scene: " + sceneName +
            " | Value: " + points +
            " | Value: " + timespent +
            " | Read: " + hasReadAndReceivedPoints +
            " | ReEnterBonus: " + reEnterBonusReceived +
            " | Interacted: " + hasInteracted +
            " | Penalty: " + hasReceivedPenalty
        );
    }

    // GET INDIVIDUAL INTEREST POINT VALUE
    public static float GetPointValue(
        string pointID,
        string sceneName)
    {
        SaveData data = Load();

        PointValueData entry = data.PointValues.Find(
            x => x.PointID == pointID &&
                 x.SceneName == sceneName
        );

        if (entry != null)
            return entry.PointsEarnedOrLost;

        return 0f;
    }

    // RESET ALL VALUES TO 0
    public static void ResetAllStats()
    {
        SaveData data = new SaveData();

        data.Scene_1_Score = 0;
        data.Scene_2_Score = 0;
        data.Scene_3_Score = 0;
        data.PenaltyNoInteractAmount = 0;

        // Clear all individual point values.
        data.PointValues.Clear();

        SaveAll(data);

        Debug.Log("All stats have been reset to 0");
    }

    // SAVE SCENE SCORES
    public static void SaveStat1(float value)
    {
        SaveData data = Load();
        data.Scene_1_Score = value;
        SaveAll(data);
    }

    public static void SaveStat2(float value)
    {
        SaveData data = Load();
        data.Scene_2_Score = value;
        SaveAll(data);
    }

    public static void SaveStat3(float value)
    {
        SaveData data = Load();
        data.Scene_3_Score = value;
        SaveAll(data);
    }

    public static void SaveNoInteractionAmount(float value)
    {
        SaveData data = Load();
        data.PenaltyNoInteractAmount = value;
        SaveAll(data);
    }

    // SAVE AS NEW FILE
    public static void SaveAsNewFile()
    {
        SaveData data = Load();

        string json = JsonUtility.ToJson(data, true);

        string fileName = "save_" +
            System.DateTime.Now.ToString(
                "yyyy-MM-dd_HHmmss"
            ) + ".json";

        Directory.CreateDirectory(
            Path.GetDirectoryName(SavePath)
        );

        string newPath = Path.Combine(
            Path.GetDirectoryName(SavePath),
            fileName
        );

        File.WriteAllText(newPath, json);

        Debug.Log("New save created: " + newPath);
    }
}

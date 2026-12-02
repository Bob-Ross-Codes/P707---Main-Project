
using UnityEngine;
using System.IO;

[System.Serializable]
public class SaveData
{
    // Scene scores
    public float Scene_1_Score;
    public float Scene_2_Score;
    public float Scene_3_Score;

    // Left gain or loss
    public float Scene_1_LeftGainOrLost;
    public float Scene_2_LeftGainOrLost;
    public float Scene_3_LeftGainOrLost;

    // Mid gain or loss
    public float Scene_1_MidGainOrLost;
    public float Scene_2_MidGainOrLost;
    public float Scene_3_MidGainOrLost;

    // Right gain or loss
    public float Scene_1_RightGainOrLost;
    public float Scene_2_RightGainOrLost;
    public float Scene_3_RightGainOrLost;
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
            return JsonUtility.FromJson<SaveData>(json);
        }

        return new SaveData();
    }

    // RESET ALL VALUES TO 0
    public static void ResetAllStats()
    {
        SaveData data = new SaveData();

        data.Scene_1_Score = 0;
        data.Scene_2_Score = 0;
        data.Scene_3_Score = 0;

        data.Scene_1_LeftGainOrLost = 0;
        data.Scene_2_LeftGainOrLost = 0;
        data.Scene_3_LeftGainOrLost = 0;

        data.Scene_1_MidGainOrLost = 0;
        data.Scene_2_MidGainOrLost = 0;
        data.Scene_3_MidGainOrLost = 0;

        data.Scene_1_RightGainOrLost = 0;
        data.Scene_2_RightGainOrLost = 0;
        data.Scene_3_RightGainOrLost = 0;

        SaveAll(data);

        Debug.Log("All stats have been reset to 0");
    }

    // SAVE ALL DATA
    private static void SaveAll(SaveData data)
    {
        // Create folder if it doesn't exist
        Directory.CreateDirectory(
            Path.GetDirectoryName(SavePath)
        );

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);

        Debug.Log("SAVED TO: " + SavePath);
    }

    // SAVE INDIVIDUAL VALUES

    // Scene scores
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

    // Left gain or loss
    public static void SaveLeftScene1(float value)
    {
        SaveData data = Load();
        data.Scene_1_LeftGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveLeftScene2(float value)
    {
        SaveData data = Load();
        data.Scene_2_LeftGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveLeftScene3(float value)
    {
        SaveData data = Load();
        data.Scene_3_LeftGainOrLost = value;
        SaveAll(data);
    }

    // Mid gain or loss
    public static void SaveMidScene1(float value)
    {
        SaveData data = Load();
        data.Scene_1_MidGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveMidScene2(float value)
    {
        SaveData data = Load();
        data.Scene_2_MidGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveMidScene3(float value)
    {
        SaveData data = Load();
        data.Scene_3_MidGainOrLost = value;
        SaveAll(data);
    }

    // Right gain or loss
    public static void SaveRightScene1(float value)
    {
        SaveData data = Load();
        data.Scene_1_RightGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveRightScene2(float value)
    {
        SaveData data = Load();
        data.Scene_2_RightGainOrLost = value;
        SaveAll(data);
    }

    public static void SaveRightScene3(float value)
    {
        SaveData data = Load();
        data.Scene_3_RightGainOrLost = value;
        SaveAll(data);
    }

    // SAVE AS NEW FILE
    public static void SaveAsNewFile()
    {
        // Load current values
        SaveData data = Load();

        // Convert to JSON
        string json = JsonUtility.ToJson(data, true);

        // Create unique filename using timestamp
        string fileName = "save_" +
            System.DateTime.Now.ToString("yyyy-MM-dd_HHmmss")
            + ".json";

        // Create folder if it doesn't exist
        Directory.CreateDirectory(
            Path.GetDirectoryName(SavePath)
        );

        // Save as a new file
        string newPath = Path.Combine(
            Path.GetDirectoryName(SavePath),
            fileName
        );

        File.WriteAllText(newPath, json);

        Debug.Log("New save created: " + newPath);
    }
}

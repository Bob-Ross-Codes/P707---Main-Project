
using UnityEngine;
using System.IO;

[System.Serializable]
public class SaveData
{
    public float value1;
    public float value2;
    public float value3;
}

public static class SaveSystem
{
    private static string SavePath =>
        Application.persistentDataPath + "/save.json";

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

        data.value1 = 0;
        data.value2 = 0;
        data.value3 = 0;

        SaveAll(data);

        Debug.Log("All stats have been reset to 0");
    }

    // SAVE ALL DATA
    private static void SaveAll(SaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);

        Debug.Log("SAVED TO: " + SavePath);
    }

    // SAVE INDIVIDUAL VALUES
    public static void SaveStat1(float value)
    {
        SaveData data = Load();
        data.value1 = value;
        SaveAll(data);
    }

    public static void SaveStat2(float value)
    {
        SaveData data = Load();
        data.value2 = value;
        SaveAll(data);
    }

    public static void SaveStat3(float value)
    {
        SaveData data = Load();
        data.value3 = value;
        SaveAll(data);
    }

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

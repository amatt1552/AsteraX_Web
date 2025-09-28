//#define DEBUG_VerboseConsoleLogging

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;

// This is a static class, so everything in it must be static
static public class SaveGameManager
{
    // ———————————————— Statics ———————————————— //
    static private SaveFile SAVE_FILE;
    static private string   FILE_PATH;
	// LOCK, if true, prevents the game from saving. This avoids issues that can
	//  happen while loading files.
    static public bool LOCK
    {
        get;
        private set;
    }


    static SaveGameManager()
    {
        LOCK = false;
        FILE_PATH = Application.persistentDataPath + "/AsteraX.save";

#if DEBUG_VerboseConsoleLogging
        Debug.Log("SaveGameManager:Awake() – Path: " + filePath);
#endif

        SAVE_FILE = new SaveFile();
    }


    static public void Save()
    {
        // If this is LOCKed, don't save
        if (LOCK) return;

        SAVE_FILE.progress = Achievements.GetProgress();
        SAVE_FILE.achievements = Achievements.GetAchievements();
        SAVE_FILE.muteMusic = AsteraX.IsMusicMuted();
		SAVE_FILE.muteEffects = AsteraX.IsSoundEffectsMuted();

        string jsonSaveFile = JsonUtility.ToJson(SAVE_FILE, true);

        File.WriteAllText(FILE_PATH, jsonSaveFile);

#if DEBUG_VerboseConsoleLogging
        Debug.Log("SaveGameManager:Save() – Path: " + filePath);
        Debug.Log("SaveGameManager:Save() – JSON: " + jsonSaveFile);
#endif
    }


    static public void Load()
    {
        if (File.Exists(FILE_PATH))
        {
            string dataAsJson = File.ReadAllText(FILE_PATH);
#if DEBUG_VerboseConsoleLogging
            Debug.Log("SaveGameManager:Load() – File text is:\n" + dataAsJson);
#endif

            try
            {
				SAVE_FILE = JsonUtility.FromJson<SaveFile>(dataAsJson);
            }
            catch
            {
                Debug.LogWarning("SaveGameManager:Load() – SaveFile was malformed.\n" + dataAsJson);
                return;
            }

#if DEBUG_VerboseConsoleLogging
            Debug.Log("SaveGameManager:Load() – Successfully loaded save file.");
#endif
            LOCK = true;
            // Load the Achievements
            Achievements.LoadDataFromSaveFile(SAVE_FILE);
			AsteraX.LoadDataFromSaveFile(SAVE_FILE);

            LOCK = false;
        }
        else
        {

#if DEBUG_VerboseConsoleLogging
            Debug.LogWarning("SaveGameManager:Load() – Unable to find save file. "
                + "This is totally fine if you've never gotten a game over "
                + "or completed an Achievement, which is when the game is saved.");
#endif

        }
    }


    static public void DeleteSave()
    {
        if (File.Exists(FILE_PATH))
        {
            File.Delete(FILE_PATH);
            SAVE_FILE = new SaveFile();
            Debug.Log("SaveGameManager:DeleteSave() – Successfully deleted save file.");
        }
        else
        {
            Debug.LogWarning("SaveGameManager:DeleteSave() – Unable to find and delete save file!"
                + " This is absolutely fine if you've never saved or have just deleted the file.");
        }

        Achievements.ClearAchievements();
    }
	/// <summary>
	/// this will also save.
	/// </summary>
	/// <param name="score"></param>
	/// <returns></returns>
    static internal bool CheckHighScore(int score)
    {
        if (score > SAVE_FILE.highScore)
        {
            SAVE_FILE.highScore = score;

			Save();
            return true;
        }
		return false;
    }
}



// A class must be serializable to be converted to and from JSON by JsonUtility.
[System.Serializable]
public class SaveFile
{
    public Progress progress;
    public AchievementSettings[] achievements;
	public bool muteMusic = true;
	public bool muteEffects = false;
    public int highScore = 5000;
}
using System;
using System.IO;
using UnityEngine;

namespace RailRush.Core
{
    [Serializable]
    public class MissionSave
    {
        public string id;
        public int progress;
        public bool completed;
    }

    /// <summary>Everything that survives a session.</summary>
    [Serializable]
    public class SaveData
    {
        public int coins;
        public int highScore;
        public int bestDistance;
        public int runsPlayed;
        public int totalCoinsEarned;
        public int selectedCharacter;
        public bool[] unlockedCharacters = new bool[] { true, false, false, false, false };
        public bool sfxEnabled = true;
        public bool musicEnabled = true;
        public bool highQuality = true;
        public MissionSave[] missions;

        public void EnsureValid(int characterCount)
        {
            if (unlockedCharacters == null || unlockedCharacters.Length != characterCount)
            {
                bool[] fixedArray = new bool[characterCount];
                for (int i = 0; i < characterCount; i++)
                {
                    fixedArray[i] = unlockedCharacters != null && i < unlockedCharacters.Length && unlockedCharacters[i];
                }
                fixedArray[0] = true;
                unlockedCharacters = fixedArray;
            }
            selectedCharacter = Mathf.Clamp(selectedCharacter, 0, characterCount - 1);
            if (!unlockedCharacters[selectedCharacter]) selectedCharacter = 0;
            coins = Mathf.Max(0, coins);
            totalCoinsEarned = Mathf.Max(totalCoinsEarned, 0);
        }
    }

    /// <summary>Local JSON profile in Application.persistentDataPath.</summary>
    public static class SaveSystem
    {
        const string FileName = "railrush_profile.json";

        public static string FilePath { get { return Path.Combine(Application.persistentDataPath, FileName); } }

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                    if (data != null) return data;
                    Debug.LogWarning("[RailRush] Save file unreadable, starting a fresh profile.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] Could not read save file: " + e.Message);
            }
            return new SaveData();
        }

        public static void Save(SaveData data)
        {
            if (data == null) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] Could not write save file: " + e.Message);
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RailRush] Could not delete save file: " + e.Message);
            }
        }
    }
}

using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Data-only definition of a playable runner: a colour scheme, an unlock cost
    /// and an optional rigged body. Stage 1 builds the body from primitives, so a
    /// character needs no prefab.
    /// </summary>
    [System.Serializable]
    public class CharacterDefinition
    {
        public string id;
        public string displayName;
        public string tagline;
        public Color skinColor;
        public Color shirtColor;
        public Color trouserColor;
        public Color shoeColor;
        public Color accentColor;
        public Color hairColor;
        public int unlockCost;
        public GameObject bodyPrefab;

        public CharacterDefinition(string id, string displayName, string tagline, Color skin, Color shirt,
                                   Color trousers, Color shoes, Color accent, Color hair, int unlockCost)
        {
            this.id = id;
            this.displayName = displayName;
            this.tagline = tagline;
            skinColor = skin;
            shirtColor = shirt;
            trouserColor = trousers;
            shoeColor = shoes;
            accentColor = accent;
            hairColor = hair;
            this.unlockCost = unlockCost;
        }
    }

    /// <summary>Static roster. Index matches SaveData.unlockedCharacters.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static partial class CharacterCatalog
    {
        static CharacterDefinition[] characters;

        public static int Count { get { return All.Length; } }

        public static CharacterDefinition[] All
        {
            get
            {
                if (characters == null)
                {
                    characters = new CharacterDefinition[]
                    {
                        new CharacterDefinition("kiran", "Kiran", "The regular", new Color(0.78f, 0.6f, 0.44f),
                            new Color(0.16f, 0.44f, 0.86f), new Color(0.14f, 0.16f, 0.22f), new Color(0.95f, 0.96f, 0.98f),
                            new Color(0.98f, 0.72f, 0.16f), new Color(0.16f, 0.13f, 0.12f), 0),

                        new CharacterDefinition("meera", "Meera", "Station sprinter", new Color(0.72f, 0.5f, 0.36f),
                            new Color(0.9f, 0.22f, 0.26f), new Color(0.2f, 0.2f, 0.24f), new Color(0.99f, 0.99f, 0.99f),
                            new Color(0.2f, 0.82f, 0.86f), new Color(0.1f, 0.09f, 0.1f), 500),

                        new CharacterDefinition("arjun", "Arjun", "Track mechanic", new Color(0.56f, 0.4f, 0.3f),
                            new Color(0.22f, 0.72f, 0.44f), new Color(0.16f, 0.18f, 0.22f), new Color(0.96f, 0.9f, 0.72f),
                            new Color(0.95f, 0.55f, 0.2f), new Color(0.22f, 0.16f, 0.12f), 1500),

                        new CharacterDefinition("zoya", "Zoya", "Night courier", new Color(0.84f, 0.68f, 0.54f),
                            new Color(0.26f, 0.24f, 0.38f), new Color(0.12f, 0.12f, 0.16f), new Color(0.86f, 0.87f, 0.94f),
                            new Color(0.62f, 0.38f, 0.96f), new Color(0.5f, 0.16f, 0.4f), 3000),

                        new CharacterDefinition("ravi", "Ravi", "Platform legend", new Color(0.62f, 0.44f, 0.32f),
                            new Color(0.98f, 0.78f, 0.2f), new Color(0.18f, 0.2f, 0.26f), new Color(0.2f, 0.2f, 0.22f),
                            new Color(0.9f, 0.3f, 0.5f), new Color(0.08f, 0.08f, 0.09f), 6000)
                    };
                }
                return characters;
            }
        }

        public static CharacterDefinition Get(int index)
        {
            CharacterDefinition[] all = All;
            return all[Mathf.Clamp(index, 0, all.Length - 1)];
        }
    }
}

using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Safety net for builds: if no GameBootstrap exists in the loaded scene (for
    /// example a scene whose script reference was lost, or an empty scene), one is
    /// created at startup. This is what lets the shipped Main.unity stay trivial and
    /// what makes a headless Cloud Build produce a playable player.
    /// </summary>
    public static class AutoBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<GameBootstrap>() != null) return;

            GameObject host = new GameObject("GameBootstrap");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<GameBootstrap>();
        }
    }
}

using UnityEngine;

namespace Sortomaten
{
    /// <summary>Starter spillet i enhver scene uden manuel opsætning: hele spillet bygges i kode.</summary>
    public static class GameBoot
    {
        /// <summary>Sæt til false fra tests eller værktøjer, der ikke vil have spillet startet.</summary>
        public static bool Enabled = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Enabled || Object.FindAnyObjectByType<SortomatenGame>() != null)
                return;

            new GameObject("Sortomaten").AddComponent<SortomatenGame>();
        }
    }
}

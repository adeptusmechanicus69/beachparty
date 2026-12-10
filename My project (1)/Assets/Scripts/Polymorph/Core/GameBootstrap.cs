using UnityEngine;

namespace Polymorph
{
    /// <summary>Press Play in any scene: the whole game builds itself. No scene setup needed.</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;
            new GameObject("BEACH PARTY SWARM").AddComponent<GameManager>();
        }
    }
}

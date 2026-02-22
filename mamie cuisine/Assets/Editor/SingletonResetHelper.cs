using UnityEngine;
using MamieCuisine.Core;
using MamieCuisine.Audio;
using MamieCuisine.Gameplay;

/// <summary>
/// Resets all Singleton static fields on domain reload (Enter Play Mode).
/// Lives in Editor/ folder so it compiles into Assembly-CSharp-Editor
/// which references Assembly-CSharp and can see all game namespaces.
/// </summary>
internal static class SingletonResetHelper
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetAll()
    {
        Singleton<GameManager>.ResetStaticState();
        Singleton<LevelManager>.ResetStaticState();
        Singleton<SceneLoader>.ResetStaticState();
        Singleton<AudioManager>.ResetStaticState();
        Singleton<EventManager>.ResetStaticState();
    }
}

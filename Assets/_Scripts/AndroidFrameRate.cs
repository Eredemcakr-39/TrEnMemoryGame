#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

internal static class AndroidFrameRate
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void SetTargetFrameRate()
    {
        Application.targetFrameRate = 60;
    }
}
#endif


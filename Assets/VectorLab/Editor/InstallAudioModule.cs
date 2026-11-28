using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace VectorLab
{
    internal static class InstallAudioModule
    {
        public static void Run()
        {
            var request = Client.Add("com.unity.modules.audio");
            EditorApplication.update += Poll;
            void Poll()
            {
                if (!request.IsCompleted)
                    return;
                EditorApplication.update -= Poll;
                if (request.Status == StatusCode.Success)
                    Debug.Log($"AUDIO MODULE READY | {request.Result.packageId}");
                else
                    Debug.LogError(request.Error.message);
                EditorApplication.Exit(request.Status == StatusCode.Success ? 0 : 1);
            }
        }
    }
}

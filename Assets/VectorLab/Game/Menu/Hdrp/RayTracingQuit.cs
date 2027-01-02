#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VectorLab.Game
{
    // With ray tracing built in, Unity 6000.3 crashes in D3D12Core.dll while it
    // takes the graphics device down, whether or not a ray was ever traced.
    // Everything of ours is put away first, then the process ends before that.
    internal static class RayTracingQuit
    {
        private static bool failed,ending;
        [DllImport("kernel32.dll")]private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")]private static extern bool TerminateProcess(IntPtr process,uint code);

        public static void Install()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-vector-normal-quit")>=0)return;
            // The code given to Application.Quit cannot be read back; a failed check logs FAIL as an error.
            Application.logMessageReceived+=(text,trace,type)=>failed|=type!=LogType.Log&&type!=LogType.Warning&&text.Contains("FAIL");
            Application.quitting+=End;
        }
        private static void End()
        {
            if(ending)return;ending=true;
            // Lets go of wheels, worker threads, files and sounds cleanly (triggers OnDisable + OnDestroy) before exiting.
            for(int i=0;i<SceneManager.sceneCount;i++)
                foreach(var root in SceneManager.GetSceneAt(i).GetRootGameObjects())
                    try{root.SetActive(false);UnityEngine.Object.DestroyImmediate(root);}catch(Exception e){Debug.LogException(e);}
            PlayerPrefs.Save();
            TerminateProcess(GetCurrentProcess(),failed?1u:0u);
        }
    }
}
#endif

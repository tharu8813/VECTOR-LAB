#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // Started for a picture, a recording or a check, the game is not heard. All of it
    // still sounds inside, so that recordings and checks of the sound work as before.
    //   -vector-loud lets a test be heard.
    internal sealed class SilentRun : MonoBehaviour
    {
        private sealed class Mute : MonoBehaviour
        {private void OnAudioFilterRead(float[] data,int channels)=>Array.Clear(data,0,data.Length);}
        private AudioListener ears;
        private DrivingSoundRecorder recorder;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Look()
        {
            bool test=false;foreach(string a in Environment.GetCommandLineArgs())
            {
                if(a=="-vector-loud")return;
                test|=a.StartsWith("-vector-render-",StringComparison.Ordinal)||(a.EndsWith("-check",StringComparison.Ordinal)||a.EndsWith("-checks",StringComparison.Ordinal)||a.EndsWith("-smoke",StringComparison.Ordinal))&&a.StartsWith("-vector-",StringComparison.Ordinal)||a=="-vector-sound-wav";
            }
            if(!test)return;
            var made=new GameObject("Silent run").AddComponent<SilentRun>();DontDestroyOnLoad(made.gameObject);
            // Until there is a listener with a mute of its own.
            Hush();
        }
        private static void Hush()
        {foreach(var ears in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))if(ears.GetComponent<Mute>()==null)ears.gameObject.AddComponent<Mute>();}
        private void Update()
        {
            if(ears==null||!ears.isActiveAndEnabled){Hush();ears=FindFirstObjectByType<AudioListener>();recorder=null;if(ears==null)return;}
            // A recorder that came later has to hear first: the mute goes behind it again.
            if(recorder==null&&ears.TryGetComponent(out recorder)){Destroy(ears.GetComponent<Mute>());ears.gameObject.AddComponent<Mute>();}
        }
    }
}
#endif

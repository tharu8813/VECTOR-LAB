#if UNITY_5_3_OR_NEWER
using System;
using UnityEngine;

namespace VectorLab.Research
{
    // After every other script of a frame, just before the picture is drawn.
    [DefaultExecutionOrder(32000)]
    internal sealed class LastOfFrame:MonoBehaviour
    {
        public Action Then;
        private void LateUpdate()=>Then?.Invoke();
    }
}
#endif

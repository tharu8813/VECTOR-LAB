#if UNITY_5_3_OR_NEWER
using System;
using System.Collections;
using UnityEngine;

namespace VectorLab.Research
{
    // Marks, smoke, sparks and glass around the driven car. Implemented in the
    // game assembly, which this one cannot see. Reads the session, never changes it.
    public interface IDrivingEffects
    {
        void Begin(RefinedSpatialDrivingSession session,RefinedSedanAsset sedan,CarModel car,Transform parent);
        // After every physics tick.
        void Step();
        // The drawn sedan of this frame. Folds broken windows away.
        void Body(Vector3[] vertices);
        // 0 whole, 1 cracked, 2 broken; u and v tell where it was struck.
        int WindowState(int pane,out float u,out float v);
        void Draw(SpatialDaytime.Time time);
        void End();
        // Pictures of each effect. Pick selects a map by name, assists off.
        IEnumerator Film(string prefix,Camera camera,RefinedSkinPreview preview,Action<string> pick);
    }
    public static class DrivingEffectsSlot
    {
        // Null without the game assembly; then nothing is drawn.
        public static IDrivingEffects Current { get; set; }
    }
}
#endif

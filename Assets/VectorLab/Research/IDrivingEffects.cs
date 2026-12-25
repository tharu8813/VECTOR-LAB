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
        // White is how bright a white surface is on the screen, rain 0 to 1.
        void Draw(Color white,float rain,Camera camera);
        // What there is to hear of the wheels, the body and the windows.
        void Listen(ref DrivingSoundScene scene);
        void End();
        // Pictures of each effect. Pick selects a map by name, assists off.
        IEnumerator Film(string prefix,Camera camera,RefinedSkinPreview preview,Action<string> pick);
    }
    public struct DrivingSoundScene
    {
        // Strongest slide of a tyre and the share of wheels on the ground, 0 to 1.
        public float Slide,Contact;
        // How far the fire of the engine has spread, 0 to 1.
        public float Fire;
        // 0 asphalt, 1 dirt, 2 grass.
        public int Surface,CrackedWindows,BrokenWindows;
        public long Sparks;
    }
    public static class DrivingEffectsSlot
    {
        // Null without the game assembly; then nothing is drawn.
        public static IDrivingEffects Current { get; set; }
    }
}
#endif

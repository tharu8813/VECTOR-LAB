using UnityEditor;
using UnityEditor.SceneManagement;

namespace VectorLab
{
    public static class PlaySpatialDriving
    {
        [MenuItem("Vector Lab/Play Spatial Driving")]
        public static void Run()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene("Assets/VectorLab/SpatialDriving.unity");
                EditorApplication.EnterPlaymode();
            };
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;

namespace ForgottenVillage.Editor
{
    public static class EndingDemoMenu
    {
        [MenuItem("Forgotten Village/Play Abandoned House demo")]
        public static void Play()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/TheForgottenVillage/Scenes/EndingDemo.unity");
            EditorApplication.isPlaying = true;
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FitQuest.Editor
{
    public static class SimulatorLauncher
    {
        [MenuItem("Tools/FitQuest/Play in Device Simulator")]
        public static void Play()
        {
            if (EditorApplication.isPlaying) { FocusSimulator(); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            bool opened = EditorApplication.ExecuteMenuItem("Window/General/Device Simulator");
            if (!opened)
            {
                Debug.LogError("Device Simulator 메뉴를 열 수 없습니다. Window > General에서 직접 열어 주세요.");
                return;
            }
            SessionState.SetBool("FitQuest.FocusSimulator", true);
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            FocusSimulator();
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
            Debug.Log("FITQUEST_DEVICE_SIMULATOR_STARTED");
        }
        [InitializeOnLoadMethod]
        private static void RegisterFocus()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("FitQuest.FocusSimulator", false)) return;
            SessionState.SetBool("FitQuest.FocusSimulator", false);
            EditorApplication.delayCall += FocusSimulator;
        }

        public static void FocusSimulator()
        {
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
            {
                if (window.GetType().FullName != "UnityEditor.DeviceSimulation.SimulatorWindow") continue;
                window.Show();
                window.position = new Rect(100, 100, 430, 800);
                window.Focus();
                window.Repaint();
                return;
            }
        }
    }
}

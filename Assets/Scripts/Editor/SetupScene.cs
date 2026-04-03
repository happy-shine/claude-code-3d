#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Scene;
using ClaudeCode3D.Agents;
using ClaudeCode3D.Tools;
using ClaudeCode3D.Interaction;
using ClaudeCode3D.UI;
using ClaudeCode3D.Audio;
using ClaudeCode3D.Data;

namespace ClaudeCode3D.Editor
{
    public static class SetupScene
    {
        [MenuItem("ClaudeCode3D/Create Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            var cam = camObj.AddComponent<Camera>();
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<CameraController>();
            camObj.transform.position = new Vector3(0, 30, -30);
            camObj.transform.LookAt(Vector3.zero);

            // Core systems
            var core = new GameObject("GameSystems");
            core.AddComponent<GameController>();
            core.AddComponent<EventBridge>();

            // Scene
            var sceneObj = new GameObject("OfficeScene");
            sceneObj.AddComponent<OfficeSceneManager>();

            // Managers
            var managers = new GameObject("Managers");
            managers.AddComponent<DeskManager>();
            managers.AddComponent<AgentManager>();
            managers.AddComponent<ToolVisualizer>();
            managers.AddComponent<FileStackManager>();
            managers.AddComponent<DeskDisplay>();
            managers.AddComponent<ScreenRenderer>();
            managers.AddComponent<AudioManager>();

            // Interaction
            var interaction = new GameObject("Interaction");
            interaction.AddComponent<InteractionManager>();

            // UI
            var ui = new GameObject("UI");
            ui.AddComponent<UIOverlay>();
            ui.AddComponent<TimelineController>();

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            Debug.Log("[Editor] Main scene created with all systems");
        }

        [MenuItem("ClaudeCode3D/Play")]
        public static void Play()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.isPlaying = true;
        }
    }
}
#endif

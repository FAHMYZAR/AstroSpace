using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace AstroSpace
{
    internal static class AstroSceneSetup
    {
        private const string Root = "Assets/AstroSpace/";
        private const string ScenePath = Root + "Scenes/AstroSpace.unity";

        [MenuItem("Astro Space/Prepare Main Scene")]
        public static void Configure()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var controller = Object.FindAnyObjectByType<AstroController>();
            if (!controller) throw new System.InvalidOperationException("AstroController is missing from the main scene.");
            if (!controller.Orientation) controller.Orientation = controller.gameObject.AddComponent<OrientationCamera>();
            if (!controller.UI) throw new System.InvalidOperationException("AstroUI is missing from the main scene.");
            var ui = controller.UI;
            var document = ui.GetComponent<UIDocument>();
            if (!document) document = ui.gameObject.AddComponent<UIDocument>();
            document.enabled = false;
            document.panelSettings = GetPanelSettings();
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Root + "UI/AstroUI.uxml");
            if (!document.visualTreeAsset) throw new System.InvalidOperationException("AstroUI.uxml did not import.");
            ui.Document = document;
            document.enabled = true;
            SetupRendering();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save " + ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Astro Space scene configured: " + ScenePath);
        }

        private static PanelSettings GetPanelSettings()
        {
            const string path = Root + "UI/AstroPanel.asset";
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings) return settings;
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            AssetDatabase.CreateAsset(settings, path);
            return settings;
        }

        private static void SetupRendering()
        {
            const string folder = Root + "Settings";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Settings");
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(folder + "/AstroURP.asset");
            if (!pipeline)
            {
                var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, folder + "/AstroRenderer.asset");
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, folder + "/AstroURP.asset");
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }
    }
}

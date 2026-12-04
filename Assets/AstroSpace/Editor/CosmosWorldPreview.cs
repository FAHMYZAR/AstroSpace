using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AstroSpace
{
    internal static class CosmosWorldPreview
    {
        private const string ScenePath = "Assets/AstroSpace/Scenes/AstroSpace.unity";
        private const string RootFolder = "Assets/AstroSpace/SceneAssets";
        private const string Menu = "Astro Space/Scene 3D/Simpan Objek ke Scene";

        private static void PersistAsset(Object asset, List<string> paths)
        {
            if (!asset || AssetDatabase.Contains(asset)) return;
            var extension = asset is Material ? ".mat" : ".asset";
            var name = string.IsNullOrWhiteSpace(asset.name) ? "Cosmos Material" : asset.name.Replace('/', '_');
            var path = AssetDatabase.GenerateUniqueAssetPath(RootFolder + "/" + name + extension);
            AssetDatabase.CreateAsset(asset, path);
            paths.Add(path);
        }

        [MenuItem(Menu, true)]
        private static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode
            && SceneManager.GetActiveScene().path == ScenePath && PrefabStageUtility.GetCurrentPrefabStage() == null;

        [MenuItem(Menu)]
        internal static void BuildScene()
        {
            if (!CanRun()) return;
            var scene = SceneManager.GetActiveScene();
            CosmosWorld world = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out AstroController controller) && controller.World)
                { world = controller.World; break; }
            if (!world) throw new System.InvalidOperationException("CosmosWorld tidak ditemukan di scene utama.");

            if (world.HasBakedScene)
            {
                var paths = new List<string>();
                if (world.UpgradeEditorRoom(asset => PersistAsset(asset, paths)))
                {
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Scene tidak dapat disimpan.");
                    Debug.Log("Astro Space: saved cube room with ceiling portal.", world);
                }
            }
            else
            {
                if (!AssetDatabase.IsValidFolder(RootFolder))
                    AssetDatabase.CreateFolder("Assets/AstroSpace", "SceneAssets");
                var paths = new List<string>();
                try
                {
                    world.BuildEditorScene(() =>
                    {
                        world.PersistGeneratedRoomAssets(asset => PersistAsset(asset, paths));
                        AssetDatabase.SaveAssets();
                    });
                    EditorUtility.SetDirty(world);
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Scene tidak dapat disimpan.");
                }
                catch
                {
                    world.RollbackEditorBake();
                    foreach (var path in paths) AssetDatabase.DeleteAsset(path);
                    throw;
                }
                Debug.Log($"Astro Space: saved {world.Bodies.Count} catalog objects and cube room to {scene.path}.", world);
            }

            var focus = world.FrameTarget;
            if (!focus) return;
            Selection.activeGameObject = focus.gameObject;
            if (Application.isBatchMode) return;
            var view = SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
            view.in2DMode = false;
            view.LookAt(focus.position, Quaternion.Euler(70, 0, 0), 50, true);
            view.Focus();
            SceneView.RepaintAll();
        }
    }
}

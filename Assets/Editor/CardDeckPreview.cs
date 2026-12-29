using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CatCard.EditorTools
{
    internal static class CardDeckPreview
    {
        internal const string Path = "Assets/Prefabs/Cards/Deck.prefab";

        [MenuItem("CatCard/Open Card Deck")]
        private static void Open()
        {
            var stage = PrefabStageUtility.OpenPrefab(Path);
            EditorApplication.delayCall += () =>
            {
                if (!stage || PrefabStageUtility.GetCurrentPrefabStage() != stage) return;
                var view = SceneView.lastActiveSceneView;
                if (!view) view = EditorWindow.GetWindow<SceneView>();
                var root = stage.prefabContentsRoot.transform;
                var bounds = new Bounds(root.position, Vector3.zero);
                foreach (var part in root.GetComponentsInChildren<MeshRenderer>())
                    if (part.enabled) bounds.Encapsulate(part.bounds);
                // Face the printed side. Fit the four rows even in a narrow Scene tab.
                float aspect = Mathf.Max(.1f, view.camera.aspect);
                float height = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect);
                float size = height * Mathf.Sqrt(1 + aspect * aspect) * 1.06f;
                view.LookAt(bounds.center, Quaternion.identity, size, true, true);
            };
        }
    }
}

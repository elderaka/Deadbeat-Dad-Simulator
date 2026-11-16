using System;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

internal static class KampungSceneryCheck
{
    [MenuItem("Bapak Simulator/Art/Validate Rural Kampung")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        foreach (var scenePath in new[] { "Assets/Scenes/prototype-title.unity", "Assets/Scenes/kampung-foothill-blockout.unity" })
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            var scenery = scene.GetRootGameObjects().Single(g => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(g) == KampungScenerySetup.PrefabPath);
            Require(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(scenery) == KampungScenerySetup.PrefabPath, "Both scenes must use the shared rural prefab.");
            int vertices = 0;
            foreach (var filter in scenery.GetComponentsInChildren<MeshFilter>())
            {
                Require(filter.sharedMesh != null && filter.sharedMesh.vertexCount > 0, $"Missing mesh: {filter.name}");
                vertices += filter.sharedMesh.vertexCount;
                Require(filter.GetComponent<Renderer>().sharedMaterials.All(m => m != null && m.shader != null && m.shader.isSupported && m.name != "Default-Material"), $"Invalid material: {filter.name}");
            }
            var terrain = scenery.GetComponentInChildren<MeshCollider>();
            Require(terrain != null && terrain.sharedMesh != null, "Surrounding farmland requires matching collision.");
            Debug.Log($"RURAL CHECK: {scenePath} shares the prefab, {vertices} vertices, valid authored materials and farmland collision.");
        }
        var surface = UnityEngine.Object.FindAnyObjectByType<NavMeshSurface>();
        Require(surface != null && surface.navMeshData != null, "Existing village navigation is missing.");
        surface.AddData();
        Require(NavMesh.SamplePosition(new Vector3(0, 0, -31), out var origin, 3, NavMesh.AllAreas), "Central lane is outside navigation.");
        var destinations = new[] { new Vector3(-22, 0, -35), new Vector3(8, 0, -29), new Vector3(65, 0, -27), new Vector3(31, 0, -40), new Vector3(15, 0, -10), new Vector3(0, 0, -9) };
        foreach (var target in destinations)
        {
            Require(NavMesh.SamplePosition(target, out var destination, 3, NavMesh.AllAreas), $"Landmark lacks navigation at {target}.");
            var path = new NavMeshPath();
            Require(NavMesh.CalculatePath(origin.position, destination.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete, $"Incomplete village route at {target}.");
        }
        Debug.Log("RURAL CHECK PASSED: school, warung, factory, pond, neighborhood and home-approach routes remain connected.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

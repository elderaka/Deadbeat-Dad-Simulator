using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

internal static class KampungSurvey
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/kampung-foothill-blockout.unity");
        foreach (var go in scene.GetRootGameObjects())
        {
            Debug.Log($"ROOT {go.name} @ {go.transform.position}");
            if (go.name.Contains("graybox") || go.name.Contains("Neighborhood") || go.name.Contains("Pond"))
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (t == go.transform || !t.TryGetComponent<Renderer>(out var r)) continue;
                    Debug.Log($"MAP {t.name} | {t.parent.name} | {r.bounds.min:F2} : {r.bounds.max:F2} | {r.sharedMaterial?.name}");
                }
        }
        Capture("before-overview", new Vector3(22, 54, -82), new Vector3(16, 0, -17), 58);
        Capture("before-lane", new Vector3(0, 1.62f, -30), new Vector3(22, 1.85f, -23), 70);
    }

    internal static void Capture(string name, Vector3 from, Vector3 lookAt, float fov)
    {
        Directory.CreateDirectory("Logs/kampung-rural");
        var go = new GameObject("Temporary screenshot camera");
        var camera = go.AddComponent<Camera>();
        camera.enabled = false;
        camera.fieldOfView = fov;
        camera.farClipPlane = 1300f;
        camera.transform.position = from;
        camera.transform.LookAt(lookAt);
        camera.clearFlags = CameraClearFlags.Skybox;
        var target = new RenderTexture(1440, 810, 24, RenderTextureFormat.ARGB32);
        var previous = RenderTexture.active;
        camera.targetTexture = target;
        for (int i = 0; i < 3; i++)
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        RenderTexture.active = target;
        var texture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        texture.Apply();
        File.WriteAllBytes($"Logs/kampung-rural/{name}.png", texture.EncodeToPNG());
        RenderTexture.active = previous;
        camera.targetTexture = null;
        Object.DestroyImmediate(texture);
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(go);
    }
}

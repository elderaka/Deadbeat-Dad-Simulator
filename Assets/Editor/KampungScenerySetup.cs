using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class KampungScenerySetup
{
    internal const string DirectoryPath = "Assets/Housing/Foothill/Rural";
    internal const string PrefabPath = DirectoryPath + "/rural-kampung.prefab";
    private const string Gameplay = "Assets/Scenes/kampung-foothill-blockout.unity";
    private const string Title = "Assets/Scenes/prototype-title.unity";
    private static readonly string[] Buildings = { "School massing", "Warung massing", "Pond hut", "Musholla", "Toko Kelontong", "Warnet", "Bengkel", "Rumah Warga A", "Rumah Warga B", "Rumah Warga C", "Textile mill", "Loading bay" };
    private static readonly HashSet<string> Roads = new() { "Kontrakan approach", "Village lane", "Village lane east", "Factory approach", "Factory forecourt", "Approach to pond", "School forecourt", "Jalan lingkungan", "Jalan putar timur", "Jalur depan pertokoan", "Gang rumah warga", "Jalur teras warga", "Lapangan warga", "Pond bank" };
    private static Material soil, grass, road, path, water, rice, riceLight, roof, timber, cream, teal, brick, dark, metal;

    [MenuItem("Bapak Simulator/Art/Recreate Rural Kampung")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Leave Play Mode before authoring Kampung scenery.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(DirectoryPath);
        AssetDatabase.Refresh();
        soil = Paint("damp-earth", "796B50", 0, true);
        grass = Paint("field-grass", "77834D", 0, true);
        road = Paint("village-asphalt", "68675E", 0, true);
        path = Paint("worn-concrete", "B4AD8D", 0, true);
        water = Paint("irrigation-water", "607D69", .72f);
        rice = Paint("rice-green", "6B873A");
        riceLight = Paint("rice-sunlit", "9EAA4E");
        roof = Paint("clay-tiles", "A65B40", 0, true);
        timber = Paint("weathered-timber", "69543A", 0, true);
        cream = Paint("limewash", "D9CCAB", 0, true);
        teal = Paint("painted-teal", "53847A");
        brick = Paint("brick-red", "A9694D", 0, true);
        dark = Paint("shaded-interior", "303E38");
        metal = Paint("aged-zinc", "869087", .2f);
        var bark = Paint("palm-bark", "76674D");
        var leaves = Paint("deep-leaves", "335C39");
        var litLeaves = Paint("fresh-leaves", "668A45");
        var dryLeaves = Paint("dry-leaves", "A3935E");
        EditorSceneManager.OpenScene(Gameplay);
        RemovePrevious();
        var existing = Renderers();
        var root = new GameObject("Rural Kampung scenery");
        var ground = new KampungMesh();
        foreach (var r in existing)
        {
            var b = r.bounds;
            if (r.name.StartsWith("Ground ") || r.name == "Factory ground")
                ground.Ground(grass, b.min.x, b.min.z, b.max.x, b.max.z, b.max.y + .006f);
            if (Roads.Contains(r.name))
            {
                bool narrow = r.name.StartsWith("Jalur") || r.name.StartsWith("Gang") || r.name == "School forecourt";
                ground.Ground(narrow ? path : road, b.min.x, b.min.z, b.max.x, b.max.z, b.max.y + .012f);
            }
        }
        ground.SaveUnder(root.transform, DirectoryPath, "Village ground and lanes");
        var skirt = new KampungMesh();
        Skirt(skirt, -145, -126, 152, -56);
        Skirt(skirt, -145, -56, -38, 20);
        Skirt(skirt, 52, -56, 78, -44);
        Skirt(skirt, 52, -12, 78, 20);
        Skirt(skirt, 78, -56, 152, 20);
        Skirt(skirt, -145, 20, 152, 116);
        skirt.SaveUnder(root.transform, DirectoryPath, "Surrounding farmland");
        var farmland = root.transform.Find("Surrounding farmland");
        farmland.gameObject.AddComponent<MeshCollider>().sharedMesh = farmland.GetComponent<MeshFilter>().sharedMesh;
        var fields = new KampungMesh();
        Paddy(fields, 6, -21, 32, -16.6f, .035f);
        Paddy(fields, 11, -26.5f, 31, -21.5f, .005f);
        Paddy(fields, -34, -26.6f, -18, -20, -.085f);
        Paddy(fields, -17.5f, -26.6f, -7.2f, -20, -.085f);
        Paddy(fields, -32, -19.4f, -12, -15.4f, -.085f);
        Paddy(fields, 4, -48, 18, -42, -.085f);
        Paddy(fields, -65, -50, -41, -39, -.10f);
        Paddy(fields, -65, -37, -41, -27, -.10f);
        Paddy(fields, 51, 4, 78, 16, -.10f);
        fields.SaveUnder(root.transform, DirectoryPath, "Irrigated rice paddies");
        var architecture = existing.Where(r => Buildings.Contains(r.name)).ToDictionary(r => r.name);
        if (architecture.Count != Buildings.Length) throw new InvalidOperationException("Rural authoring expects the twelve existing village building masses.");
        KampungBuildings.Build(root.transform, DirectoryPath, architecture, roof, timber, cream, teal, brick, dark, metal);
        KampungVegetation.Build(root.transform, DirectoryPath, bark, leaves, litLeaves, dryLeaves);
        Details(root.transform);
        var mountain = new KampungMesh();
        Mountain(mountain, new Vector3(18, -4, 144), 91, 64, 62, Paint("distant-forest", "506B66"));
        Mountain(mountain, new Vector3(116, -4, 80), 65, 62, 38, Paint("eastern-ridge", "647A68"));
        Mountain(mountain, new Vector3(-98, -4, 71), 66, 58, 31, Paint("western-ridge", "6E806A"));
        mountain.SaveUnder(root.transform, DirectoryPath, "Foothill horizon");
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        PrefabUtility.InstantiatePrefab(prefab);
        ApplyScene();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        EditorSceneManager.OpenScene(Title);
        RemovePrevious();
        PrefabUtility.InstantiatePrefab(prefab);
        ApplyScene();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Gameplay);
        KampungSceneryCheck.Run();
        KampungSurvey.Capture("after-overview", new Vector3(22, 54, -82), new Vector3(16, 0, -17), 58);
        KampungSurvey.Capture("after-lane", new Vector3(0, 1.62f, -30), new Vector3(22, 1.85f, -23), 70);
        KampungSurvey.Capture("after-paddy", new Vector3(-5, 1.65f, -28), new Vector3(-22, 2, -19), 70);
        KampungSurvey.Capture("after-shops", new Vector3(13, 1.65f, -17), new Vector3(23, 2.2f, -5), 70);
        Debug.Log("RURAL KAMPUNG: authored shared scenery in gameplay and title scenes; existing gameplay colliders and navigation retained.");
    }

    private static Renderer[] Renderers() => EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToArray();
    private static void RemovePrevious()
    {
        foreach (var go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            if (go.name == "Rural Kampung scenery" || PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == PrefabPath) Object.DestroyImmediate(go);
    }

    private static Material Paint(string name, string hex, float smooth = 0, bool textured = false)
    {
        string asset = $"{DirectoryPath}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(asset);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            AssetDatabase.CreateAsset(material, asset);
        }
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smooth);
        if (textured)
        {
            string texturePath = $"{DirectoryPath}/{name}.png";
            var texture = new Texture2D(128, 128, TextureFormat.RGB24, false);
            var pixels = new Color[128 * 128];
            var rng = new System.Random(413);
            for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                float noise = .83f + (float)rng.NextDouble() * .14f + Mathf.PerlinNoise(x * .11f, y * .11f) * .09f;
                if (name == "clay-tiles" && (y % 16 < 2 || (x + (y / 16 % 2) * 8) % 16 < 1)) noise *= .65f;
                pixels[y * 128 + x] = new Color(noise, noise, noise);
            }
            texture.SetPixels(pixels); texture.Apply();
            File.WriteAllBytes(texturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(texturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath));
        }
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ApplyScene()
    {
        foreach (var r in Renderers())
        {
            if (r.name.StartsWith("Ground ") || r.name == "Factory ground" || Roads.Contains(r.name) || r.name.StartsWith("Foothill ") && r.name != "Foothill horizon" || r.name == "Field upper" || r.name == "Field lower") r.enabled = false;
            if (Buildings.Contains(r.name)) r.sharedMaterial = r.name == "Textile mill" || r.name == "Loading bay" ? metal : r.name == "Warung massing" || r.name == "Pond hut" ? timber : r.name == "Rumah Warga B" ? teal : cream;
            if (r.TryGetComponent<TextMesh>(out var label))
            {
                if (r.name == "SEKOLAH") label.transform.position = new Vector3(-22, 2.43f, -37.80f);
                if (r.name == "WARUNG") { label.transform.position = new Vector3(8, 2.49f, -28.45f); label.characterSize = .105f; }
                if (r.name.EndsWith(" sign") && r.name != "Factory sign")
                {
                    label.characterSize = r.name.StartsWith("Rumah") ? .052f : .07f;
                    var position = label.transform.position;
                    position.z = r.name.StartsWith("Rumah") ? -1.7f : r.name.StartsWith("Bengkel") ? -8.80f : -8.60f;
                    position.y = r.name.StartsWith("Rumah") ? 2.51f : 2.57f;
                    label.transform.position = position;
                }
                string textMaterialPath = DirectoryPath + "/world-sign-text.mat";
                var textMaterial = AssetDatabase.LoadAssetAtPath<Material>(textMaterialPath);
                if (textMaterial == null)
                {
                    textMaterial = new Material(Shader.Find("Bapak/World Sign Text")) { mainTexture = r.sharedMaterial.mainTexture };
                    AssetDatabase.CreateAsset(textMaterial, textMaterialPath);
                }
                r.sharedMaterial = textMaterial;
            }
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 58;
        RenderSettings.fogEndDistance = 260;
        RenderSettings.fogColor = new Color(.66f, .74f, .72f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.55f, .59f, .52f);
        foreach (var light in EditorSceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)))
            if (light.name == "Sun")
            {
                light.transform.rotation = Quaternion.Euler(44, -38, 0);
                light.color = new Color(1, .92f, .78f); light.intensity = 1.2f;
                light.shadows = LightShadows.Soft; RenderSettings.sun = light;
            }
    }

    private static void Skirt(KampungMesh mesh, float x0, float z0, float x1, float z1)
    {
        const float cell = 6;
        for (float x = x0; x < x1; x += cell) for (float z = z0; z < z1; z += cell)
        {
            Vector3 P(float px, float pz) => new(px, -.14f - Mathf.PerlinNoise(px * .027f + 11, pz * .027f + 11) * .28f, pz);
            mesh.Quad(grass, P(x, z), P(x, Mathf.Min(z + cell, z1)), P(Mathf.Min(x + cell, x1), Mathf.Min(z + cell, z1)), P(Mathf.Min(x + cell, x1), z));
        }
    }

    private static void Paddy(KampungMesh m, float x0, float z0, float x1, float z1, float y)
    {
        m.Ground(water, x0, z0, x1, z1, y);
        m.Box(soil, new Vector3((x0 + x1) / 2, y + .06f, z0), new Vector3(x1-x0, .12f, .3f));
        m.Box(soil, new Vector3((x0 + x1) / 2, y + .06f, z1), new Vector3(x1-x0, .12f, .3f));
        m.Box(soil, new Vector3(x0, y + .06f, (z0+z1)/2), new Vector3(.3f, .12f, z1-z0));
        m.Box(soil, new Vector3(x1, y + .06f, (z0+z1)/2), new Vector3(.3f, .12f, z1-z0));
        for (float x = x0 + .45f; x < x1-.25f; x += .64f) for (float z = z0+.45f; z < z1-.25f; z += .64f)
            for (int leaf = 0; leaf < 4; leaf++)
            {
                float phase = x * 2.7f + z + leaf * 1.57f;
                var p = new Vector3(x, y, z);
                var outwards = new Vector3(Mathf.Cos(phase), 0, Mathf.Sin(phase));
                var side = Vector3.Cross(outwards, Vector3.up) * .035f;
                var tip = p + outwards * .16f + Vector3.up * (.38f + .12f * Mathf.Sin(phase));
                m.Face(leaf % 2 == 0 ? rice : riceLight, p-side, tip, p+side);
                m.Face(leaf % 2 == 0 ? rice : riceLight, p+side, tip, p-side);
            }
    }

    private static void Mountain(KampungMesh m, Vector3 origin, float rx, float rz, float height, Material mat)
    {
        const int sides = 27, rings = 7;
        Vector3 P(int ring, int side)
        {
            float t = (float)ring/rings;
            float angle = side * Mathf.PI * 2/sides;
            float ridge = 1 + .12f*Mathf.Sin(angle*5) + .06f*Mathf.Cos(angle*9);
            return origin + new Vector3(Mathf.Cos(angle)*rx*(1-t)*ridge, height*Mathf.Pow(t,1.4f) + Mathf.Sin(angle*6)*t*(1-t)*9, Mathf.Sin(angle)*rz*(1-t)*ridge);
        }
        for (int r = 0; r < rings; r++) for (int s = 0; s < sides; s++)
            if (r == rings-1) m.Face(mat,P(r,s),P(r+1,s),P(r,s+1));
            else m.Quad(mat,P(r,s),P(r+1,s),P(r+1,s+1),P(r,s+1));
    }

    private static void Details(Transform parent)
    {
        var m = new KampungMesh();
        // Paved drainage gutters and bamboo fences sit outside travel lanes.
        m.Ground(water, -28, -33.55f, 53, -33.12f, -.06f);
        for (float x = -28; x < 52; x += 2)
        {
            m.Box(path,new Vector3(x+1,-.03f,-33.62f),new Vector3(1.98f,.15f,.12f));
            if (x > 27 && x < 34 || x < -17 && x > -27) m.Ground(path,x,-34,x+2,-32.8f,.012f);
        }
        foreach (float z in new[] { -14.8f, -27.2f })
        {
            for(float x=-34;x<-8;x+=1.5f) m.Stem(timber,new Vector3(x,-.08f,z),new Vector3(x,.75f,z),.035f,.025f);
            m.Beam(timber,new Vector3(-34,.38f,z),new Vector3(-8,.38f,z),.045f,.045f);
            m.Beam(timber,new Vector3(-34,.68f,z),new Vector3(-8,.68f,z),.045f,.045f);
        }
        Vector3? previous = null;
        foreach(float x in new[]{-29f,-5f,20f,45f,70f})
        {
            var top = new Vector3(x,5.5f,-34.25f);
            m.Stem(metal,new Vector3(x,-.1f,-34.25f),top,.09f,.06f);
            m.Box(timber,top,new Vector3(.13f,.13f,1.5f));
            if(previous.HasValue) for(int wire=0;wire<3;wire++) for(int i=0;i<12;i++)
            {
                Vector3 P(float t) => Vector3.Lerp(previous.Value,top,t) + new Vector3(0,-Mathf.Sin(t*Mathf.PI)*.65f,(wire-1)*.52f);
                m.Beam(dark,P(i/12f),P((i+1)/12f),.016f,.016f);
            }
            previous=top;
        }
        // Timber boards bridge the existing pond bank; the opening stays unchanged.
        for (float x=24.5f;x<39.5f;x+=.3f) m.Box(timber,new Vector3(x+.14f,-.035f,-42),new Vector3(.27f,.05f,1.46f));
        m.Box(teal,new Vector3(8,2.49f,-28.35f),new Vector3(3.7f,.59f,.12f));
        m.Box(teal,new Vector3(-22,2.43f,-37.91f),new Vector3(4.1f,.8f,.14f));
        foreach (var pair in new[] { new Vector2(15,-8.35f),new Vector2(23,-8.35f),new Vector2(31,-8.35f),new Vector2(39.6f,-8.55f) })
            m.Box(teal,new Vector3(pair.x,2.57f,pair.y-.15f),new Vector3(4.1f,.52f,.1f));
        foreach (float x in new[]{16.2f,24.1f,32f}) m.Box(teal,new Vector3(x,2.51f,-1.60f),new Vector3(3.4f,.48f,.1f));
        m.SaveUnder(parent,DirectoryPath,"Village fences drains and utilities");
    }
}

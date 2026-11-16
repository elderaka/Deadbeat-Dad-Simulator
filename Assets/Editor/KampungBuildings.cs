using System.Collections.Generic;
using UnityEngine;

internal static class KampungBuildings
{
    internal static void Build(Transform root, string directory, IReadOnlyDictionary<string, Renderer> buildings,
        Material roof, Material timber, Material cream, Material teal, Material brick, Material dark, Material metal)
    {
        var mesh = new KampungMesh();
        foreach (var item in buildings)
        {
            var name = item.Key;
            var bounds = item.Value.bounds;
            bool school = name == "School massing";
            bool prayer = name == "Musholla";
            bool mill = name == "Textile mill" || name == "Loading bay";
            bool home = name.StartsWith("Rumah Warga");
            bool warung = name == "Warung massing";
            bool hut = name == "Pond hut";
            bool workshop = name == "Bengkel";
            if (!(school || prayer || mill || home || warung || hut || workshop ||
                  name == "Toko Kelontong" || name == "Warnet")) continue;

            item.Value.sharedMaterial = prayer || name == "Rumah Warga B" ? teal :
                hut || workshop ? timber : cream;
            float x0 = bounds.min.x, x1 = bounds.max.x, z0 = bounds.min.z, z1 = bounds.max.z;
            float top = bounds.max.y, middle = bounds.center.x;
            float face = school ? z1 + .055f : z0 - .055f;
            float width = bounds.size.x;

            // ponytail: facade decoration stays outside the existing collider and keeps all route geometry intact.
            mesh.Box(brick, new Vector3(middle, .24f, face), new Vector3(width, .48f, .09f));
            mesh.Box(cream, new Vector3(middle, top - .12f, face), new Vector3(width + .09f, .15f, .12f));
            foreach (float x in new[] { x0 + .1f, x1 - .1f })
                mesh.Box(prayer ? cream : timber, new Vector3(x, top * .5f, face), new Vector3(.13f, top, .13f));

            if (prayer)
            {
                Hip(mesh, roof, x0 - .45f, x1 + .45f, z0 - .45f, z1 + .45f, top, top + 1.25f, .8f);
                Hip(mesh, roof, middle - 1.1f, middle + 1.1f, bounds.center.z - .85f,
                    bounds.center.z + .85f, top + 1.2f, top + 2.15f, .07f);
                mesh.Stem(metal, new Vector3(middle, top + 2.15f, bounds.center.z),
                    new Vector3(middle, top + 2.65f, bounds.center.z), .07f, .015f);
                Door(mesh, timber, cream, middle, face, 1.25f, 2.05f);
                Window(mesh, dark, cream, x0 + 1.05f, face, .75f, 1.05f);
                Window(mesh, dark, cream, x1 - 1.05f, face, .75f, 1.05f);
            }
            else
            {
                Gable(mesh, mill ? metal : roof, mill ? metal : brick, timber,
                    x0 - .38f, x1 + .38f, z0 - .48f, z1 + .48f, top + .04f,
                    top + (mill ? 1.5f : school ? 1.65f : 1.18f), mill);
                if (mill)
                {
                    float opening = Mathf.Min(width - .8f, 4.2f);
                    mesh.Box(dark, new Vector3(middle, 1.3f, face), new Vector3(opening, 2.6f, .07f));
                    for (float x = middle - opening * .5f; x < middle + opening * .5f; x += .3f)
                        mesh.Box(metal, new Vector3(x, 1.3f, face - .055f), new Vector3(.06f, 2.6f, .05f));
                    if (width > 8)
                    {
                        Window(mesh, dark, metal, x0 + 2.1f, face, 2.1f, .8f, 3.35f);
                        Window(mesh, dark, metal, x1 - 2.1f, face, 2.1f, .8f, 3.35f);
                    }
                }
                else if (warung || workshop || name == "Toko Kelontong")
                {
                    float opening = width - .8f;
                    mesh.Box(dark, new Vector3(middle, 1.25f, face), new Vector3(opening, 1.65f, .08f));
                    if (!workshop)
                    {
                        mesh.Box(timber, new Vector3(middle, .72f, face - .13f), new Vector3(opening, .65f, .35f));
                        mesh.Box(cream, new Vector3(middle, 1.06f, face - .19f), new Vector3(opening + .12f, .09f, .5f));
                        for (int i = 0; i < 5; i++)
                            mesh.Box(i % 2 == 0 ? teal : brick, new Vector3(middle - opening * .36f + i * opening * .18f, 1.24f, face - .16f),
                                new Vector3(.23f, .28f + (i % 2) * .12f, .2f));
                    }
                    Awning(mesh, warung ? teal : metal, timber, x0 + .05f, x1 - .05f, face, 2.08f, .8f);
                }
                else
                {
                    Door(mesh, timber, cream, school ? middle : middle - width * .16f, face, school ? 1.45f : .88f, 2.02f);
                    if (school)
                    {
                        foreach (float offset in new[] { -3.9f, -2.25f, 2.25f, 3.9f })
                            Window(mesh, dark, teal, middle + offset, face, 1.05f, 1.15f);
                    }
                    else
                    {
                        Window(mesh, dark, teal, middle + width * .24f, face, Mathf.Min(1.2f, width * .25f), 1.05f);
                        if (home) Awning(mesh, roof, timber, middle - 1.4f, middle + 1.55f, face, 2.17f, .58f);
                    }
                }
            }

            if (school)
            {
                float flagX = x0 + 1.2f, flagZ = z1 + 2;
                mesh.Box(cream, new Vector3(flagX, .12f, flagZ), new Vector3(.6f, .24f, .6f));
                mesh.Stem(metal, new Vector3(flagX, .2f, flagZ), new Vector3(flagX, 4.25f, flagZ), .035f, .025f);
                mesh.Box(brick, new Vector3(flagX + .48f, 4.03f, flagZ), new Vector3(.92f, .29f, .025f));
                mesh.Box(cream, new Vector3(flagX + .48f, 3.74f, flagZ), new Vector3(.92f, .29f, .025f));
            }
            if (home || hut)
            {
                float sideX = x1 + .12f;
                mesh.Box(timber, new Vector3(sideX, .5f, bounds.center.z), new Vector3(.22f, .1f, 1.2f));
                foreach (float z in new[] { bounds.center.z - .43f, bounds.center.z + .43f })
                    mesh.Box(timber, new Vector3(sideX, .25f, z), new Vector3(.12f, .5f, .12f));
                mesh.Box(metal, new Vector3(x0 - .17f, .4f, z1 - .5f), new Vector3(.32f, .8f, .32f));
            }
        }
        mesh.SaveUnder(root, directory, "Village architecture");
    }

    private static void Gable(KampungMesh mesh, Material tile, Material ridge, Material wood,
        float x0, float x1, float z0, float z1, float eave, float peak, bool corrugated)
    {
        float center = (z0 + z1) * .5f;
        mesh.Quad(tile, new Vector3(x0, eave, z0), new Vector3(x0, peak, center), new Vector3(x1, peak, center), new Vector3(x1, eave, z0));
        mesh.Quad(tile, new Vector3(x0, peak, center), new Vector3(x0, eave, z1), new Vector3(x1, eave, z1), new Vector3(x1, peak, center));
        mesh.Face(wood, new Vector3(x0, eave, z0), new Vector3(x0, eave, z1), new Vector3(x0, peak, center));
        mesh.Face(wood, new Vector3(x1, eave, z1), new Vector3(x1, eave, z0), new Vector3(x1, peak, center));
        mesh.Box(wood, new Vector3((x0 + x1) * .5f, eave - .045f, center), new Vector3(x1 - x0, .09f, z1 - z0));
        mesh.Beam(ridge, new Vector3(x0 - .05f, peak + .045f, center), new Vector3(x1 + .05f, peak + .045f, center), .16f, .16f);
        foreach (float z in new[] { z0, z1 })
            mesh.Box(wood, new Vector3((x0 + x1) * .5f, eave - .035f, z), new Vector3(x1 - x0, .18f, .11f));
        for (float x = x0 + .12f; x < x1; x += corrugated ? .32f : .31f)
        {
            float end = corrugated ? center : Mathf.Lerp(z0, center, .3f);
            float endY = corrugated ? peak : Mathf.Lerp(eave, peak, .3f);
            mesh.Beam(ridge, new Vector3(x, eave + .025f, z0), new Vector3(x, endY + .025f, end), .035f, .045f);
            mesh.Beam(ridge, new Vector3(x, eave + .025f, z1), new Vector3(x, endY + .025f, z1 - (end - z0)), .035f, .045f);
        }
        if (!corrugated)
            for (int row = 1; row <= 4; row++)
            {
                float t = row / 5f;
                foreach (float z in new[] { Mathf.Lerp(z0, center, t), Mathf.Lerp(z1, center, t) })
                    mesh.Beam(ridge, new Vector3(x0, Mathf.Lerp(eave, peak, t) + .018f, z),
                        new Vector3(x1, Mathf.Lerp(eave, peak, t) + .018f, z), .027f, .035f);
            }
    }

    private static void Hip(KampungMesh mesh, Material tile, float x0, float x1, float z0, float z1, float eave, float peak, float cap)
    {
        float x = (x0 + x1) * .5f, z = (z0 + z1) * .5f;
        var a = new Vector3(x0, eave, z0); var b = new Vector3(x0, eave, z1);
        var c = new Vector3(x1, eave, z1); var d = new Vector3(x1, eave, z0);
        var e = new Vector3(x - cap, peak, z - cap); var f = new Vector3(x - cap, peak, z + cap);
        var g = new Vector3(x + cap, peak, z + cap); var h = new Vector3(x + cap, peak, z - cap);
        mesh.Quad(tile, a, e, h, d); mesh.Quad(tile, b, c, g, f);
        mesh.Quad(tile, a, b, f, e); mesh.Quad(tile, d, h, g, c); mesh.Quad(tile, e, f, g, h);
        mesh.Box(tile, new Vector3(x, eave - .04f, z), new Vector3(x1 - x0, .08f, z1 - z0));
        mesh.Beam(tile, a, e, .09f, .09f); mesh.Beam(tile, b, f, .09f, .09f);
        mesh.Beam(tile, c, g, .09f, .09f); mesh.Beam(tile, d, h, .09f, .09f);
    }

    private static void Door(KampungMesh mesh, Material panel, Material frame, float x, float z, float width, float height)
    {
        mesh.Box(frame, new Vector3(x, height * .5f, z), new Vector3(width + .16f, height + .1f, .15f));
        mesh.Box(panel, new Vector3(x, height * .5f, z), new Vector3(width, height, .19f));
        mesh.Box(frame, new Vector3(x + width * .3f, .95f, z), new Vector3(.045f, .15f, .24f));
    }

    private static void Window(KampungMesh mesh, Material glass, Material frame, float x, float z, float width, float height, float y = 1.45f)
    {
        mesh.Box(frame, new Vector3(x, y, z), new Vector3(width + .16f, height + .15f, .16f));
        mesh.Box(glass, new Vector3(x, y, z), new Vector3(width, height, .2f));
        mesh.Box(frame, new Vector3(x, y, z), new Vector3(.055f, height, .24f));
        mesh.Box(frame, new Vector3(x, y, z), new Vector3(width, .055f, .24f));
    }

    private static void Awning(KampungMesh mesh, Material cover, Material wood, float x0, float x1, float z, float height, float depth)
    {
        mesh.Box(cover, new Vector3((x0 + x1) * .5f, height, z - depth * .5f),
            new Vector3(x1 - x0, .09f, depth), Quaternion.Euler(-8, 0, 0));
        mesh.Box(wood, new Vector3((x0 + x1) * .5f, height - .1f, z - depth), new Vector3(x1 - x0, .14f, .09f));
        foreach (float x in new[] { x0 + .12f, x1 - .12f })
            mesh.Beam(wood, new Vector3(x, height - .55f, z), new Vector3(x, height - .12f, z - depth), .07f, .07f);
    }
}

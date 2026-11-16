using System;
using UnityEngine;

// Editor-authored scenery: positions are composition data, never gameplay identifiers.
internal static class KampungVegetation
{
    internal static void Build(Transform root, string directory, Material bark, Material darkLeaves,
        Material lightLeaves, Material dryLeaves)
    {
        if (root == null || string.IsNullOrWhiteSpace(directory) || bark == null ||
            darkLeaves == null || lightLeaves == null || dryLeaves == null)
            throw new ArgumentException("KampungVegetation.Build requires root, asset directory and all four materials.");

        var random = new System.Random(29117);
        var palms = new KampungMesh();
        var bananas = new KampungMesh();
        var grove = new KampungMesh();
        var bamboo = new KampungMesh();
        var palmSites = new[] {
            new Vector2(-30, -33), new Vector2(-31, -44), new Vector2(-9, -25),
            new Vector2(3, -17), new Vector2(34, -16), new Vector2(47, -10),
            new Vector2(48, -40), new Vector2(20, -49), new Vector2(57, -22), new Vector2(41, 6)
        };
        foreach (var site in palmSites)
            Palm(palms, At(site), Range(random, 7.8f, 11.5f), random, bark, darkLeaves, lightLeaves, dryLeaves);

        var bananaSites = new[] {
            new Vector2(-12, -9), new Vector2(-15, -8), new Vector2(-25, -14),
            new Vector2(-34, -30), new Vector2(10, -20), new Vector2(19, -3),
            new Vector2(35, 2.5f), new Vector2(44, -6), new Vector2(49, -9),
            new Vector2(41, -47), new Vector2(43, -49), new Vector2(20, -42), new Vector2(-10, -47)
        };
        foreach (var site in bananaSites)
        {
            Banana(bananas, At(site), Range(random, 2.6f, 3.8f), random, bark, darkLeaves, lightLeaves, dryLeaves);
            Banana(bananas, At(site) + new Vector3(.7f, 0, .45f), Range(random, 1.4f, 2.1f),
                random, bark, darkLeaves, lightLeaves, dryLeaves);
        }

        // ponytail: hand-placed village plants plus seeded boundary groves; no scattering system needed.
        for (int i = 0; i < 44; i++)
        {
            var position = new Vector3(Range(random, -85, 100), -.15f, Range(random, 24, 75));
            Tree(grove, position, Range(random, 7, 13), random, bark, darkLeaves, lightLeaves);
            if (i % 7 == 0)
                Palm(palms, position + Vector3.right * 4, Range(random, 10, 15), random,
                    bark, darkLeaves, lightLeaves, dryLeaves);
        }
        for (int i = 0; i < 18; i++)
        {
            float x = i % 2 == 0 ? Range(random, -61, -42) : Range(random, 81, 100);
            var position = new Vector3(x, -.15f, Range(random, -57, 19));
            Tree(grove, position, Range(random, 7, 11), random, bark, darkLeaves, lightLeaves);
            if (i % 3 == 0)
                Bamboo(bamboo, position + Vector3.forward * 4, random, bark, darkLeaves, lightLeaves);
        }
        Bamboo(bamboo, new Vector3(-42, -.15f, -18), random, bark, darkLeaves, lightLeaves);
        Bamboo(bamboo, new Vector3(80, -.15f, -37), random, bark, darkLeaves, lightLeaves);
        palms.SaveUnder(root, directory, "Coconut Palms");
        bananas.SaveUnder(root, directory, "Banana Gardens");
        grove.SaveUnder(root, directory, "Boundary Tree Groves");
        bamboo.SaveUnder(root, directory, "Bamboo Thickets");
    }

    private static Vector3 At(Vector2 position) => new Vector3(position.x, -.15f, position.y);
    private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    private static Vector3 Direction(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

    private static void Palm(KampungMesh mesh, Vector3 origin, float height, System.Random random,
        Material bark, Material dark, Material light, Material dry)
    {
        var lean = Direction(Range(random, 0, Mathf.PI * 2)) * Range(random, .6f, 1.5f);
        Vector3 Trunk(float t) => origin + Vector3.up * (height * t) + lean * (t * t);
        for (int i = 0; i < 12; i++)
        {
            float t = i / 12f;
            mesh.Stem(bark, Trunk(t), Trunk((i + 1) / 12f), Mathf.Lerp(.25f, .12f, t),
                Mathf.Lerp(.25f, .12f, (i + 1) / 12f), 7);
            if (i > 1)
                mesh.Stem(dry, Trunk(t), Trunk(t + .009f), Mathf.Lerp(.26f, .13f, t),
                    Mathf.Lerp(.26f, .13f, t), 7);
        }
        var crown = Trunk(1);
        for (int i = 0; i < 11; i++)
        {
            var direction = Direction(i * Mathf.PI * 2 / 11 + Range(random, -.1f, .1f));
            var across = Vector3.Cross(Vector3.up, direction);
            float length = Range(random, 3.1f, 4.4f);
            float lift = i % 3 == 0 ? 2.1f : 1.1f;
            Vector3 Spine(float t) => crown + direction * (length * t) + Vector3.up * (lift * Mathf.Sin(t * Mathf.PI) - t * t * .85f);
            for (int segment = 0; segment < 5; segment++)
                mesh.Stem(light, Spine(segment / 5f), Spine((segment + 1) / 5f), .035f, .022f, 4);
            for (int leaflet = 1; leaflet < 11; leaflet++)
            {
                float t = leaflet / 11f;
                float span = Mathf.Sin(t * Mathf.PI) * .85f + .12f;
                var start = Spine(t);
                foreach (int side in new[] { -1, 1 })
                {
                    var tip = start + across * (span * side) + direction * .42f - Vector3.up * (.2f + t * .25f);
                    DoubleTriangle(mesh, (i + leaflet) % 4 == 0 ? light : dark,
                        start - direction * .08f, tip, start + direction * .13f);
                }
            }
        }
        for (int i = 0; i < 4; i++)
            Crown(mesh, bark, crown + Direction(i * 1.7f) * .23f - Vector3.up * .2f, new Vector3(.17f, .22f, .17f));
        for (int i = 0; i < 3; i++)
        {
            var direction = Direction(i * 2.1f);
            BroadLeaf(mesh, dry, crown, direction, 1.7f, .15f, -.9f);
        }
    }

    private static void Banana(KampungMesh mesh, Vector3 origin, float height, System.Random random,
        Material bark, Material dark, Material light, Material dry)
    {
        var top = origin + Vector3.up * height;
        mesh.Stem(light, origin, top, .16f, .07f, 7);
        mesh.Stem(dry, origin, origin + Vector3.up * (height * .6f), .17f, .1f, 7);
        for (int i = 0; i < 8; i++)
        {
            var direction = Direction(i * 2.4f + Range(random, -.2f, .2f));
            var start = top - Vector3.up * (i % 3 * .2f);
            float length = Range(random, 1.8f, 2.8f) * height / 3.3f;
            BroadLeaf(mesh, i % 3 == 0 ? light : dark, start, direction, length, length * .19f, .8f);
        }
        BroadLeaf(mesh, light, top - Vector3.up * .2f, Direction(.7f), height * .34f, .14f, 1.1f);
        BroadLeaf(mesh, dry, top - Vector3.up * .7f, Direction(3), height * .55f, .18f, -.6f);
        if (height < 3.2f) return;
        var bunch = top + new Vector3(.35f, -.75f, .1f);
        mesh.Stem(bark, top, bunch, .035f, .035f, 5);
        for (int tier = 0; tier < 3; tier++)
            for (int fruit = 0; fruit < 5; fruit++)
            {
                var offset = Direction(fruit * Mathf.PI * 2 / 5) * .13f;
                mesh.Stem(light, bunch + offset - Vector3.up * (.12f * tier),
                    bunch + offset * 1.6f - Vector3.up * (.12f * tier + .15f), .045f, .025f, 4);
            }
    }

    private static void BroadLeaf(KampungMesh mesh, Material material, Vector3 start,
        Vector3 direction, float length, float width, float lift)
    {
        var across = Vector3.Cross(Vector3.up, direction);
        Vector3 Spine(float t) => start + direction * (length * t) + Vector3.up * (lift * Mathf.Sin(t * Mathf.PI * .85f) - t * t * .5f);
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f, b = (i + 1) / 7f;
            float wa = Mathf.Sin(a * Mathf.PI) * width, wb = Mathf.Sin(b * Mathf.PI) * width;
            foreach (int side in new[] { -1, 1 })
            {
                var pa = Spine(a) + across * (wa * side) - Vector3.up * (wa * .22f);
                var pb = Spine(b) + across * (wb * side) - Vector3.up * (wb * .22f);
                // Slight gaps at the edge suggest the wind-split sides of mature banana leaves.
                var edge = Vector3.Lerp(pa, pb, .94f);
                DoubleQuad(mesh, material, Spine(a), pa, edge, Spine(b));
            }
        }
    }

    private static void Tree(KampungMesh mesh, Vector3 origin, float height, System.Random random,
        Material bark, Material dark, Material light)
    {
        var fork = origin + Vector3.up * (height * .45f);
        mesh.Stem(bark, origin, fork, height * .045f, height * .022f, 7);
        for (int branch = 0; branch < 6; branch++)
        {
            var direction = Direction(branch * 2.4f + Range(random, -.25f, .25f));
            float spread = Range(random, .13f, .25f) * height;
            var tip = fork + direction * spread + Vector3.up * Range(random, height * .16f, height * .32f);
            mesh.Stem(bark, fork - Vector3.up * .5f, tip, height * .016f, .06f, 5);
            Crown(mesh, branch % 3 == 0 ? light : dark, tip,
                new Vector3(height * .24f, height * .16f, height * .21f));
        }
        Crown(mesh, light, origin + Vector3.up * (height * .86f),
            new Vector3(height * .23f, height * .18f, height * .21f));
    }

    private static void Crown(KampungMesh mesh, Material material, Vector3 center, Vector3 scale)
    {
        Vector3 Point(int ring, int side)
        {
            float elevation = -Mathf.PI * .5f + ring * Mathf.PI / 4;
            float angle = side * Mathf.PI / 4 + (ring % 2) * .16f;
            return center + Vector3.Scale(scale, new Vector3(Mathf.Cos(elevation) * Mathf.Cos(angle),
                Mathf.Sin(elevation), Mathf.Cos(elevation) * Mathf.Sin(angle)));
        }
        for (int ring = 0; ring < 4; ring++)
            for (int side = 0; side < 8; side++)
                mesh.Quad(material, Point(ring, side), Point(ring + 1, side),
                    Point(ring + 1, side + 1), Point(ring, side + 1));
    }

    private static void Bamboo(KampungMesh mesh, Vector3 origin, System.Random random,
        Material bark, Material dark, Material light)
    {
        for (int culm = 0; culm < 9; culm++)
        {
            var direction = Direction(culm * 2.4f);
            var foot = origin + direction * Range(random, .15f, 1.2f);
            float height = Range(random, 5, 8);
            var lean = direction * Range(random, .4f, 1.3f);
            Vector3 Point(float t) => foot + Vector3.up * (height * t) + lean * (t * t);
            for (int node = 0; node < 9; node++)
            {
                float t = node / 9f;
                mesh.Stem(light, Point(t), Point((node + 1) / 9f), .065f, .055f, 5);
                mesh.Stem(bark, Point(t), Point(t + .009f), .073f, .073f, 5);
                if (node < 4) continue;
                var twig = Direction(node * 2.4f + culm);
                var end = Point(t) + twig * 1.15f + Vector3.up * .25f;
                mesh.Stem(dark, Point(t), end, .02f, .009f, 4);
                for (int leaf = 0; leaf < 5; leaf++)
                {
                    var start = Vector3.Lerp(Point(t), end, (leaf + 1) / 5f);
                    var side = Direction(node + leaf * 2.2f);
                    var across = Vector3.Cross(Vector3.up, side) * .065f;
                    var middle = start + side * .27f;
                    DoubleQuad(mesh, leaf % 3 == 0 ? light : dark, start, middle + across,
                        start + side * .65f - Vector3.up * .12f, middle - across);
                }
            }
        }
    }

    private static void DoubleTriangle(KampungMesh mesh, Material material, Vector3 a, Vector3 b, Vector3 c)
    {
        mesh.Face(material, a, b, c);
        mesh.Face(material, c, b, a);
    }

    private static void DoubleQuad(KampungMesh mesh, Material material, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        mesh.Quad(material, a, b, c, d);
        mesh.Quad(material, d, c, b, a);
    }
}

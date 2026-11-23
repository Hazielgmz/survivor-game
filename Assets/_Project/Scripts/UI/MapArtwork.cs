using UnityEngine;

internal static class MapArtwork
{
    internal static Texture2D Radar()
    {
        const int size = 160;
        var pixels = new Color32[size * size];
        var background = new Color32(28, 31, 49, 255);
        var lines = new Color32(48, 51, 75, 255);
        var edge = new Color32(98, 65, 91, 255);
        float center = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var offset = new Vector2(x - center, y - center);
            float distanceToCenter = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
            Color32 color = background;
            if (Mathf.Abs(distanceToCenter - 24f) < 0.65f || Mathf.Abs(distanceToCenter - 50f) < 0.65f ||
                Mathf.Abs(offset.x) < 0.6f || Mathf.Abs(offset.y) < 0.6f) color = lines;
            if (distanceToCenter > center - 2f) color = edge;
            pixels[y * size + x] = color;
        }
        return Create("Radar", size, size, pixels, FilterMode.Bilinear);
    }

    internal static Texture2D Icon(MapLandmark.Kind kind)
    {
        var (color, pattern) = kind switch
        {
            MapLandmark.Kind.Chest => (new Color32(255, 194, 84, 255), "..#####../.#######./#########/###...###/.#######./.#..#..#./.#######."),
            MapLandmark.Kind.FreeChest => (new Color32(175, 174, 255, 255), "..#####../.#######./#########/##.#.#.##/.##.#.##./.#.....#./.#######."),
            MapLandmark.Kind.Jackpot => (new Color32(234, 144, 231, 255), "..#####../.#######./.#.#.#.#./.#######./.#.....##/.#..#..#./.#######."),
            MapLandmark.Kind.Blessing => (new Color32(147, 220, 175, 255), "....#..../...###.../..#####../...###.../....#..../..#####../.#######."),
            MapLandmark.Kind.Boss => (new Color32(255, 122, 130, 255), "##.....##/###...###/.###.###./..#####../...###.../.##.#.##./##.....##"),
            _ => (new Color32(128, 205, 255, 255), "...###.../..##.##../.##...##./.##...##./.##...##./..##.##../...###...")
        };
        const int size = 17;
        var pixels = new Color32[size * size];
        var background = new Color32(28, 24, 38, 255);
        var rows = pattern.Split('/');
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int distance = (x - 8) * (x - 8) + (y - 8) * (y - 8);
            if (distance > 72) continue;
            bool glyph = x >= 4 && x <= 12 && y >= 5 && y <= 11 && rows[11 - y][x - 4] == '#';
            pixels[y * size + x] = distance >= 50 || glyph ? color : background;
        }
        return Create(kind.ToString(), size, size, pixels, FilterMode.Point);
    }

    private static Texture2D Create(string name, int width, int height, Color32[] pixels, FilterMode filter)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name,
            filterMode = filter,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}

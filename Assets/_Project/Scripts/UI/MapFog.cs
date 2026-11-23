using UnityEngine;

internal sealed class MapFog
{
    private const int Size = 192;
    private static readonly Color32 Unexplored = new Color32(28, 28, 28, 255);
    private readonly Color32[] pixels = new Color32[Size * Size];

    internal Texture2D Texture { get; }
    internal bool HasTerrainPreview { get; private set; }

    internal MapFog()
    {
        Texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = "Niebla del mapa",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        System.Array.Fill(pixels, Unexplored);
        Upload();
    }

    internal void SetTerrainPreview(RenderTexture terrain)
    {
        var previous = RenderTexture.active;
        var scaled = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32);
        try
        {
            Graphics.Blit(terrain, scaled);
            RenderTexture.active = scaled;
            Texture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0, false);
            Color32[] source = Texture.GetPixels32();
            for (int i = 0; i < source.Length; i++)
            {
                var color = source[i];
                int luminance = (54 * color.r + 183 * color.g + 19 * color.b) / 256;
                byte gray = (byte)(28 + luminance * 2 / 5);
                pixels[i] = new Color32(gray, gray, gray, pixels[i].a);
            }
            Upload();
            HasTerrainPreview = true;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(scaled);
        }
    }

    internal void Reveal(Vector2 point, float radius)
    {
        Vector2 center = point * Size - Vector2.one * 0.5f;
        float reach = radius * Size;
        float reachSquared = reach * reach;
        int left = Mathf.Max(0, Mathf.FloorToInt(center.x - reach));
        int right = Mathf.Min(Size - 1, Mathf.CeilToInt(center.x + reach));
        int bottom = Mathf.Max(0, Mathf.FloorToInt(center.y - reach));
        int top = Mathf.Min(Size - 1, Mathf.CeilToInt(center.y + reach));
        bool changed = false;
        for (int y = bottom; y <= top; y++)
        for (int x = left; x <= right; x++)
        {
            int index = y * Size + x;
            if (pixels[index].a == 0 || (new Vector2(x, y) - center).sqrMagnitude > reachSquared) continue;
            pixels[index].a = 0;
            changed = true;
        }
        if (changed) Upload();
    }

    private void Upload()
    {
        Texture.SetPixels32(pixels);
        Texture.Apply(false);
    }
}

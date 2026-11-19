using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

internal static class ChestItemArtwork
{
    private const string AtlasPath = "Assets/_Project/Art/UI/ChestItems.png";
    private const int Tile = 16;
    private const int Columns = 8;

    // Original pixel silhouettes. Dots are transparent, plus signs pick out the light.
    private static readonly (string name, string color, string pixels)[] Artwork =
    {
        ("Amuleto_afortunado", "C3ED72", "...+++.../..+...+../.+.....+./...###.../..#+++#../.###+###./..###+#../...###.../....#...."),
        ("Ascenso_inmediato", "FFE179", "....+..../...+++.../..+###+../.#######./...###.../....+..../...+++.../..+###+../.#######./...###..."),
        ("Bastión_vivo", "71DC8D", "....+..../..+++++../.###+###./.#+#.+#+./.#######./..#####../...###.../....#...."),
        ("Bolsa_del_mercader", "DDA46A", "..#...#../...###.../..+++++../...###.../..#####../.##+++##./.###+###./.##+++##./..#####.."),
        ("Botas_del_sendero", "F0A160", "..++++.../..####.../..####.../..###+.../..####.../..#####../..######./..++++++./..######."),
        ("Colmillo_crítico", "FFDBA2", "..++++.../.+####+../.######../..#####../...####../...###.../..###..../..##...../.#......."),
        ("Coraza_de_espinas", "B3E874", "+.......+/.#..+..#./.##+++##./..#####../.#######./##.###.##/...###.../..##.##../..+...+.."),
        ("Corazón_de_roble", "FF896A", ".++...++./+##+.+##+/###+#####/####+####/.###+###./..##+##../...###.../....#...."),
        ("Cupón_del_aventurero", "F7C781", "........./.+++++++./#########/##+##+###/.#######./###+##+##/#########/.+++++++./........."),
        ("Círculo_expansivo", "83E3FC", "...+++.../..+...+../.+.....+./+...#...+/+..###..+/+...#...+/.+.....+./..+...+../...+++..."),
        ("Códice_experto", "A6D6FF", ".+++++++./.#+++++##/.##++###./.##++###./.#######./.##+++##./.######../.+#####../.+++++++."),
        ("Danza_relámpago", "FFF489", "....+++../...+++.../..+##..+./+####.+../..#####../.+.###.../+..##..../..##...../.+......."),
        ("Eco_del_hechizo", "C895FD", "..+....../.+++..+../+##+...+./..###...+/...####.+/..###...+/+##+...+./.+++..+../..+......"),
        ("Fervor_del_ascenso", "FFA964", "....+..../...++..../...###.+./..##+#++./.###++##./.##+++##./.##+####./..#####../...###..."),
        ("Filo_templado", "FFD183", ".......++/......+++/.....+++./....###../...###.../..###..../#.#..#.../.#..#..../##......."),
        ("Furia_pesada", "F88C59", "......++./.....+#+./....####./.++#####./.######../.######../..###..../.###...../.##......"),
        ("Furia_soberana", "FFAD56", "+...+...+/#..+++..#/#.#####+#/###+###+#/#########/.+#####../..#...#../..##.##../...###..."),
        ("Golpe_devastador", "FF9969", "+...+...+/..#.##.../.########/.##+++##./..#####.+/.########/..######./.#..##.../+..+....+"),
        ("Guantes_veloces", "83EFE4", "...+.+.../..+#+#+../..#####../++#####../.######../..#####../..+###+../..#####../........."),
        ("Incienso_de_caza", "C7A1F9", ".....++../....++.../.....+.../......+../.....++../....#..../....#..../..++#++../.#######./..#####.."),
        ("Inversión_bélica", "FFD45A", "..+...++./.+#+.++../+###+#.../+###+..../.###+..../..++.+.../....+#+../...+###+./....+++.."),
        ("Lluvia_arcana", "A0B7FF", "..+...+../.+++.+#+./..##..##./.##..##../....+..../...+++.../...##.+../..##.###./....###.."),
        ("Maestría_de_herramientas", "CFB0FF", "....+..../..#+++.../.###+++../#####+.../.####..../..#.#..../.....##../......##./.......#."),
        ("Maestría_de_poderes", "F8D384", "...+++.../..+###+../..#####../...###.../....#..+./....#..../....#.+../...###.../....#...."),
        ("Marca_del_cazador", "F29B77", "....+..../...+++.../.+..#..+./..+.#.+../+#++#++#+/..+.#.+../.+..#..+./...###.../....+...."),
        ("Ojo_certero", "83E6F2", "........./...+++.../.++###++./+#++#++#+/###+++###/+#++#++#+/.++###++./...+++.../........."),
        ("Pacto_arriesgado", "F683B0", "..+++++../.+######./.+#+##+#./.+##+++##/.+#++#+##/.+######./.+##+###./.#######./..+++++.."),
        ("Paso_esquivo", "8BE8FF", "....++.../...+##.../....#+.../..####.../.#.##.##./..####.../...#.##../..##..##./.##......"),
        ("Placa_reforzada", "9ED6FF", "....+..../.+++++++./.+#####+./.#+###+#./.###++##./..#+##+../..####+../...###.../....+...."),
        ("Poder_dual", "CAB2FF", "...+...+./..+++.+++/..###.###/.###.###./+##++##+./.###.###./..###.###/..+++.+++/...+...+."),
        ("Reloj_de_combate", "F8BF75", "...+++.../...###.../..+++++../.+##+##+./+###+###+/+###++##+/.+#####+./..+++++../........."),
        ("Runa_del_altar", "9ED7FC", "...+++.../..+###+../.###+###./.##+#+##./.##++++#./.##+#+##./.###+###./..#####../...###..."),
        ("Saber_a_contrarreloj", "B8A4FF", ".+++++++./..#####../..+###+../...+#+.../....+..../...+#+.../..+###+../..#####../.+++++++."),
        ("Sanguijuela", "EF8291", "...++++../..+###+../.+######./.##++###./.##++##../.+####.../..###..../...####../.....+##."),
        ("Segunda_oportunidad", "FFAB9C", ".++...++./+##+.+##+/###+##+##/##+#+####/.##+#++#./..##+##../...###.../....#...."),
        ("Semilla_vital", "8EE66B", ".....++../...+++++./..+####../...####../.++##..../..+#...../...#+..../..###+.../....+...."),
        ("Tesoro_de_la_fortuna", "FFD871", "..+++++../.+#####+./+##+#+##+/+++++++++/###+.####/###++####/.#######+/..++++++./........."),
        ("Tomo_del_aprendiz", "91DBAD", "....+..../.+++#+++./.###+###./.#+#++##./.###+##+./.#+#+###./.###+###./.++#+#++./....+...."),
        ("Trébol_del_tirador", "A3E970", ".++...++./+##+.+##+/####+####/.#######./####+####/+##+#+##+/.++.#.++./...#....."),
        ("Verdugo", "C6CBD8", ".+++++.../++####+../+######../.######../...####../....##.../...##..../..##...../.##......"),
        ("Ímpetu_veloz", "76E5FF", "..++...../...++..../+...++.../.+...++../..+...++./.++..++../++..++.../...++..../..++.....")
    };

    internal static void Assign()
    {
        WriteAtlas();
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var oldRects = provider.GetSpriteRects().ToDictionary(rect => rect.name);
        var rects = Artwork.Select((art, i) => new SpriteRect
        {
            name = art.name,
            rect = new Rect(i % Columns * Tile, i / Columns * Tile, Tile, Tile),
            alignment = SpriteAlignment.Center,
            pivot = new Vector2(.5f, .5f),
            spriteID = oldRects.TryGetValue(art.name, out var previous) ? previous.spriteID : GUID.Generate()
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>()
            .SetNameFileIdPairs(rects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath).OfType<Sprite>().ToDictionary(sprite => sprite.name);
        foreach (var sprite in sprites.Values)
        {
            string path = $"Assets/_Project/ScriptableObjects/Objects/{sprite.name}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ChestItemData>(path);
            if (item == null || item.icon != null) continue;
            item.icon = sprite;
            EditorUtility.SetDirty(item);
            AssetDatabase.SaveAssetIfDirty(item);
        }
    }

    private static void WriteAtlas()
    {
        int width = Columns * Tile;
        int height = (Artwork.Length + Columns - 1) / Columns * Tile;
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            var pixels = new Color32[width * height];
            for (int i = 0; i < Artwork.Length; i++)
            {
                var art = Artwork[i];
                ColorUtility.TryParseHtmlString("#" + art.color, out var color);
                var shade = Color.Lerp(color, Color.black, .48f);
                var light = Color.Lerp(color, Color.white, .68f);
                var rows = art.pixels.Split('/');
                for (int y = rows.Length - 1; y >= 0; y--)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char pixel = rows[y][x];
                    if (pixel != '#' && pixel != '+') continue;
                    int index = (i / Columns * Tile + 12 - y) * width
                        + i % Columns * Tile + (Tile - rows[y].Length) / 2 + x;
                    pixels[index - width] = shade;
                    pixels[index] = pixel == '+' ? light : color;
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(AtlasPath, texture.EncodeToPNG());
        }
        finally { UnityEngine.Object.DestroyImmediate(texture); }
    }
}

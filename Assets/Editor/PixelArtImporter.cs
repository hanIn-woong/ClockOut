using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

// Assets/Art/Pixel 아래 도트 그림의 임포트 설정을 자동으로 맞춘다 (PRD 5.2).
// Point 필터 + 압축 없음 + PPU 30, 시트는 칸 크기대로 자른다. 새 그림을 넣어도 같은 규칙이 적용된다.
public class PixelArtImporter : AssetPostprocessor
{
    private const string Root = "Assets/Art/Pixel/";
    private const int Ppu = 30;

    // 파일 이름 -> 한 칸 크기. 여기 없으면 한 장짜리 스프라이트로 둔다.
    private static readonly Dictionary<string, Vector2Int> Cells = new Dictionary<string, Vector2Int>
    {
        { "belt_sheet", new Vector2Int(30, 12) },
        { "machine_sheet", new Vector2Int(60, 90) },
        { "fly_sheet", new Vector2Int(8, 8) },
        { "boss_screen_sheet", new Vector2Int(64, 48) },
    };

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = Ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;

        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Vector2Int cell;
        bool multiple = Cells.TryGetValue(name, out cell);
        if (name.StartsWith("worker_")) { cell = new Vector2Int(64, 64); multiple = true; }

        importer.spriteImportMode = multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
    }

    // 시트를 칸 크기대로 자른다. 노동자는 발 중앙, 나머지는 가운데를 기준점으로 한다.
    private void OnPostprocessTexture(Texture2D texture)
    {
        if (!assetPath.StartsWith(Root) || !assetPath.EndsWith(".png")) return;

        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Vector2Int cell;
        bool multiple = Cells.TryGetValue(name, out cell);
        if (name.StartsWith("worker_")) { cell = new Vector2Int(64, 64); multiple = true; }
        if (!multiple) return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(assetImporter);
        provider.InitSpriteEditorDataProvider();

        var rects = new List<SpriteRect>();
        int cols = texture.width / cell.x;
        for (int i = 0; i < cols; i++)
        {
            rects.Add(new SpriteRect
            {
                name = $"{name}_{i}",
                rect = new Rect(i * cell.x, 0, cell.x, cell.y),
                alignment = name.StartsWith("worker_") ? SpriteAlignment.BottomCenter : SpriteAlignment.Center,
                pivot = name.StartsWith("worker_") ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
                spriteID = GUID.Generate(),
            });
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.Apply();
    }
}

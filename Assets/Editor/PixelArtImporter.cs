using System.Collections.Generic;
using UnityEditor;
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
        { "machine_sheet", new Vector2Int(72, 102) },
        { "fly_sheet", new Vector2Int(8, 8) },
        { "boss_screen_sheet", new Vector2Int(64, 48) },
        { "hopper_front_sheet", new Vector2Int(38, 5) },
        { "hopper_dial_sheet", new Vector2Int(16, 16) },
        { "gate_sheet", new Vector2Int(30, 44) },
        { "rack_sheet", new Vector2Int(30, 66) },
        { "hopper_funnel_sheet", new Vector2Int(56, 64) },
        { "jam_debris_sheet", new Vector2Int(5, 5) },  // 부품 끼임: 나사 파편
        { "jam_gauge_sheet", new Vector2Int(6, 7) },   // 부품 끼임: 수리 게이지 칸 (0 빈 칸 / 1 찬 칸)
    };

    // 9-slice(늘려 쓰는 UI 그림)의 테두리 두께(px). 이 두께는 늘리지 않고 가운데만 늘어난다(또는 반복된다).
    // 값 순서는 Unity spriteBorder와 같다: (왼쪽, 아래, 오른쪽, 위)
    private static readonly Dictionary<string, Vector4> SliceBorders = new Dictionary<string, Vector4>
    {
        { "card_border_9slice", new Vector4(5, 5, 5, 5) }, // 자막 카드: 바깥 흰 줄 + 안쪽 회색 줄
        { "ui_button", new Vector4(3, 3, 3, 3) },
        { "ui_button_hover", new Vector4(3, 3, 3, 3) },
        { "ui_button_pressed", new Vector4(3, 3, 3, 3) },
        { "ui_plate", new Vector4(2, 2, 2, 2) },
        { "payslip_paper_9slice", new Vector4(6, 6, 6, 6) }, // 급여 전표: 가운데 16×16(장부 점선)은 Tiled로 반복
        { "payslip_rule_9slice", new Vector4(6, 0, 6, 0) },  // 장식 이중선: 양 끝 마름모만 고정, 가로로만 늘어남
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
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; // 반복(Tiled) 그리기에 필요
        importer.SetTextureSettings(settings);

        string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        Vector2Int cell;
        bool multiple = Cells.TryGetValue(name, out cell);
        if (name.StartsWith("worker_")) { cell = new Vector2Int(64, 64); multiple = true; }

        importer.spriteImportMode = multiple ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        Vector4 border;
        if (SliceBorders.TryGetValue(name, out border)) importer.spriteBorder = border;
        if (!multiple) return;

        // 시트를 칸 크기대로 자른다. 노동자는 발 중앙, 나머지는 가운데를 기준점으로 한다.
        // (spritesheet 속성은 구형 API지만 Preprocess 단계에서 오류 없이 쓸 수 있는 가장 단순한 방법이다.)
        bool worker = name.StartsWith("worker_");
        int sheetWidth = SheetWidth(name, cell);
        var metas = new List<SpriteMetaData>();
        for (int i = 0; i < sheetWidth / cell.x; i++)
        {
            metas.Add(new SpriteMetaData
            {
                name = $"{name}_{i}",
                rect = new Rect(i * cell.x, 0, cell.x, cell.y),
                alignment = (int)(worker ? SpriteAlignment.BottomCenter : SpriteAlignment.Center),
                pivot = worker ? new Vector2(0.5f, 0f) : new Vector2(0.5f, 0.5f),
            });
        }
#pragma warning disable CS0618
        importer.spritesheet = metas.ToArray();
#pragma warning restore CS0618
    }

    // 시트 가로 길이는 PNG 머리글에서 읽는다 (Preprocess 단계에서는 텍스처가 아직 로드되지 않았다).
    private int SheetWidth(string name, Vector2Int cell)
    {
        byte[] head = System.IO.File.ReadAllBytes(assetPath);
        return (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];
    }
}

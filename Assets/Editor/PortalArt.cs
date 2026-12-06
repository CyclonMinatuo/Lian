using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Lian
{
    /// <summary>把传送门像素图接进入口/出口瓦片。首次使用把两张 png 放到 _tmp/lian-art/portal/ 下。</summary>
    public static class PortalArt
    {
        const string ArtDir = "Assets/Art/Sprites/Portal";
        const string SrcDir = "C:/Users/Ling_Yi_/Documents/deepseek-harness/default-workspace/_tmp/lian-art/portal";
        const string TileDir = "Assets/Art/Tiles";
        const float Ppu = 32f;   // 两张图都是 32px 宽 -> 1 格

        [MenuItem("Lian/17. 应用传送门美术")]
        public static void Apply()
        {
            AssetDatabase.Refresh();
            Directory.CreateDirectory(ArtDir);

            var entrance = ImportPortal("portal_entrance.png", new Vector2(0.5f, 0.5f));
            var exit = ImportPortal("portal_exit.png", new Vector2(0.5f, 0.0f));
            var cleared = ImportPortal("portal_cleared.png", new Vector2(0.5f, 0.5f));

            // 再拷一份到 Resources：MapView 拿不到序列化引用时按这个自建"已散去"瓦片
            const string resDir = "Assets/Resources/Portal";
            Directory.CreateDirectory(resDir);
            var resPath = resDir + "/portal_cleared.png";
            File.Copy(Path.Combine(SrcDir, "portal_cleared.png"), resPath, true);
            AssetDatabase.ImportAsset(resPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var resImp = AssetImporter.GetAtPath(resPath) as TextureImporter;
            if (resImp != null)
            {
                resImp.textureType = TextureImporterType.Sprite;
                resImp.spriteImportMode = SpriteImportMode.Single;
                resImp.spritePixelsPerUnit = Ppu;
                resImp.filterMode = FilterMode.Point;
                resImp.mipmapEnabled = false;
                resImp.alphaIsTransparency = true;
                resImp.textureCompression = TextureImporterCompression.Uncompressed;
                resImp.wrapMode = TextureWrapMode.Clamp;
                resImp.SaveAndReimport();
            }

            int gateCount = 0;
            foreach (var path in Directory.GetFiles(TileDir, "Tile_Gate*.asset"))
            {
                var tile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(path.Replace('\\', '/'));
                if (tile == null) continue;
                tile.sprite = entrance;
                tile.color = Color.white;
                EditorUtility.SetDirty(tile);
                gateCount++;
            }

            var exitPath = TileDir + "/Tile_Exit.asset";
            var exitTile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(exitPath);
            if (exitTile != null)
            {
                exitTile.sprite = exit;
                exitTile.color = Color.white;
                EditorUtility.SetDirty(exitTile);
            }

            // 已通关版本的入口瓦片：Tile_Gate1C ~ Tile_Gate6C（symbol 保持 1~6，逻辑层照样认）
            int clearedCount = 0;
            if (cleared != null)
            {
                foreach (var path in Directory.GetFiles(TileDir, "Tile_Gate*.asset"))
                {
                    var name = Path.GetFileNameWithoutExtension(path);
                    if (name.EndsWith("C")) continue;   // 跳过本流程自己生成的
                    var srcTile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(path.Replace('\\', '/'));
                    if (srcTile == null) continue;

                    var cPath = TileDir + "/" + name + "C.asset";
                    var cTile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.Tile>(cPath);
                    if (cTile == null)
                    {
                        cTile = ScriptableObject.CreateInstance<LevelTile>();
                        AssetDatabase.CreateAsset(cTile, cPath);
                    }
                    cTile.sprite = cleared;
                    cTile.color = Color.white;
                    cTile.colliderType = srcTile.colliderType;
                    cTile.transform = srcTile.transform;

                    var srcLevel = srcTile as LevelTile;
                    var cLevel = cTile as LevelTile;
                    if (srcLevel != null && cLevel != null)
                    {
                        cLevel.symbol = srcLevel.symbol;   // 关键：symbol 必须与原始入口一致
                        cLevel.displayName = srcLevel.displayName + "（已散去）";
                    }
                    EditorUtility.SetDirty(cTile);
                    clearedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(string.Format("[Portal] entrance={0} exit={1} cleared={2}  已替换 {3} 个 Gate 瓦片 + 出口{4} + 生成 {5} 个已散去瓦片",
                entrance != null ? entrance.name : "null",
                exit != null ? exit.name : "null",
                cleared != null ? cleared.name : "null",
                gateCount,
                exitTile != null ? "已替换" : "未找到 Tile_Exit",
                clearedCount));

            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static Sprite ImportPortal(string fileName, Vector2 pivot)
        {
            var src = Path.Combine(SrcDir, fileName);
            var dst = ArtDir + "/" + fileName;
            if (!File.Exists(src))
            {
                Debug.LogError("[Portal] 源图不存在: " + src);
                return null;
            }
            File.Copy(src, dst, true);
            AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

            var imp = AssetImporter.GetAtPath(dst) as TextureImporter;
            if (imp == null) return null;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = Ppu;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.wrapMode = TextureWrapMode.Clamp;

            var settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            imp.SetTextureSettings(settings);

            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(dst);
        }
    }
}

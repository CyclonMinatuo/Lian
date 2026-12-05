using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 把 Assets/Art/Sprites/Npc 下老大爷的待机帧接进 Boot.unity 的 Entities/Npc。
/// 菜单：Lian ▸ 10. 应用 NPC 待机帧
/// </summary>
public static class NpcAnimSetup
{
    /// <summary>被其它 Editor 流程调用时置 true，避免提前退出编辑器。</summary>
    public static bool SuppressExit;
    const string NpcDir = "Assets/Art/Sprites/Npc";
    const string BootScene = "Assets/Scenes/Boot.unity";
    const float TargetCells = 300f / 145f;   // 与其他角色同一基准：2.069 格

    [MenuItem("Lian/10. 应用 NPC 待机帧")]
    public static void Apply()
    {
        if (!Directory.Exists(NpcDir))
        {
            Debug.LogError("[Npc] 目录不存在: " + NpcDir);
            Finish(1);
            return;
        }

        var sprites = new Sprite[4];
        for (int i = 0; i < 4; i++)
        {
            string path = NpcDir + "/npc_" + i + ".png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null)
            {
                Debug.LogError("[Npc] 找不到 " + path);
                Finish(1);
                return;
            }

            var size = PngSize(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = size.y > 0 ? size.y / TargetCells : 145f;

            var ts = new TextureImporterSettings();
            imp.ReadTextureSettings(ts);
            ts.spriteAlignment = (int)SpriteAlignment.Custom;
            ts.spritePivot = new Vector2(0.5f, 0f);
            imp.SetTextureSettings(ts);
            imp.filterMode = FilterMode.Bilinear;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        var scene = EditorSceneManager.OpenScene(BootScene);

        Transform entities = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "Entities") { entities = root.transform; break; }
        }
        if (entities == null)
        {
            var evAny = Object.FindObjectOfType<EntityView>();
            if (evAny != null) entities = evAny.transform;
        }
        if (entities == null)
        {
            Debug.LogError("[Npc] 找不到 Entities 节点");
            Finish(1);
            return;
        }

        var npcTr = entities.Find("Npc");
        GameObject npcGo;
        if (npcTr != null) npcGo = npcTr.gameObject;
        else
        {
            npcGo = new GameObject("Npc");
            npcGo.transform.SetParent(entities, false);
        }

        var sr = npcGo.GetComponent<SpriteRenderer>();
        if (sr == null) sr = npcGo.AddComponent<SpriteRenderer>();
        sr.sprite = sprites[0];
        sr.sortingOrder = 15;
        sr.color = Color.white;

        var nv = npcGo.GetComponent<NpcView>();
        if (nv == null) nv = npcGo.AddComponent<NpcView>();
        nv.frames = sprites;
        nv.fps = 3f;
        nv.scale = 1f;
        nv.tint = Color.white;
        nv.yOffset = 0f;

        var ev = Object.FindObjectOfType<EntityView>();
        if (ev != null) ev.npcSprite = sr;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Debug.Log("[Npc] 已应用：frames=" + sprites.Length + "，npcSprite 绑定=" + (ev != null && ev.npcSprite == sr));
        Finish(0);
    }

    static Vector2Int PngSize(string assetPath)
    {
        try
        {
            var bytes = File.ReadAllBytes(assetPath);
            if (bytes.Length < 24) return Vector2Int.zero;
            int w = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            int h = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
            return new Vector2Int(w, h);
        }
        catch { return Vector2Int.zero; }
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode && !SuppressExit) EditorApplication.Exit(code);
    }
}

using UnityEditor;
using UnityEngine;

namespace Omut.EditorTools
{
    // Настройки импорта картинок из Assets/Art ставятся сами:
    // Sprite, 32 Pixels Per Unit, Point, без сжатия. Работает только для новых файлов,
    // поэтому если что-то поменять руками в инспекторе, это не перезапишется.
    public class ArtImportSettings : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/") || !assetImporter.importSettingsMissing)
                return;

            var importer = (TextureImporter)assetImporter;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = (file.StartsWith("fx_") || file == "ui_compass_rose" || file == "ui_world_map_aged" || file == "ui_map_frame")
                ? FilterMode.Bilinear
                : FilterMode.Point;

            // Удочки Лизы нарисованы 64x64: одна клетка, как остальные предметы.
            if (file.StartsWith("item_rod_"))
                importer.spritePixelsPerUnit = 64;

            // Вещи Ульяны из больших картинок (tools/make_icons.py): 128x128, одна клетка, сглаживание.
            if (assetPath.StartsWith("Assets/Art/Items/") && System.Array.IndexOf(SmoothIcons, file) >= 0)
            {
                importer.spritePixelsPerUnit = 128;
                importer.filterMode = FilterMode.Bilinear;
            }

            // Рисованная карта озера Ульяны = весь мир: 100 клеток в ширину, сжатие, сглаживание.
            if (file == "world_map")
            {
                importer.spritePixelsPerUnit = 81.92f;
                importer.maxTextureSize = 8192;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
            }

            // HD-тайлы карты (10032x5646 -> 8x4): без сжатия, родное разрешение 100.32 px/unit.
            if (file.StartsWith("world_map_tile_"))
            {
                importer.spritePixelsPerUnit = 100.32f;
                importer.maxTextureSize = 2048;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (file.StartsWith("tile_") || file == "ui_fish_water")
            {
                // Тайлы и вода в мини-игре растягиваются / прокручиваются: нужен Full Rect и Repeat.
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.wrapMode = TextureWrapMode.Repeat;
            }
            else if (file.StartsWith("world_map_tile_"))
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.wrapMode = TextureWrapMode.Clamp;
            }
            else
            {
                settings.wrapMode = TextureWrapMode.Clamp;
            }

            // Вид 45°: у стоящих объектов точка опоры внизу, по ней идёт сортировка по Y.
            if (StandsOnGround(file))
            {
                if (file.StartsWith("hero_"))
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                settings.spritePivot = new Vector2(0.5f, 0f);
            }

            if (Borders.TryGetValue(file, out Vector4 border))
                settings.spriteBorder = border;

            importer.SetTextureSettings(settings);
        }

        public static readonly string[] SmoothIcons =
            { "item_coin", "item_diary_page", "item_kerosene", "item_lantern", "item_map", "item_scrap", "item_thermos" };

        // Края для растяжения (9-slice) картинок интерфейса: слева, снизу, справа, сверху (в пикселях).
        public static readonly System.Collections.Generic.Dictionary<string, Vector4> Borders =
            new System.Collections.Generic.Dictionary<string, Vector4>
            {
                { "ui_panel", new Vector4(22, 22, 22, 22) },
                { "ui_button_plank", new Vector4(110, 22, 110, 22) },
                { "ui_button_wood", new Vector4(10, 10, 10, 10) },
                { "ui_slot", new Vector4(8, 8, 8, 8) },
                { "ui_slot_selected", new Vector4(8, 8, 8, 8) },
                { "ui_hud", new Vector4(8, 8, 8, 8) },
                { "ui_bar", new Vector4(6, 6, 6, 6) },
                { "ui_tag", new Vector4(6, 6, 6, 6) },
                { "ui_fish_zone", new Vector4(6, 3, 6, 3) },
                { "ui_fish_danger", new Vector4(4, 2, 2, 2) },
                { "ui_fish_progress", new Vector4(3, 2, 3, 2) },
            };

        // Проставить края уже импортированным картинкам (вызывает сборщик сцены).
        public static void FixBorders()
        {
            foreach (var pair in Borders)
            {
                foreach (string guid in AssetDatabase.FindAssets(pair.Key + " t:Texture2D", new[] { "Assets/Art" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetFileNameWithoutExtension(path) != pair.Key || !(AssetImporter.GetAtPath(path) is TextureImporter importer))
                        continue;
                    if (importer.spriteBorder == pair.Value)
                        continue;
                    importer.spriteBorder = pair.Value;
                    importer.SaveAndReimport();
                }
            }

            // Вода для мини-игры должна повторяться без швов при скролле RawImage.
            foreach (string guid in AssetDatabase.FindAssets("ui_fish_water t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) != "ui_fish_water" || !(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                if (settings.wrapMode == TextureWrapMode.Repeat && settings.spriteMeshType == SpriteMeshType.FullRect)
                    continue;
                settings.wrapMode = TextureWrapMode.Repeat;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        // Объекты, которые "стоят" на земле или воде: опора внизу (вид 45°).
        public static bool StandsOnGround(string file)
        {
            if (file.EndsWith("_portrait") || file.StartsWith("hero_sack_"))
                return false;
            return file.StartsWith("obj_") && file != "obj_bobber" || file.StartsWith("boat_")
                   || file.StartsWith("npc_") || file.StartsWith("hero_") || file == "env_reed";
        }

        // Поправить уже импортированные картинки (меню сборщика вызывает сам).
        public static void FixPivots()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                if (file.StartsWith("hero_sack_"))
                {
                    if (settings.spriteAlignment == (int)SpriteAlignment.Center)
                        continue;
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }
                else if (StandsOnGround(file))
                {
                    bool needFullRect = file.StartsWith("hero_") && settings.spriteMeshType != SpriteMeshType.FullRect;
                    if (settings.spriteAlignment == (int)SpriteAlignment.BottomCenter && !needFullRect)
                        continue;
                    if (file.StartsWith("hero_"))
                        settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                }
                else
                {
                    continue;
                }

                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        // Гарантировать настройки без сжатия и FullRect/Clamp для HD-тайлов карты.
        public static void FixMapTiles()
        {
            foreach (string guid in AssetDatabase.FindAssets("world_map_tile_ t:Texture2D", new[] { "Assets/Art/Map" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
                    continue;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                bool changed = !Mathf.Approximately(importer.spritePixelsPerUnit, 100.32f)
                               || importer.textureCompression != TextureImporterCompression.Uncompressed
                               || importer.filterMode != FilterMode.Bilinear
                               || settings.spriteMeshType != SpriteMeshType.FullRect
                               || settings.wrapMode != TextureWrapMode.Clamp;
                if (!changed)
                    continue;

                importer.spritePixelsPerUnit = 100.32f;
                importer.maxTextureSize = 2048;
                importer.filterMode = FilterMode.Bilinear;
                importer.alphaIsTransparency = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.wrapMode = TextureWrapMode.Clamp;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }
    }
}

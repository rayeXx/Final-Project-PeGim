#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace QuarantineBreach.Editor
{
    /// <summary>
    /// One-click Editor builder generating pixel-art placeholder sprites, weapon data, prefabs, MainMenu, and Chapter 1 Vertical Slice.
    /// </summary>
    public static class QuarantineBreachBuilder
    {
        private const string SpriteLitMatGuid = "a97c105638bdf8b4a8650670310a4cd3";
        private static Material _litSpriteMat;
        private static Font _uiFont;

        [MenuItem("Quarantine Breach/Build Vertical Slice & Menus", false, 1)]
        public static void BuildAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ConfigureTagsAndLayers();
            LoadSharedAssets();

            Dictionary<string, Sprite> sprites = GenerateAllSprites();
            List<WeaponData> weapons = CreateWeaponAssets(sprites);
            BulletProjectile bulletPrefab = CreateBulletPrefab(sprites["Bullet"]);
            GameObject playerPrefab = CreatePlayerPrefab(sprites, weapons, bulletPrefab);
            GameObject walkerPrefab = CreateEnemyPrefab<WalkerEnemy>("Walker", sprites, new Vector2(0.75f, 1.46f), new Vector2(0f, 0.54f), 0.30f, -0.11f);
            GameObject runnerPrefab = CreateEnemyPrefab<RunnerEnemy>("Runner", sprites, new Vector2(0.75f, 1.38f), new Vector2(0f, 0.50f), 0.25f, -0.14f);
            GameObject brutePrefab = CreateEnemyPrefab<BruteEnemy>("Brute", sprites, new Vector2(1.15f, 1.96f), new Vector2(0f, 0.78f), 0.25f, -0.22f);

            BuildMainMenuScene(sprites);
            BuildChapter1Scene(sprites, playerPrefab, walkerPrefab, runnerPrefab, brutePrefab);
            UpdateBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog(
                "Quarantine Breach",
                "Vertical Slice & Main Menu berhasil dibuat!\n\n" +
                "- MainMenu: Assets/Scenes/MainMenu.unity\n" +
                "- Vertical Slice: Assets/Scenes/Chapter1.unity\n\n" +
                "Buka Chapter1 atau MainMenu lalu tekan Play untuk mencoba.",
                "Siap!"
            );
        }

        private static void LoadSharedAssets()
        {
            string matPath = AssetDatabase.GUIDToAssetPath(SpriteLitMatGuid);
            if (!string.IsNullOrEmpty(matPath))
            {
                _litSpriteMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            }

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_uiFont == null)
            {
                _uiFont = Font.CreateDynamicFontFromOSFont("Arial", 16);
            }
        }

        private static void ConfigureTagsAndLayers()
        {
            Object[] asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (asset == null || asset.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(asset[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            string[] neededLayers = { "Ground", "Player", "Enemy", "Hitbox", "Obstacle" };
            foreach (string layerName in neededLayers)
            {
                bool exists = false;
                int emptySlot = -1;
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty sp = layers.GetArrayElementAtIndex(i);
                    if (sp.stringValue == layerName)
                    {
                        exists = true;
                        break;
                    }
                    if (emptySlot == -1 && string.IsNullOrEmpty(sp.stringValue))
                    {
                        emptySlot = i;
                    }
                }

                if (!exists && emptySlot != -1)
                {
                    layers.GetArrayElementAtIndex(emptySlot).stringValue = layerName;
                }
            }

            tagManager.ApplyModifiedProperties();
        }

        private static Dictionary<string, Sprite> GenerateAllSprites()
        {
            var dict = new Dictionary<string, Sprite>();
            dict["Arya"] = LoadExistingOrGenerate("Assets/Sprites/Characters/Arya.png", 64, () =>
                CreatePixelSprite("Assets/Sprites/Characters/Arya.png", 32, 48, 32, (x, y) =>
                {
                    if (x >= 11 && x <= 20 && y >= 34 && y <= 44) return new Color(0.85f, 0.72f, 0.6f); // Head
                    if (x >= 10 && x <= 21 && y >= 41 && y <= 46) return new Color(0.18f, 0.24f, 0.2f); // Helmet/Hair
                    if (x >= 9 && x <= 22 && y >= 16 && y <= 33) return new Color(0.24f, 0.31f, 0.25f); // Tactical vest
                    if (x >= 10 && x <= 14 && y >= 2 && y <= 15) return new Color(0.15f, 0.17f, 0.18f); // Left leg
                    if (x >= 17 && x <= 21 && y >= 2 && y <= 15) return new Color(0.15f, 0.17f, 0.18f); // Right leg
                    return Color.clear;
                }));

            dict["Walker"] = LoadExistingOrGenerate("Assets/Sprites/Enemies/Walker.png", 64, () =>
                CreatePixelSprite("Assets/Sprites/Enemies/Walker.png", 32, 48, 32, (x, y) =>
                {
                    if (x >= 11 && x <= 20 && y >= 34 && y <= 44) return new Color(0.45f, 0.58f, 0.42f);
                    if (x >= 9 && x <= 22 && y >= 16 && y <= 33) return new Color(0.28f, 0.26f, 0.24f);
                    if (x >= 10 && x <= 14 && y >= 2 && y <= 15) return new Color(0.22f, 0.2f, 0.2f);
                    if (x >= 17 && x <= 21 && y >= 2 && y <= 15) return new Color(0.22f, 0.2f, 0.2f);
                    return Color.clear;
                }));

            dict["Runner"] = LoadExistingOrGenerate("Assets/Sprites/Enemies/Runner.png", 64, () =>
                CreatePixelSprite("Assets/Sprites/Enemies/Runner.png", 32, 46, 32, (x, y) =>
                {
                    if (x >= 12 && x <= 21 && y >= 33 && y <= 42) return new Color(0.68f, 0.32f, 0.32f);
                    if (x >= 10 && x <= 22 && y >= 15 && y <= 32) return new Color(0.42f, 0.15f, 0.15f);
                    if (x >= 10 && x <= 14 && y >= 2 && y <= 14) return new Color(0.25f, 0.14f, 0.14f);
                    if (x >= 17 && x <= 21 && y >= 2 && y <= 14) return new Color(0.25f, 0.14f, 0.14f);
                    return Color.clear;
                }));

            dict["Brute"] = LoadExistingOrGenerate("Assets/Sprites/Enemies/Brute.png", 64, () =>
                CreatePixelSprite("Assets/Sprites/Enemies/Brute.png", 48, 64, 32, (x, y) =>
                {
                    if (x >= 16 && x <= 31 && y >= 46 && y <= 60) return new Color(0.4f, 0.45f, 0.38f);
                    if (x >= 10 && x <= 37 && y >= 20 && y <= 45) return new Color(0.25f, 0.28f, 0.3f);
                    if (x >= 12 && x <= 20 && y >= 2 && y <= 19) return new Color(0.18f, 0.18f, 0.2f);
                    if (x >= 27 && x <= 35 && y >= 2 && y <= 19) return new Color(0.18f, 0.18f, 0.2f);
                    return Color.clear;
                }));

            if (File.Exists("Assets/Sprites/Environment/Chapter1_Background.png"))
            {
                dict["Chapter1_BG"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Chapter1_Background.png", 32, () => null);
            }

            dict["Arya_Torso"] = LoadExistingWithPivot("Assets/Sprites/Characters/Arya_Torso.png", 64f, new Vector2(0.5f, 0.5f)) ?? dict["Arya"];
            dict["Arya_Head"] = LoadExistingWithPivot("Assets/Sprites/Characters/Arya_Head.png", 64f, new Vector2(0.48f, 0.16f)) ?? dict["Arya"];
            dict["Arya_Leg"] = LoadExistingWithPivot("Assets/Sprites/Characters/Arya_Leg.png", 64f, new Vector2(0.45f, 0.94f)) ?? dict["Arya"];
            dict["Arya_Arm"] = LoadExistingWithPivot("Assets/Sprites/Characters/Arya_Arm.png", 48f, new Vector2(0.15f, 0.5f));
            dict["Magazine"] = LoadExistingOrGenerate("Assets/Sprites/Weapons/Magazine.png", 48f, () => null);
            dict["BandageRoll"] = LoadExistingOrGenerate("Assets/Sprites/UI/BandageRoll.png", 48f, () => null);
            dict["Pistol"] = LoadExistingWithPivot("Assets/Sprites/Weapons/Pistol.png", 48f, new Vector2(0.25f, 0.45f));
            dict["M4"] = LoadExistingWithPivot("Assets/Sprites/Weapons/M4.png", 48f, new Vector2(0.30f, 0.45f));
            dict["Shotgun"] = LoadExistingWithPivot("Assets/Sprites/Weapons/Shotgun.png", 48f, new Vector2(0.30f, 0.45f));
            dict["Knife"] = LoadExistingWithPivot("Assets/Sprites/Weapons/Knife.png", 48f, new Vector2(0.20f, 0.50f));

            dict["Walker_Torso"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Walker_Torso.png", 64f, new Vector2(0.45f, 0.50f)) ?? dict["Walker"];
            dict["Walker_Leg"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Walker_Leg.png", 64f, new Vector2(0.45f, 0.92f)) ?? dict["Walker"];
            dict["Runner_Torso"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Runner_Torso.png", 64f, new Vector2(0.48f, 0.50f)) ?? dict["Runner"];
            dict["Runner_Leg"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Runner_Leg.png", 64f, new Vector2(0.45f, 0.92f)) ?? dict["Runner"];
            dict["Brute_Torso"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Brute_Torso.png", 64f, new Vector2(0.50f, 0.50f)) ?? dict["Brute"];
            dict["Brute_Leg"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Brute_Leg.png", 64f, new Vector2(0.45f, 0.92f)) ?? dict["Brute"];

            dict["Walker_Arm"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Walker_Arm.png", 64f, new Vector2(0.15f, 0.50f));
            dict["Runner_Arm"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Runner_Arm.png", 64f, new Vector2(0.15f, 0.50f));
            dict["Brute_Arm"] = LoadExistingWithPivot("Assets/Sprites/Enemies/Brute_Arm.png", 64f, new Vector2(0.15f, 0.50f));

            dict["Weapon"] = CreatePixelSprite("Assets/Sprites/Weapons/Weapon.png", 24, 10, 32, (x, y) =>
            {
                if (y >= 4 && y <= 7 && x >= 3 && x <= 21) return new Color(0.22f, 0.24f, 0.26f);
                if (y >= 1 && y <= 4 && x >= 4 && x <= 8) return new Color(0.15f, 0.15f, 0.15f);
                return Color.clear;
            });

            dict["Bullet"] = CreatePixelSprite("Assets/Sprites/Weapons/Bullet.png", 6, 2, 48, (x, y) => Color.white);

            dict["TileGround"] = LoadExistingOrGenerate("Assets/Sprites/Environment/TileGround.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/TileGround.png", 32, 32, 32, (x, y) => new Color(0.18f, 0.19f, 0.21f)));
            dict["Crate"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Crate.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/Crate.png", 32, 32, 32, (x, y) => new Color(0.45f, 0.35f, 0.22f)));
            dict["Door"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Door.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/Door.png", 32, 64, 32, (x, y) => new Color(0.32f, 0.36f, 0.4f)));
            dict["Locker"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Locker.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/Locker.png", 32, 56, 32, (x, y) => new Color(0.24f, 0.3f, 0.36f)));
            dict["Generator"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Generator.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/Generator.png", 40, 40, 32, (x, y) => new Color(0.38f, 0.32f, 0.22f)));
            dict["Workbench"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Workbench.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/Workbench.png", 48, 32, 32, (x, y) => new Color(0.45f, 0.3f, 0.18f)));
            dict["BarbedWire"] = LoadExistingOrGenerate("Assets/Sprites/Environment/BarbedWire.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/Environment/BarbedWire.png", 32, 16, 32, (x, y) => new Color(0.55f, 0.58f, 0.62f)));
            dict["Barrel"] = LoadExistingOrGenerate("Assets/Sprites/Environment/Barrel.png", 32, () => null);

            dict["KeyItem"] = LoadExistingOrGenerate("Assets/Sprites/UI/KeyItem.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/UI/KeyItem.png", 16, 16, 32, (x, y) => new Color(1f, 0.85f, 0.2f)));
            dict["Medkit"] = LoadExistingOrGenerate("Assets/Sprites/UI/Medkit.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/UI/Medkit.png", 24, 20, 32, (x, y) => new Color(0.92f, 0.92f, 0.92f)));
            dict["AmmoBox"] = LoadExistingOrGenerate("Assets/Sprites/UI/AmmoBox.png", 32, () =>
                CreatePixelSprite("Assets/Sprites/UI/AmmoBox.png", 20, 16, 32, (x, y) => new Color(0.24f, 0.35f, 0.22f)));
            dict["ScrapDrop"] = LoadExistingOrGenerate("Assets/Sprites/UI/ScrapDrop.png", 32, () => null);

            dict["WhiteSquare"] = CreatePixelSprite("Assets/Sprites/UI/WhiteSquare.png", 16, 16, 16, (x, y) => Color.white);
            dict["SidebarGradient"] = LoadExistingOrGenerate("Assets/Sprites/UI/SidebarGradient.png", 32, () => dict["WhiteSquare"]);
            dict["MenuTitleLogo"] = LoadExistingOrGenerate("Assets/Sprites/UI/MenuTitleLogo.png", 64, () => null);
            dict["MenuKnifePointer"] = LoadExistingOrGenerate("Assets/Sprites/UI/MenuKnifePointer.png", 32, () => null);
            dict["MenuBulletIcon"] = LoadExistingOrGenerate("Assets/Sprites/UI/MenuBulletIcon.png", 32, () => null);
            dict["MenuFenceSign"] = LoadExistingWithPivot("Assets/Sprites/Environment/MenuFenceSign.png", 44f, new Vector2(0.5f, 0f));
            dict["MenuFencePlain"] = LoadExistingWithPivot("Assets/Sprites/Environment/MenuFencePlain.png", 44f, new Vector2(0.5f, 0f));
            dict["MidRuins"] = LoadExistingWithPivot("Assets/Sprites/Environment/MidRuinsSilhouette.png", 32f, new Vector2(0.5f, 0f));
            dict["MenuStreetlamp"] = LoadExistingWithPivot("Assets/Sprites/Environment/MenuStreetlamp.png", 44f, new Vector2(0.5f, 0f));

            dict["TruckBlockade"] = LoadExistingWithPivot("Assets/Sprites/Environment/TruckBlockade.png", 32f, new Vector2(0.5f, 0f));
            dict["WreckedCar"] = LoadExistingWithPivot("Assets/Sprites/Environment/WreckedCar.png", 32f, new Vector2(0.5f, 0f));
            dict["JerseyBarrier"] = LoadExistingWithPivot("Assets/Sprites/Environment/JerseyBarrier.png", 32f, new Vector2(0.5f, 0f));
            dict["WoodenPlankBridge"] = LoadExistingOrGenerate("Assets/Sprites/Environment/WoodenPlankBridge.png", 32f, () => dict["Crate"]);
            dict["BuildingFacade"] = LoadExistingWithPivot("Assets/Sprites/Environment/BuildingFacade.png", 64f, new Vector2(0.5f, 0f));
            dict["BuildingFacadeB"] = LoadExistingWithPivot("Assets/Sprites/Environment/BuildingFacadeB.png", 64f, new Vector2(0.5f, 0f));
            dict["RoofStairBulkhead"] = LoadExistingWithPivot("Assets/Sprites/Environment/RoofStairBulkhead.png", 32f, new Vector2(0.5f, 0f));
            dict["GuardhouseExterior"] = LoadExistingWithPivot("Assets/Sprites/Environment/GuardhouseExterior.png", 64f, new Vector2(0.5f, 0f));
            dict["ClinicExterior"] = LoadExistingWithPivot("Assets/Sprites/Environment/ClinicExterior.png", 64f, new Vector2(0.5f, 0f));
            dict["SafehouseExterior"] = LoadExistingWithPivot("Assets/Sprites/Environment/SafehouseExterior.png", 32f, new Vector2(0.5f, 0f));
            dict["RoofACUnit"] = LoadExistingWithPivot("Assets/Sprites/Environment/RoofACUnit.png", 32f, new Vector2(0.5f, 0f));
            dict["StreetPole"] = LoadExistingWithPivot("Assets/Sprites/Environment/StreetPole.png", 32f, new Vector2(0.5f, 0f));
            dict["QuarantineSignProp"] = LoadExistingWithPivot("Assets/Sprites/Environment/QuarantineSignProp.png", 32f, new Vector2(0.5f, 0f));
            dict["DeadVegetation"] = LoadExistingWithPivot("Assets/Sprites/Environment/DeadVegetation.png", 32f, new Vector2(0.5f, 0f));
            dict["BloodDecal"] = LoadExistingOrGenerate("Assets/Sprites/Environment/BloodDecal.png", 32f, () => null);
            dict["WoodenTable"] = LoadExistingWithPivot("Assets/Sprites/Environment/WoodenTable.png", 32f, new Vector2(0.5f, 0f));
            dict["PaperNoteProp"] = LoadExistingOrGenerate("Assets/Sprites/Environment/PaperNoteProp.png", 32f, () => null);
            dict["PaperSheetUI"] = LoadExistingOrGenerate("Assets/Sprites/UI/PaperSheetUI.png", 32f, () => null);
            dict["SoilSubfloor"] = LoadExistingOrGenerate("Assets/Sprites/Environment/SoilSubfloor.png", 32f, () => dict["TileGround"]);
            dict["ForestTree"] = LoadExistingWithPivot("Assets/Sprites/Environment/ForestTree.png", 28f, new Vector2(0.5f, 0f));
            dict["CollapsedRuinsWall"] = LoadExistingWithPivot("Assets/Sprites/Environment/CollapsedRuinsWall.png", 20f, new Vector2(0.5f, 0f));
            dict["SubwayEntrance"] = LoadExistingWithPivot("Assets/Sprites/Environment/SubwayEntrance.png", 24f, new Vector2(0.5f, 0f));
            dict["LootSupplyCrate"] = LoadExistingOrGenerate("Assets/Sprites/Environment/LootSupplyCrate.png", 32f, () => dict["Crate"]);
            dict["AlleyRubbleBlockade"] = LoadExistingWithPivot("Assets/Sprites/Environment/AlleyRubbleBlockade.png", 32f, new Vector2(0.5f, 0f));

            // This War of Mine-inspired cutaway interiors, shelter props & acoustic ripples
            dict["CutawayRoomWall_Brick"] = LoadExistingWithPivot("Assets/Sprites/Environment/CutawayRoomWall_Brick.png", 32f, new Vector2(0.5f, 0f));
            dict["CutawayRoomWall_Clinic"] = LoadExistingWithPivot("Assets/Sprites/Environment/CutawayRoomWall_Clinic.png", 32f, new Vector2(0.5f, 0f));
            dict["CutawayRoomWall_Safehouse"] = LoadExistingWithPivot("Assets/Sprites/Environment/CutawayRoomWall_Safehouse.png", 32f, new Vector2(0.5f, 0f));
            dict["InteriorStairs"] = LoadExistingWithPivot("Assets/Sprites/Environment/InteriorStairs.png", 32f, new Vector2(0.5f, 0f));
            dict["BrokenBookshelf"] = LoadExistingWithPivot("Assets/Sprites/Environment/BrokenBookshelf.png", 32f, new Vector2(0.5f, 0f));
            dict["ShelterBed"] = LoadExistingWithPivot("Assets/Sprites/Environment/ShelterBed.png", 32f, new Vector2(0.5f, 0f));
            dict["ClinicBed"] = LoadExistingWithPivot("Assets/Sprites/Environment/ClinicBed.png", 32f, new Vector2(0.5f, 0f));
            dict["HangingBulbLamp"] = LoadExistingWithPivot("Assets/Sprites/Environment/HangingBulbLamp.png", 32f, new Vector2(0.5f, 1f));
            dict["CrossSectionDoor_Closed"] = LoadExistingWithPivot("Assets/Sprites/Environment/CrossSectionDoor_Closed.png", 64f, new Vector2(0.5f, 0f)) ?? dict["Door"];
            dict["CrossSectionDoor_Open"] = LoadExistingWithPivot("Assets/Sprites/Environment/CrossSectionDoor_Open.png", 64f, new Vector2(0.5f, 0f)) ?? dict["Door"];
            dict["SoundRippleRing"] = LoadExistingOrGenerate("Assets/Sprites/UI/SoundRippleRing.png", 32f, () => dict["WhiteSquare"]);

            AssetDatabase.Refresh();
            return dict;
        }

        private static Sprite LoadExistingOrGenerate(string assetPath, float ppu, System.Func<Sprite> fallbackGenerator)
        {
            if (File.Exists(assetPath))
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.spritePixelsPerUnit = ppu;
                    importer.filterMode = FilterMode.Point;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.alphaIsTransparency = true;

                    TextureImporterSettings s = new TextureImporterSettings();
                    importer.ReadTextureSettings(s);
                    s.spriteMode = (int)SpriteImportMode.Single;
                    s.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(s);

                    importer.SaveAndReimport();
                }
                Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (existing != null) return existing;
            }
            return fallbackGenerator();
        }

        private static Sprite LoadExistingWithPivot(string assetPath, float ppu, Vector2 pivot)
        {
            if (!File.Exists(assetPath)) return null;

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMode = (int)SpriteImportMode.Single;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Sprite CreatePixelSprite(string assetPath, int width, int height, float ppu, System.Func<int, int, Color> pixelFunc, Vector2? pivot = null)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    tex.SetPixel(x, y, pixelFunc(x, y));
                }
            }
            tex.Apply();

            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                if (pivot.HasValue)
                {
                    TextureImporterSettings settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMode = (int)SpriteImportMode.Single;
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = pivot.Value;
                    importer.SetTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static List<WeaponData> CreateWeaponAssets(Dictionary<string, Sprite> sprites)
        {
            WeaponData pistol = CreateOrUpdateWeapon("Assets/ScriptableObjects/PistolData.asset", w =>
            {
                w.weaponType = WeaponType.Pistol;
                w.weaponId = "pistol";
                w.displayName = "Pistol";
                w.uiTint = new Color(0.78f, 0.8f, 0.85f);
                w.weaponSprite = sprites.TryGetValue("Pistol", out Sprite ps) && ps != null ? ps : sprites["Weapon"];
                w.muzzleDistance = 0.68f;
                w.baseDamage = 25f;
                w.headshotMultiplier = 2.0f;
                w.fireRate = 3.5f;
                w.isAutomatic = false;
                w.pelletsPerShot = 1;
                w.spreadAngle = 1.2f;
                w.range = 18f;
                w.bulletSpeed = 38f;
                w.baseMagazineSize = 12;
                w.baseReloadDuration = 1.2f;
                w.noiseRadius = 10f;
                w.tracerColor = new Color(1f, 0.9f, 0.45f);
                w.screenShakeIntensity = 0.08f;
            });

            WeaponData rifle = CreateOrUpdateWeapon("Assets/ScriptableObjects/AssaultRifleData.asset", w =>
            {
                w.weaponType = WeaponType.AssaultRifle;
                w.weaponId = "rifle";
                w.displayName = "M4 Assault Rifle";
                w.uiTint = new Color(0.45f, 0.55f, 0.45f);
                w.weaponSprite = sprites.TryGetValue("M4", out Sprite ms) && ms != null ? ms : sprites["Weapon"];
                w.muzzleDistance = 0.90f;
                w.baseDamage = 20f;
                w.headshotMultiplier = 1.8f;
                w.fireRate = 9.0f;
                w.isAutomatic = true;
                w.pelletsPerShot = 1;
                w.spreadAngle = 2.8f;
                w.range = 22f;
                w.bulletSpeed = 44f;
                w.baseMagazineSize = 30;
                w.baseReloadDuration = 1.75f;
                w.noiseRadius = 15f;
                w.tracerColor = new Color(1f, 0.78f, 0.35f);
                w.screenShakeIntensity = 0.07f;
            });

            WeaponData shotgun = CreateOrUpdateWeapon("Assets/ScriptableObjects/ShotgunData.asset", w =>
            {
                w.weaponType = WeaponType.Shotgun;
                w.weaponId = "shotgun";
                w.displayName = "Shotgun";
                w.uiTint = new Color(0.6f, 0.42f, 0.3f);
                w.weaponSprite = sprites.TryGetValue("Shotgun", out Sprite ss) && ss != null ? ss : sprites["Weapon"];
                w.muzzleDistance = 0.86f;
                w.baseDamage = 18f;
                w.headshotMultiplier = 1.5f;
                w.fireRate = 1.2f;
                w.isAutomatic = false;
                w.pelletsPerShot = 6;
                w.spreadAngle = 11f;
                w.range = 11f;
                w.bulletSpeed = 34f;
                w.baseMagazineSize = 6;
                w.baseReloadDuration = 2.1f;
                w.noiseRadius = 18f;
                w.tracerColor = new Color(1f, 0.65f, 0.25f);
                w.screenShakeIntensity = 0.22f;
            });

            return new List<WeaponData> { pistol, rifle, shotgun };
        }

        private static WeaponData CreateOrUpdateWeapon(string path, System.Action<WeaponData> setup)
        {
            WeaponData asset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(asset, path);
            }
            setup(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static BulletProjectile CreateBulletPrefab(Sprite bulletSprite)
        {
            GameObject go = new GameObject("BulletProjectile");
            go.transform.localScale = new Vector3(1f, 0.8f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = bulletSprite;
            sr.sortingOrder = 12;
            BulletProjectile proj = go.AddComponent<BulletProjectile>();

            string path = "Assets/Prefabs/Weapons/BulletProjectile.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved.GetComponent<BulletProjectile>();
        }

        private static GameObject CreatePlayerPrefab(Dictionary<string, Sprite> sprites, List<WeaponData> weapons, BulletProjectile bulletPrefab)
        {
            GameObject player = new GameObject("AryaPlayer");
            player.tag = "Player";
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer >= 0) player.layer = playerLayer;

            Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.6f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D col = player.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.55f, 1.4f);

            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(player.transform);
            groundCheck.transform.localPosition = new Vector3(0f, -0.71f, 0f);

            // Articulated Visual Rig
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(player.transform);
            visualRoot.transform.localPosition = Vector3.zero;

            GameObject bodyFlipRoot = new GameObject("BodyFlipRoot");
            bodyFlipRoot.transform.SetParent(visualRoot.transform);
            bodyFlipRoot.transform.localPosition = Vector3.zero;

            GameObject legBackPivot = new GameObject("LegBackPivot");
            legBackPivot.transform.SetParent(bodyFlipRoot.transform);
            legBackPivot.transform.localPosition = new Vector3(0.03f, 0.03f, 0f);
            SpriteRenderer legBackSr = legBackPivot.AddComponent<SpriteRenderer>();
            legBackSr.sprite = sprites["Arya_Leg"];
            legBackSr.color = new Color(0.75f, 0.75f, 0.8f, 1f);
            legBackSr.sortingOrder = 8;
            if (_litSpriteMat != null) legBackSr.sharedMaterial = _litSpriteMat;

            GameObject torso = new GameObject("Torso");
            torso.transform.SetParent(bodyFlipRoot.transform);
            torso.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            SpriteRenderer torsoSr = torso.AddComponent<SpriteRenderer>();
            torsoSr.sprite = sprites["Arya_Torso"];
            torsoSr.sortingOrder = 10;
            if (_litSpriteMat != null) torsoSr.sharedMaterial = _litSpriteMat;

            GameObject headPivot = new GameObject("HeadPivot");
            headPivot.transform.SetParent(torso.transform);
            headPivot.transform.localPosition = new Vector3(0.02f, 0.23f, 0f);
            SpriteRenderer headSr = headPivot.AddComponent<SpriteRenderer>();
            headSr.sprite = sprites["Arya_Head"];
            headSr.sortingOrder = 10;
            if (_litSpriteMat != null) headSr.sharedMaterial = _litSpriteMat;

            GameObject legFrontPivot = new GameObject("LegFrontPivot");
            legFrontPivot.transform.SetParent(bodyFlipRoot.transform);
            legFrontPivot.transform.localPosition = new Vector3(-0.02f, 0.03f, 0f);
            SpriteRenderer legFrontSr = legFrontPivot.AddComponent<SpriteRenderer>();
            legFrontSr.sprite = sprites["Arya_Leg"];
            legFrontSr.sortingOrder = 9;
            if (_litSpriteMat != null) legFrontSr.sharedMaterial = _litSpriteMat;

            GameObject aimPivot = new GameObject("AimPivot");
            aimPivot.transform.SetParent(visualRoot.transform);
            aimPivot.transform.localPosition = new Vector3(0.02f, 0.25f, 0f);

            GameObject weaponHoldPivot = new GameObject("WeaponHoldPivot");
            weaponHoldPivot.transform.SetParent(aimPivot.transform);
            weaponHoldPivot.transform.localPosition = Vector3.zero;

            GameObject armObj = new GameObject("ArmSprite");
            armObj.transform.SetParent(weaponHoldPivot.transform);
            armObj.transform.localPosition = Vector3.zero;
            SpriteRenderer armSr = armObj.AddComponent<SpriteRenderer>();
            armSr.sprite = sprites.TryGetValue("Arya_Arm", out Sprite armSp) && armSp != null ? armSp : sprites["Weapon"];
            armSr.sortingOrder = 11;
            if (_litSpriteMat != null) armSr.sharedMaterial = _litSpriteMat;

            GameObject wrapObj = new GameObject("ForearmBandageWrap");
            wrapObj.transform.SetParent(weaponHoldPivot.transform);
            wrapObj.transform.localPosition = new Vector3(0.18f, 0f, 0f);
            wrapObj.transform.localScale = new Vector3(0.06f, 0.10f, 1f);
            SpriteRenderer wrapSr = wrapObj.AddComponent<SpriteRenderer>();
            wrapSr.sprite = sprites["WhiteSquare"];
            wrapSr.color = new Color(0.94f, 0.94f, 0.96f, 0.95f);
            wrapSr.sortingOrder = 12;
            wrapSr.enabled = false;
            if (_litSpriteMat != null) wrapSr.sharedMaterial = _litSpriteMat;

            GameObject supportPivot = new GameObject("SupportArmPivot");
            supportPivot.transform.SetParent(aimPivot.transform);
            supportPivot.transform.localPosition = new Vector3(-0.06f, -0.05f, 0f);
            supportPivot.transform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            SpriteRenderer supportArmSr = supportPivot.AddComponent<SpriteRenderer>();
            supportArmSr.sprite = armSp != null ? armSp : sprites["Weapon"];
            supportArmSr.color = new Color(0.84f, 0.85f, 0.88f, 1f);
            supportArmSr.sortingOrder = 13;
            if (_litSpriteMat != null) supportArmSr.sharedMaterial = _litSpriteMat;

            GameObject magHandObj = new GameObject("MagazineHandSprite");
            magHandObj.transform.SetParent(supportPivot.transform);
            magHandObj.transform.localPosition = new Vector3(0.32f, 0.04f, 0f);
            SpriteRenderer magHandSr = magHandObj.AddComponent<SpriteRenderer>();
            magHandSr.sprite = sprites.TryGetValue("Magazine", out Sprite magSp) && magSp != null ? magSp : sprites["AmmoBox"];
            magHandSr.sortingOrder = 14;
            magHandSr.enabled = false;
            if (_litSpriteMat != null) magHandSr.sharedMaterial = _litSpriteMat;

            GameObject bandHandObj = new GameObject("BandageHandSprite");
            bandHandObj.transform.SetParent(supportPivot.transform);
            bandHandObj.transform.localPosition = new Vector3(0.32f, 0.02f, 0f);
            SpriteRenderer bandHandSr = bandHandObj.AddComponent<SpriteRenderer>();
            bandHandSr.sprite = sprites.TryGetValue("BandageRoll", out Sprite bandSp) && bandSp != null ? bandSp : sprites["Medkit"];
            bandHandSr.sortingOrder = 14;
            bandHandSr.enabled = false;
            if (_litSpriteMat != null) bandHandSr.sharedMaterial = _litSpriteMat;

            GameObject weaponObj = new GameObject("WeaponSprite");
            weaponObj.transform.SetParent(weaponHoldPivot.transform);
            weaponObj.transform.localPosition = new Vector3(0.35f, 0.01f, 0f);
            SpriteRenderer wpnSr = weaponObj.AddComponent<SpriteRenderer>();
            wpnSr.sprite = sprites.TryGetValue("Pistol", out Sprite pSp) && pSp != null ? pSp : sprites["Weapon"];
            wpnSr.sortingOrder = 12;
            if (_litSpriteMat != null) wpnSr.sharedMaterial = _litSpriteMat;

            GameObject knifeObj = new GameObject("KnifeSprite");
            knifeObj.transform.SetParent(weaponHoldPivot.transform);
            knifeObj.transform.localPosition = new Vector3(0.31f, 0.01f, 0f);
            SpriteRenderer knifeSr = knifeObj.AddComponent<SpriteRenderer>();
            knifeSr.sprite = sprites.TryGetValue("Knife", out Sprite kSp) && kSp != null ? kSp : sprites["Weapon"];
            knifeSr.sortingOrder = 12;
            knifeSr.enabled = false;
            if (_litSpriteMat != null) knifeSr.sharedMaterial = _litSpriteMat;

            GameObject medHandObj = new GameObject("MedkitHandSprite");
            medHandObj.transform.SetParent(weaponHoldPivot.transform);
            medHandObj.transform.localPosition = new Vector3(0.32f, 0.02f, 0f);
            medHandObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
            SpriteRenderer medHandSr = medHandObj.AddComponent<SpriteRenderer>();
            medHandSr.sprite = sprites["Medkit"];
            medHandSr.sortingOrder = 12;
            medHandSr.enabled = false;
            if (_litSpriteMat != null) medHandSr.sharedMaterial = _litSpriteMat;

            GameObject muzzle = new GameObject("MuzzlePoint");
            muzzle.transform.SetParent(aimPivot.transform);
            muzzle.transform.localPosition = new Vector3(0.68f, 0.04f, 0f);

            // Flashlight 2D on its own positive-scale pivot (sibling of AimPivot) so Light2D cone never flips with negative scale
            GameObject flashPivot = new GameObject("FlashlightPivot");
            flashPivot.transform.SetParent(visualRoot.transform);
            flashPivot.transform.localPosition = new Vector3(0.55f, 0.27f, 0f);
            flashPivot.transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

            GameObject flashObj = new GameObject("Flashlight2D");
            flashObj.transform.SetParent(flashPivot.transform);
            flashObj.transform.localPosition = Vector3.zero;
            flashObj.transform.localRotation = Quaternion.identity;
            Light2D flash = flashObj.AddComponent<Light2D>();
            flash.lightType = Light2D.LightType.Point;
            flash.color = new Color(1f, 0.96f, 0.84f, 1f);
            flash.intensity = 1.65f;
            flash.pointLightInnerRadius = 1.2f;
            flash.pointLightOuterRadius = 11.5f;
            flash.pointLightInnerAngle = 22f;
            flash.pointLightOuterAngle = 52f;
            flash.falloffIntensity = 0.5f;
            flash.shadowsEnabled = true;
            flash.shadowIntensity = 0.88f;

            // Subtle close ambient aura around Arya so player silhouette stays readable in dark areas
            GameObject auraObj = new GameObject("PlayerCloseLight2D");
            auraObj.transform.SetParent(player.transform);
            auraObj.transform.localPosition = Vector3.zero;
            Light2D aura = auraObj.AddComponent<Light2D>();
            aura.lightType = Light2D.LightType.Point;
            aura.color = new Color(0.65f, 0.72f, 0.85f, 1f);
            aura.intensity = 0.45f;
            aura.pointLightInnerRadius = 0.3f;
            aura.pointLightOuterRadius = 2.4f;

            // Muzzle flash Light2D
            GameObject muzzleFlashObj = new GameObject("MuzzleFlash2D");
            muzzleFlashObj.transform.SetParent(muzzle.transform);
            muzzleFlashObj.transform.localPosition = Vector3.zero;
            Light2D muzzleLight = muzzleFlashObj.AddComponent<Light2D>();
            muzzleLight.lightType = Light2D.LightType.Point;
            muzzleLight.color = new Color(1f, 0.82f, 0.35f, 1f);
            muzzleLight.intensity = 2.4f;
            muzzleLight.pointLightOuterRadius = 4.5f;
            muzzleLight.enabled = false;

            PlayerController pc = player.AddComponent<PlayerController>();
            PlayerHealth ph = player.AddComponent<PlayerHealth>();
            player.AddComponent<PlayerInventory>();
            PlayerCombat combat = player.AddComponent<PlayerCombat>();
            player.AddComponent<PlayerInteraction>();
            player.AddComponent<PlayerStealth>();
            PlayerAnimator anim = player.AddComponent<PlayerAnimator>();
            anim.BindRig(visualRoot.transform, bodyFlipRoot.transform, torso.transform, torsoSr, headPivot.transform, headSr, legFrontPivot.transform, legFrontSr, legBackPivot.transform, legBackSr);

            SerializedObject soPc = new SerializedObject(pc);
            soPc.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
            soPc.FindProperty("bodyRenderer").objectReferenceValue = torsoSr;
            soPc.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soPh = new SerializedObject(ph);
            soPh.FindProperty("bodyRenderer").objectReferenceValue = torsoSr;
            soPh.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soCombat = new SerializedObject(combat);
            soCombat.FindProperty("aimPivot").objectReferenceValue = aimPivot.transform;
            soCombat.FindProperty("weaponHoldPivot").objectReferenceValue = weaponHoldPivot.transform;
            soCombat.FindProperty("supportArmPivot").objectReferenceValue = supportPivot.transform;
            soCombat.FindProperty("muzzlePoint").objectReferenceValue = muzzle.transform;
            soCombat.FindProperty("flashlightPivot").objectReferenceValue = flashPivot.transform;
            soCombat.FindProperty("armRenderer").objectReferenceValue = armSr;
            soCombat.FindProperty("supportArmRenderer").objectReferenceValue = supportArmSr;
            soCombat.FindProperty("weaponRenderer").objectReferenceValue = wpnSr;
            soCombat.FindProperty("knifeRenderer").objectReferenceValue = knifeSr;
            soCombat.FindProperty("medkitRenderer").objectReferenceValue = medHandSr;
            soCombat.FindProperty("magazineHandRenderer").objectReferenceValue = magHandSr;
            soCombat.FindProperty("bandageHandRenderer").objectReferenceValue = bandHandSr;
            soCombat.FindProperty("bandageWrapRenderer").objectReferenceValue = wrapSr;
            soCombat.FindProperty("flashlight2D").objectReferenceValue = flash;
            soCombat.FindProperty("muzzleFlashLight").objectReferenceValue = muzzleLight;
            soCombat.FindProperty("bulletPrefab").objectReferenceValue = bulletPrefab;
            SerializedProperty listProp = soCombat.FindProperty("weaponConfigs");
            listProp.arraySize = weapons.Count;
            for (int i = 0; i < weapons.Count; i++)
            {
                listProp.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
            }
            soCombat.ApplyModifiedPropertiesWithoutUndo();

            string path = "Assets/Prefabs/Player/AryaPlayer.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(player, path);
            Object.DestroyImmediate(player);
            return saved;
        }

        private static GameObject CreateEnemyPrefab<T>(
            string name,
            Dictionary<string, Sprite> sprites,
            Vector2 bodySize,
            Vector2 headOffset,
            float torsoY,
            float hipY) where T : EnemyBase
        {
            GameObject go = new GameObject(name);
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer >= 0) go.layer = enemyLayer;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform);
            visual.transform.localPosition = Vector3.zero;

            Sprite torsoSprite = sprites.TryGetValue($"{name}_Torso", out Sprite tSp) && tSp != null ? tSp : sprites[name];
            Sprite legSprite = sprites.TryGetValue($"{name}_Leg", out Sprite lSp) && lSp != null ? lSp : sprites[name];

            GameObject legBack = new GameObject("LegBackPivot");
            legBack.transform.SetParent(visual.transform);
            legBack.transform.localPosition = new Vector3(0.05f, hipY, 0f);
            SpriteRenderer legBackSr = legBack.AddComponent<SpriteRenderer>();
            legBackSr.sprite = legSprite;
            legBackSr.color = new Color(0.72f, 0.72f, 0.76f, 1f);
            legBackSr.sortingOrder = 7;
            if (_litSpriteMat != null) legBackSr.sharedMaterial = _litSpriteMat;

            GameObject torso = new GameObject("Torso");
            torso.transform.SetParent(visual.transform);
            torso.transform.localPosition = new Vector3(0f, torsoY, 0f);
            SpriteRenderer sr = torso.AddComponent<SpriteRenderer>();
            sr.sprite = torsoSprite;
            sr.sortingOrder = 9;
            if (_litSpriteMat != null) sr.sharedMaterial = _litSpriteMat;

            GameObject legFront = new GameObject("LegFrontPivot");
            legFront.transform.SetParent(visual.transform);
            legFront.transform.localPosition = new Vector3(-0.04f, hipY, 0f);
            SpriteRenderer legFrontSr = legFront.AddComponent<SpriteRenderer>();
            legFrontSr.sprite = legSprite;
            legFrontSr.sortingOrder = 8;
            if (_litSpriteMat != null) legFrontSr.sharedMaterial = _litSpriteMat;

            GameObject armPivot = new GameObject("AttackArmPivot");
            armPivot.transform.SetParent(visual.transform);
            armPivot.transform.localPosition = new Vector3(0.05f, torsoY + 0.05f, 0f);
            SpriteRenderer armSr = armPivot.AddComponent<SpriteRenderer>();
            armSr.sprite = sprites.TryGetValue($"{name}_Arm", out Sprite armSp) && armSp != null ? armSp : torsoSprite;
            armSr.sortingOrder = 10;
            if (_litSpriteMat != null) armSr.sharedMaterial = _litSpriteMat;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 2.6f;

            // Main physics collider
            BoxCollider2D physCol = go.AddComponent<BoxCollider2D>();
            physCol.size = bodySize;

            T enemy = go.AddComponent<T>();
            SerializedObject soEnemy = new SerializedObject(enemy);
            soEnemy.FindProperty("spriteRenderer").objectReferenceValue = sr;
            soEnemy.FindProperty("visualTransform").objectReferenceValue = visual.transform;
            if (sprites.TryGetValue("ScrapDrop", out Sprite dropSp) && dropSp != null)
            {
                soEnemy.FindProperty("lootDropSprite").objectReferenceValue = dropSp;
            }
            soEnemy.ApplyModifiedPropertiesWithoutUndo();

            EnemyProceduralAnimator eAnim = go.AddComponent<EnemyProceduralAnimator>();
            eAnim.BindRig(visual.transform, torso.transform, legFront.transform, legBack.transform, armPivot.transform);

            if (sprites.TryGetValue("SoundRippleRing", out Sprite rippleSp) && rippleSp != null)
            {
                go.AddComponent<SoundRippleIndicator>().Configure(rippleSp);
            }

            // Body hitbox trigger
            GameObject bodyHit = new GameObject("BodyHitbox");
            bodyHit.transform.SetParent(go.transform);
            bodyHit.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            BoxCollider2D bodyCol = bodyHit.AddComponent<BoxCollider2D>();
            bodyCol.isTrigger = true;
            bodyCol.size = new Vector2(bodySize.x * 0.9f, bodySize.y * 0.65f);
            EnemyHitZone bodyZone = bodyHit.AddComponent<EnemyHitZone>();
            bodyZone.Configure(enemy, false);

            // Head hitbox trigger for Headshots
            GameObject headHit = new GameObject("HeadHitbox");
            headHit.transform.SetParent(go.transform);
            headHit.transform.localPosition = headOffset;
            CircleCollider2D headCol = headHit.AddComponent<CircleCollider2D>();
            headCol.isTrigger = true;
            headCol.radius = bodySize.x * 0.34f;
            EnemyHitZone headZone = headHit.AddComponent<EnemyHitZone>();
            headZone.Configure(enemy, true);

            string path = $"Assets/Prefabs/Enemies/{name}.prefab";
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return saved;
        }

        private static void BuildMainMenuScene(Dictionary<string, Sprite> sprites)
        {
            Sprite whiteSprite = sprites["WhiteSquare"];
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.028f, 0.045f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // AudioManager for dark horror ambience + button hover/click SFX (DontDestroyOnLoad across scenes)
            GameObject audioGo = new GameObject("AudioManager");
            audioGo.AddComponent<AudioManager>();

            // Global Light 2D so MainMenuAtmosphereController tints sprites directly from dark silhouette to bright lightning
            GameObject gLightGo = new GameObject("MenuGlobalLight2D");
            Light2D gLight = gLightGo.AddComponent<Light2D>();
            gLight.lightType = Light2D.LightType.Global;
            gLight.color = Color.white;
            gLight.intensity = 1.0f;

            // Right-Side Interactive Atmospheric Diorama
            GameObject atmoGo = new GameObject("MenuAtmosphere");
            MainMenuAtmosphereController atmo = atmoGo.AddComponent<MainMenuAtmosphereController>();

            GameObject parallaxGo = new GameObject("MenuDioramaLayer");
            parallaxGo.transform.SetParent(atmoGo.transform, false);

            SpriteRenderer bgSr = null;
            if (sprites.TryGetValue("Chapter1_BG", out Sprite bgSp) && bgSp != null)
            {
                GameObject bgGo = CreateSimpleSpriteObj("MenuBackdropCity", parallaxGo.transform, bgSp, new Vector3(1.6f, 0.4f, 0f), -5);
                bgGo.transform.localScale = new Vector3(1.16f, 1.16f, 1f);
                bgSr = bgGo.GetComponent<SpriteRenderer>();
                bgSr.color = new Color(0.08f, 0.10f, 0.14f, 1f);
            }

            CreateBlock("MenuStreetFloor", atmoGo.transform, sprites["TileGround"], new Vector3(2f, -4.42f, 0f), new Vector2(24f, 2f), "Default", new Color(0.035f, 0.04f, 0.055f, 1f), 2);

            // Full-width seamless chain-link fence spanning across the entire screen
            var stormLitProps = new List<SpriteRenderer>();
            const float fenceCenterX = 2.35f;
            const float fenceSpan = 7.069f; // 288px post-to-post at 44ppu * 1.08 scale

            if (sprites.TryGetValue("MenuFencePlain", out Sprite fencePlainSp) && fencePlainSp != null)
            {
                GameObject fenceLeft = CreateSimpleSpriteObj("MenuFenceLeft", parallaxGo.transform, fencePlainSp, new Vector3(fenceCenterX - fenceSpan, -3.45f, 0f), 0);
                fenceLeft.transform.localScale = new Vector3(1.08f, 1.08f, 1f);
                stormLitProps.Add(fenceLeft.GetComponent<SpriteRenderer>());

                GameObject fenceRight = CreateSimpleSpriteObj("MenuFenceRight", parallaxGo.transform, fencePlainSp, new Vector3(fenceCenterX + fenceSpan, -3.45f, 0f), 0);
                fenceRight.transform.localScale = new Vector3(1.08f, 1.08f, 1f);
                stormLitProps.Add(fenceRight.GetComponent<SpriteRenderer>());
            }

            if (sprites.TryGetValue("MenuFenceSign", out Sprite fenceSp) && fenceSp != null)
            {
                GameObject fenceGo = CreateSimpleSpriteObj("MenuFenceSign", parallaxGo.transform, fenceSp, new Vector3(fenceCenterX, -3.45f, 0f), 0);
                fenceGo.transform.localScale = new Vector3(1.08f, 1.08f, 1f);
                stormLitProps.Add(fenceGo.GetComponent<SpriteRenderer>());
            }

            // Unlit streetlamp prop (no light cone)
            if (sprites.TryGetValue("MenuStreetlamp", out Sprite lampSp) && lampSp != null)
            {
                GameObject lampGo = CreateSimpleSpriteObj("MenuStreetlamp", atmoGo.transform, lampSp, new Vector3(7.35f, -3.45f, 0f), 10);
                lampGo.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                stormLitProps.Add(lampGo.GetComponent<SpriteRenderer>());
            }

            var rigs = new List<MainMenuAtmosphereController.MenuZombieRig>
            {
                SpawnMenuZombieSilhouette("MenuWalker_1", atmoGo.transform, sprites, whiteSprite, "Walker", new Vector3(1.2f, -2.65f, 0f), 1.12f, 0.42f, 0.2f, -5.8f, 10.4f),
                SpawnMenuZombieSilhouette("MenuRunner_1", atmoGo.transform, sprites, whiteSprite, "Runner", new Vector3(3.8f, -2.70f, 0f), 1.08f, 0.78f, 2.1f, -5.8f, 10.4f),
                SpawnMenuZombieSilhouette("MenuWalker_2", atmoGo.transform, sprites, whiteSprite, "Walker", new Vector3(6.6f, -2.65f, 0f), 1.05f, 0.36f, 4.0f, -5.8f, 10.4f),
                SpawnMenuZombieSilhouette("MenuBrute_1", atmoGo.transform, sprites, whiteSprite, "Brute", new Vector3(8.9f, -2.35f, 0f), 1.06f, 0.30f, 1.1f, -5.8f, 10.4f)
            };
            atmo.Configure(bgSr, cam, rigs, parallaxGo.transform, stormLitProps);

            CreateEventSystem();

            GameObject canvasGo = CreateCanvas("MainMenuCanvas");
            MainMenuController mmc = canvasGo.AddComponent<MainMenuController>();

            // Left Dark Gradient Sidebar Backdrop blending smoothly into the rainy night city
            GameObject leftPanel = CreatePanel(canvasGo.transform, "LeftMenuColumn", new Vector2(760f, 1080f), whiteSprite, new Vector2(0.198f, 0.5f));
            Image leftBg = leftPanel.GetComponent<Image>();
            if (sprites.TryGetValue("SidebarGradient", out Sprite gradSp) && gradSp != null)
            {
                leftBg.sprite = gradSp;
                leftBg.color = Color.white;
            }
            else
            {
                leftBg.color = new Color(0.025f, 0.03f, 0.045f, 0.88f);
            }

            // Large Distressed Pixel-Art Title Logo (already includes subtitle inside PNG)
            if (sprites.TryGetValue("MenuTitleLogo", out Sprite logoSp) && logoSp != null)
            {
                GameObject logoGo = new GameObject("MenuTitleLogo");
                logoGo.transform.SetParent(canvasGo.transform, false);
                RectTransform logoRt = logoGo.AddComponent<RectTransform>();
                logoRt.anchorMin = new Vector2(0.228f, 0.80f);
                logoRt.anchorMax = new Vector2(0.228f, 0.80f);
                logoRt.pivot = new Vector2(0.5f, 0.5f);
                logoRt.sizeDelta = new Vector2(680f, 204f);
                Image logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite = logoSp;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
            }
            else
            {
                CreateText(canvasGo.transform, "TitleLine1", "QUARANTINE", 56, TextAnchor.MiddleLeft,
                    new Color(0.92f, 0.94f, 0.97f), new Vector2(0.19f, 0.86f), new Vector2(540f, 68f));
                CreateText(canvasGo.transform, "TitleLine2", "BREACH", 64, TextAnchor.MiddleLeft,
                    new Color(0.86f, 0.14f, 0.14f), new Vector2(0.19f, 0.79f), new Vector2(540f, 74f));
                CreateText(canvasGo.transform, "Subtitle", "2D SURVIVAL HORROR  •  CHAPTER 1", 15, TextAnchor.MiddleLeft,
                    new Color(0.62f, 0.67f, 0.74f), new Vector2(0.192f, 0.708f), new Vector2(520f, 28f));
            }

            // Shared Animated Bloody Knife Pointer tracking focused/hovered button
            RectTransform knifePointerRt = null;
            if (sprites.TryGetValue("MenuKnifePointer", out Sprite knifeSp) && knifeSp != null)
            {
                GameObject knifeGo = new GameObject("MenuKnifePointer");
                knifeGo.transform.SetParent(canvasGo.transform, false);
                knifePointerRt = knifeGo.AddComponent<RectTransform>();
                knifePointerRt.anchorMin = new Vector2(0.5f, 0.5f);
                knifePointerRt.anchorMax = new Vector2(0.5f, 0.5f);
                knifePointerRt.pivot = new Vector2(1f, 0.5f);
                knifePointerRt.sizeDelta = new Vector2(68f, 34f);
                Image knifeImg = knifeGo.AddComponent<Image>();
                knifeImg.sprite = knifeSp;
                knifeImg.preserveAspect = true;
                knifeImg.raycastTarget = false;
            }

            // Large Interactive Left-Aligned Menu Buttons
            float btnX = 0.165f;
            Vector2 bigBtnSize = new Vector2(420f, 54f);
            sprites.TryGetValue("MenuBulletIcon", out Sprite bulletIconSp);

            Button contBtn = CreateInteractiveLeftButton(canvasGo.transform, "ContinueBtn", "Continue", new Vector2(btnX, 0.60f), bigBtnSize, 20, whiteSprite, null, knifePointerRt, false, out Text contText);
            Button newBtn = CreateInteractiveLeftButton(canvasGo.transform, "NewGameBtn", "New Game", new Vector2(btnX, 0.515f), bigBtnSize, 22, whiteSprite, null, knifePointerRt, true, out _);
            Button loadBtn = CreateInteractiveLeftButton(canvasGo.transform, "LoadBtn", "Load", new Vector2(btnX, 0.43f), bigBtnSize, 22, whiteSprite, null, knifePointerRt, false, out _);
            Button optBtn = CreateInteractiveLeftButton(canvasGo.transform, "OptionsBtn", "Options", new Vector2(btnX, 0.345f), bigBtnSize, 22, whiteSprite, null, knifePointerRt, false, out _);
            Button credBtn = CreateInteractiveLeftButton(canvasGo.transform, "CreditsBtn", "Credits", new Vector2(btnX, 0.26f), bigBtnSize, 22, whiteSprite, bulletIconSp, knifePointerRt, false, out _);
            Button exitBtn = CreateInteractiveLeftButton(canvasGo.transform, "ExitBtn", "Exit", new Vector2(btnX, 0.175f), bigBtnSize, 22, whiteSprite, null, knifePointerRt, false, out _);

            if (knifePointerRt != null) knifePointerRt.SetAsLastSibling();

            UnityEventTools.AddPersistentListener(contBtn.onClick, mmc.OnClickContinue);
            UnityEventTools.AddPersistentListener(newBtn.onClick, mmc.OnClickNewGame);
            UnityEventTools.AddPersistentListener(loadBtn.onClick, mmc.OnClickLoad);
            UnityEventTools.AddPersistentListener(optBtn.onClick, mmc.OnClickOptions);
            UnityEventTools.AddPersistentListener(credBtn.onClick, mmc.OnClickCredits);
            UnityEventTools.AddPersistentListener(exitBtn.onClick, mmc.OnClickExit);

            // Slot Select Panel
            GameObject slotPanel = CreatePanel(canvasGo.transform, "SlotSelectPanel", new Vector2(660f, 390f), whiteSprite);
            Text slotTitle = CreateText(slotPanel.transform, "SlotTitle", "SELECT SAVE SLOT", 24, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.86f), new Vector2(580f, 44f));

            Text[] slotTexts = new Text[3];
            Button[] slotBtns = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int slotNum = i + 1;
                slotBtns[i] = CreateButton(slotPanel.transform, $"Slot{slotNum}Btn", $"Slot {slotNum}", new Vector2(0.5f, 0.66f - i * 0.18f), new Vector2(580f, 48f), out slotTexts[i]);
                UnityEventTools.AddIntPersistentListener(slotBtns[i].onClick, mmc.OnSelectSlot, slotNum);
            }
            Button slotBack = CreateButton(slotPanel.transform, "SlotBackBtn", "Back", new Vector2(0.5f, 0.12f), new Vector2(180f, 38f), out _);
            UnityEventTools.AddPersistentListener(slotBack.onClick, mmc.CloseAllSubPanels);

            // Overwrite Confirm Panel
            GameObject overwritePanel = CreatePanel(canvasGo.transform, "OverwriteConfirmPanel", new Vector2(480f, 220f), whiteSprite);
            Text overwriteTxt = CreateText(overwritePanel.transform, "OverwriteText", "Overwrite existing save?", 20, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.66f), new Vector2(420f, 80f));
            Button ovYes = CreateButton(overwritePanel.transform, "YesBtn", "Yes, Overwrite", new Vector2(0.32f, 0.25f), new Vector2(160f, 40f), out _);
            Button ovNo = CreateButton(overwritePanel.transform, "NoBtn", "Cancel", new Vector2(0.68f, 0.25f), new Vector2(160f, 40f), out _);
            UnityEventTools.AddPersistentListener(ovYes.onClick, mmc.OnConfirmOverwriteYes);
            UnityEventTools.AddPersistentListener(ovNo.onClick, mmc.OnConfirmOverwriteNo);

            // Options / Key Bindings Panel
            KeyBindingOptionsUI optionsUI = BuildKeyBindingOptionsPanel(canvasGo.transform, whiteSprite, mmc.CloseAllSubPanels);

            // Credits Panel (PRD Section 1)
            GameObject creditsPanel = CreatePanel(canvasGo.transform, "CreditsPanel", new Vector2(640f, 400f), whiteSprite);
            CreateText(creditsPanel.transform, "CreditsTitle", "CREDITS — KELOMPOK 3", 24, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.3f, 0.3f), new Vector2(0.5f, 0.86f), new Vector2(560f, 40f));
            CreateText(creditsPanel.transform, "CreditsBody",
                "1. Rayhan Fadhlurrahman (24523223)\n" +
                "2. Naila Reyhantyas Nurkhalisha (24523050)\n" +
                "3. Farrel Risqullah Andisa Nugraha (24523094)\n" +
                "4. Aditya Muhammad (24523107)\n\n" +
                "Engine: Unity 6 (URP 2D + New Input System)\n" +
                "Audio: Procedural Placeholder SFX (Replaceable in AudioManager)",
                17, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), new Vector2(580f, 220f));
            Button credBack = CreateButton(creditsPanel.transform, "CreditsBackBtn", "Back", new Vector2(0.5f, 0.12f), new Vector2(180f, 38f), out _);
            UnityEventTools.AddPersistentListener(credBack.onClick, mmc.CloseAllSubPanels);

            // Exit Confirm Panel (PRD 13.1)
            GameObject exitPanel = CreatePanel(canvasGo.transform, "ExitConfirmPanel", new Vector2(460f, 200f), whiteSprite);
            CreateText(exitPanel.transform, "ExitMsg", "Are you sure you want to exit the game?", 20, TextAnchor.MiddleCenter,
                Color.white, new Vector2(0.5f, 0.65f), new Vector2(420f, 64f));
            Button exYes = CreateButton(exitPanel.transform, "ExitYesBtn", "Yes", new Vector2(0.33f, 0.25f), new Vector2(140f, 40f), out _);
            Button exNo = CreateButton(exitPanel.transform, "ExitNoBtn", "No", new Vector2(0.67f, 0.25f), new Vector2(140f, 40f), out _);
            UnityEventTools.AddPersistentListener(exYes.onClick, mmc.OnConfirmExitYes);
            UnityEventTools.AddPersistentListener(exNo.onClick, mmc.CloseAllSubPanels);

            mmc.BindUI(contBtn, contText, slotPanel, slotTitle, slotTexts, slotBtns, overwritePanel, overwriteTxt, optionsUI, creditsPanel, exitPanel);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static MainMenuAtmosphereController.MenuZombieRig SpawnMenuZombieSilhouette(
            string name,
            Transform parent,
            Dictionary<string, Sprite> sprites,
            Sprite whiteSprite,
            string kind,
            Vector3 pos,
            float scale,
            float speed,
            float phaseOffset,
            float minX,
            float maxX)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.position = pos;
            // Face left toward the menu column
            root.transform.localScale = new Vector3(-scale, scale, 1f);

            float torsoY = kind == "Walker" ? 0.30f : 0.25f;
            float hipY = kind == "Brute" ? -0.22f : (kind == "Runner" ? -0.14f : -0.11f);
            float eyeY = kind == "Brute" ? 0.34f : 0.25f;

            Sprite torsoSp = sprites[$"{kind}_Torso"];
            Sprite legSp = sprites[$"{kind}_Leg"];
            Sprite armSp = sprites[$"{kind}_Arm"];

            GameObject legBack = CreateSimpleSpriteObj("LegBackPivot", root.transform, legSp, new Vector3(0.05f, hipY, 0f), 3);
            GameObject torso = CreateSimpleSpriteObj("Torso", root.transform, torsoSp, new Vector3(0f, torsoY, 0f), 5);
            GameObject legFront = CreateSimpleSpriteObj("LegFrontPivot", root.transform, legSp, new Vector3(-0.04f, hipY, 0f), 4);
            GameObject arm = CreateSimpleSpriteObj("AttackArmPivot", root.transform, armSp, new Vector3(0.05f, torsoY + 0.05f, 0f), 6);

            // Glowing eerie zombie eye dots attached to torso so they track head tilt and glow through darkness
            if (whiteSprite != null)
            {
                GameObject eyeL = CreateSimpleSpriteObj("EyeLeft", torso.transform, whiteSprite, new Vector3(0.06f, eyeY, 0f), 8);
                eyeL.transform.localScale = new Vector3(0.036f, 0.032f, 1f);
                GameObject eyeR = CreateSimpleSpriteObj("EyeRight", torso.transform, whiteSprite, new Vector3(0.13f, eyeY - 0.01f, 0f), 8);
                eyeR.transform.localScale = new Vector3(0.034f, 0.030f, 1f);
            }

            return new MainMenuAtmosphereController.MenuZombieRig
            {
                root = root.transform,
                torso = torso.transform,
                legFront = legFront.transform,
                legBack = legBack.transform,
                arm = arm.transform,
                speed = speed,
                phaseOffset = phaseOffset,
                minX = minX,
                maxX = maxX
            };
        }

        private static void BuildChapter1Scene(
            Dictionary<string, Sprite> sprites,
            GameObject playerPrefab,
            GameObject walkerPrefab,
            GameObject runnerPrefab,
            GameObject brutePrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // GameManager
            GameObject gmGo = new GameObject("GameManager");
            gmGo.AddComponent<GameManager>();

            // Camera (starts focused on Far-Left Forest Emergence)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(-24.5f, 0.2f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5.2f;
            camGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            CameraFollow2D follow = camGo.AddComponent<CameraFollow2D>();

            // Moody Desaturated Charcoal/Slate Survival Post-Processing (ColorAdjustments, Vignette, Grain, Bloom)
            CreatePostProcessVolume(camGo.transform.parent);

            // Dark Survival Horror Global Light 2D (deep shadows contrasted by lanterns, flashlight & cutaway bulbs)
            GameObject globalLightGo = new GameObject("Global Light 2D");
            Light2D globalLight = globalLightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.52f, 0.58f, 0.72f, 1f);
            globalLight.intensity = 0.06f;

            // Player Spawn inside the dark perimeter forest -> intro walks out onto main road
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(-27.0f, -1.5f, 0f);
            follow.SetTarget(player.transform);

            // Opening walk-out-of-forest cutscene controller
            gmGo.AddComponent<Chapter1IntroController>();

            // 3-Layer Infinite Parallax Outdoor Background
            GameObject envRoot = new GameObject("Environment");
            GameObject parallaxRoot = new GameObject("ParallaxBackground");
            parallaxRoot.transform.SetParent(envRoot.transform);

            if (sprites.TryGetValue("Chapter1_BG", out Sprite bgSprite) && bgSprite != null)
            {
                CreateParallaxBand("Parallax_CitySky", parallaxRoot.transform, camGo.transform, bgSprite,
                    -20f, 3.0f, 20f, 1, new Vector2(0.76f, 0.36f), 1.0f, new Color(0.78f, 0.84f, 0.94f, 1f), -18);
            }
            if (sprites.TryGetValue("MidRuins", out Sprite ruinsSprite) && ruinsSprite != null)
            {
                CreateParallaxBand("Parallax_MidRuins", parallaxRoot.transform, camGo.transform, ruinsSprite,
                    -20f, -2.55f, 20f, 1, new Vector2(0.48f, 0.18f), 1.0f, new Color(0.42f, 0.46f, 0.54f, 0.95f), -12);
            }
            if (sprites.TryGetValue("MenuFencePlain", out Sprite fenceBgSp) && fenceBgSp != null)
            {
                CreateParallaxBand("Parallax_NearFence", parallaxRoot.transform, camGo.transform, fenceBgSp,
                    -20f, -2.52f, 7.069f, 2, new Vector2(0.24f, 0.08f), 1.08f, new Color(0.36f, 0.40f, 0.46f, 0.92f), -7);
            }

            // Full-coverage solid soil/earth floor filling entire bottom screen area (zero void below floor)
            CreateBlock("StreetFloor", envRoot.transform, sprites["TileGround"], new Vector3(62f, -3.5f, 0f), new Vector2(204f, 2f), "Ground", new Color(0.55f, 0.55f, 0.6f));
            CreateBlock("ForestSoilFloor", envRoot.transform, sprites["SoilSubfloor"], new Vector3(-30.5f, -3.48f, 0f), new Vector2(20f, 2f), "Default", new Color(0.75f, 0.78f, 0.72f), 1);
            CreateBlock("UndergroundEarth", envRoot.transform, sprites["SoilSubfloor"], new Vector3(110f, -10.5f, 0f), new Vector2(350f, 12f), "Default", new Color(0.88f, 0.85f, 0.82f), 1);

            // Invisible left forest blocker (no ugly brick wall at far left — tall forest trees provide the visual boundary)
            GameObject leftColGo = new GameObject("LeftBoundary");
            leftColGo.transform.SetParent(envRoot.transform);
            leftColGo.transform.position = new Vector3(-31.5f, 2f, 0f);
            int leftGroundLayer = LayerMask.NameToLayer("Ground");
            if (leftGroundLayer >= 0) leftColGo.layer = leftGroundLayer;
            leftColGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 14f);

            // Hidden right safety wall behind the collapsed ruins
            GameObject rightColGo = new GameObject("RightBoundary");
            rightColGo.transform.SetParent(envRoot.transform);
            rightColGo.transform.position = new Vector3(159.5f, 2f, 0f);
            if (leftGroundLayer >= 0) rightColGo.layer = leftGroundLayer;
            rightColGo.AddComponent<BoxCollider2D>().size = new Vector2(1f, 14f);

            // Far-Left Perimeter Forest (x = -38 to -20.5) where Arya emerges from, anchored by tall towering trees at left edge
            if (sprites.TryGetValue("ForestTree", out Sprite treeSp) && treeSp != null)
            {
                float[] boundaryTallXs = { -35.8f, -33.6f, -31.8f, -30.2f };
                float[] boundaryScales = { 2.35f, 2.15f, 2.45f, 2.05f };
                for (int i = 0; i < boundaryTallXs.Length; i++)
                {
                    GameObject tallTree = CreateSimpleSpriteObj($"ForestBoundaryTallTree_{i}", envRoot.transform, treeSp, new Vector3(boundaryTallXs[i], -2.5f, 0f), (i % 2 == 0) ? 13 : -2);
                    tallTree.transform.localScale = new Vector3(boundaryScales[i], boundaryScales[i] * 1.15f, 1f);
                    tallTree.GetComponent<SpriteRenderer>().color = new Color(0.24f, 0.30f, 0.26f, 1f);
                }

                float[] backTreeXs = { -28f, -25.2f, -22.5f };
                for (int i = 0; i < backTreeXs.Length; i++)
                {
                    GameObject bt = CreateSimpleSpriteObj($"ForestBackTree_{i}", envRoot.transform, treeSp, new Vector3(backTreeXs[i], -2.5f, 0f), -4);
                    float s = 1.12f + (i % 3) * 0.14f;
                    bt.transform.localScale = new Vector3(s, s, 1f);
                    bt.GetComponent<SpriteRenderer>().color = new Color(0.32f, 0.38f, 0.34f, 1f);
                }

                float[] frontTreeXs = { -28.6f, -24.8f, -21.4f };
                for (int i = 0; i < frontTreeXs.Length; i++)
                {
                    GameObject ft = CreateSimpleSpriteObj($"ForestFrontTree_{i}", envRoot.transform, treeSp, new Vector3(frontTreeXs[i], -2.5f, 0f), 12);
                    float s = 0.96f + (i % 2) * 0.18f;
                    ft.transform.localScale = new Vector3(s, s, 1f);
                    ft.GetComponent<SpriteRenderer>().color = new Color(0.45f, 0.50f, 0.46f, 1f);
                }
            }
            CreateStreetLamp("ForestMoonLight", envRoot.transform, new Vector3(-25.5f, 2.2f, 0f), new Color(0.42f, 0.58f, 0.80f, 1f), 0.72f, 8.0f);

            // Atmospheric Streetlamps with physical StreetPole sprites & flickering grid lights
            var streetLampLights = new List<Light2D>();
            var fireBarrelLights = new List<Light2D>();
            var fireBarrelPositions = new List<Vector3>();

            float[] lampXs = { -20f, 12f, 27f, 52.5f, 77f, 104f, 127f, 145f };
            for (int i = 0; i < lampXs.Length; i++)
            {
                if (sprites.TryGetValue("StreetPole", out Sprite poleSp) && poleSp != null)
                {
                    CreateSimpleSpriteObj($"StreetPole_{i}", envRoot.transform, poleSp, new Vector3(lampXs[i], -2.5f, 0f), -1);
                }
                Light2D lampL = CreateStreetLamp($"StreetLamp_{i}", envRoot.transform, new Vector3(lampXs[i] - 0.35f, 1.45f, 0f),
                    new Color(0.88f, 0.74f, 0.54f, 1f), 0.78f, 6.0f);
                streetLampLights.Add(lampL);
            }

            // =========================================================================
            // ZONE 1: EVACUATION STREET (x = -24 to +12) — Platforming, Clues, Wreckage
            // =========================================================================
            // Clear path where Arya emerges from the forest (-27 -> -20.2) without blocking crates
            // Wrecked Sedan with walkable roof collider (no hiding spots in level)
            if (sprites.TryGetValue("WreckedCar", out Sprite carSp) && carSp != null)
            {
                GameObject car1 = CreateSimpleSpriteObj("WreckedCar_Start", envRoot.transform, carSp, new Vector3(-8f, -2.5f, 0f), 2);
                car1.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            }
            CreateOneWayPlatform("Platform_CarRoof", envRoot.transform, sprites["TileGround"], new Vector3(-8f, -0.85f, 0f), new Vector2(3.4f, 0.32f), new Color(0.45f, 0.5f, 0.55f, 0f));

            AddShadowCaster(CreateBlock("RuinedWall_1", envRoot.transform, sprites["TileGround"], new Vector3(-2f, -1.55f, 0f), new Vector2(1.1f, 1.9f), "Obstacle", new Color(0.4f, 0.38f, 0.38f)));
            CreateBlock("Platform_Scaffold1", envRoot.transform, sprites["TileGround"], new Vector3(1.5f, 0.5f, 0f), new Vector2(4f, 0.5f), "Ground", new Color(0.5f, 0.48f, 0.42f));
            CreateBlock("Platform_Scaffold2", envRoot.transform, sprites["TileGround"], new Vector3(7.5f, 2.0f, 0f), new Vector2(4.5f, 0.5f), "Ground", new Color(0.5f, 0.48f, 0.42f));

            CreateTableWithNote("TableNote_Briefing", envRoot.transform, sprites, new Vector3(-16.5f, -2.5f, 0f), "doc_1",
                "EVACUATION NOTICE — SECTOR 04",
                "Quarantine perimeter collapsed at 03:40.\nPatrol Squad fell back east toward the Guardhouse.\n\nIf the Guardhouse Door is locked, check the steel scaffolding above the ruined wall — spare key was stashed on the top platform.\nBeyond the Guardhouse, collapsed rubble & wrecked cars block the street — climb through Apartment Block A!",
                "HINT: Guardhouse Key is on top of the Eastern Scaffolding (Climb via Car Roof).");
            CreatePickup("Ammo_Street1", new Vector3(-7.8f, -0.1f, 0f), sprites["AmmoBox"], LootType.PistolAmmo, 12);
            CreatePickup("Key_Guardhouse", new Vector3(7.5f, 2.75f, 0f), sprites["KeyItem"], LootType.Key, 1, "GuardhouseKey",
                WeaponType.Pistol, "Picked up Guardhouse Key!", "Unlock the Guardhouse door to search for weapons.");

            // =========================================================================
            // ZONE 2A: GUARDHOUSE OUTPOST (x = +13 to +26.5) — In-Place Cutaway #1 (M4 Rifle)
            // =========================================================================
            CreateBarbedWireHazard("BarbedWireHazard_1", envRoot.transform, sprites["BarbedWire"], new Vector3(14f, -2.14f, 0f));
            CreateContainer("SupplyCrate_01", new Vector3(16.6f, -2.0f, 0f), sprites["LootSupplyCrate"], 12, 0, 20, 1);

            // In-Place Cutaway Guardhouse (x = 18.5..26.5, y = -2.50..+0.72)
            if (sprites.TryGetValue("CutawayRoomWall_Brick", out Sprite ghRoomSp) && ghRoomSp != null)
            {
                GameObject ghWall = CreateSimpleSpriteObj("GuardhouseCutawayWall", envRoot.transform, ghRoomSp, new Vector3(22.5f, -2.5f, 0f), -3);
                ghWall.transform.localScale = new Vector3(8.0f / 6.0f, 3.15f / 5.0f, 1f);
            }
            else
            {
                CreateBlock("GuardhouseCutawayWall", envRoot.transform, sprites["TileGround"], new Vector3(22.5f, -0.92f, 0f), new Vector2(8.0f, 3.15f), "Default", new Color(0.16f, 0.17f, 0.20f), -3);
            }
            AddShadowCaster(CreateBlock("GuardhouseRoof", envRoot.transform, sprites["TileGround"], new Vector3(22.5f, 0.72f, 0f), new Vector2(8.3f, 0.36f), "Ground", new Color(0.24f, 0.24f, 0.28f), 3));
            AddShadowCaster(CreateBlock("GuardhouseWallL_Upper", envRoot.transform, sprites["TileGround"], new Vector3(18.6f, 0.09f, 0f), new Vector2(0.35f, 0.94f), "Ground", new Color(0.28f, 0.29f, 0.32f), 3));
            AddShadowCaster(CreateBlock("GuardhouseWallR_Upper", envRoot.transform, sprites["TileGround"], new Vector3(26.4f, 0.09f, 0f), new Vector2(0.35f, 0.94f), "Ground", new Color(0.28f, 0.29f, 0.32f), 3));

            CreateDoorBarrier("GuardhouseDoor_Left", "GuardhouseDoor", envRoot.transform, sprites, new Vector3(18.6f, -2.5f, 0f), true, "GuardhouseKey");
            CreateDoorBarrier("GuardhouseDoor_Right", "GuardhouseExitDoor", envRoot.transform, sprites, new Vector3(26.4f, -2.5f, 0f), false, "");
            CreateHangingBulb("GuardhouseBulb", envRoot.transform, sprites, new Vector3(22.5f, 0.54f, 0f), new Color(1f, 0.84f, 0.58f, 1f), 1.12f, 7.2f, streetLampLights);

            if (sprites.TryGetValue("BrokenBookshelf", out Sprite shelfSp) && shelfSp != null)
            {
                CreateSimpleSpriteObj("GuardhouseBookshelf", envRoot.transform, shelfSp, new Vector3(20.3f, -2.5f, 0f), 1);
            }
            CreatePickup("Unlock_M4", new Vector3(21.4f, -2.0f, 0f), sprites["M4"] != null ? sprites["M4"] : sprites["Weapon"], LootType.WeaponUnlock, 30, "m4",
                WeaponType.AssaultRifle, "Recovered M4 Assault Rifle!", "Street ahead is blocked by rubble — enter Apartment Block A and cross the rooftops.");
            CreateTableWithNote("TableNote_Guardhouse", envRoot.transform, sprites, new Vector3(22.6f, -2.5f, 0f), "doc_2",
                "GUARDHOUSE DUTY LOG — BLOCKADE",
                "Collapsed rubble and piled wrecked cars completely buried the eastern avenue ahead.\n\nTo bypass the wreckage:\n1. Enter Apartment Block A right ahead.\n2. Climb the interior stairwell to the Roof Exit.\n3. Cross the wooden plank bridge to Building B and descend the fire escape.",
                "HINT: Bypass Car & Rubble Blockade via Apartment Block A -> Rooftop Plank Bridge!");
            CreatePickup("Ammo_Rifle_01", new Vector3(24.1f, -2.0f, 0f), sprites["AmmoBox"], LootType.RifleAmmo, 30);
            CreatePickup("Medkit_Guardhouse", new Vector3(25.2f, -2.0f, 0f), sprites["Medkit"], LootType.Medkit, 1);

            Sprite ghExtSp = sprites.TryGetValue("GuardhouseExterior", out Sprite ghe) ? ghe : sprites["TileGround"];
            CreateCutawayExteriorOverlay("GuardhouseFacade", envRoot.transform, ghExtSp, new Vector2(22.5f, -0.82f), new Vector2(8.3f, 3.38f), new Vector2(7.4f, 3.1f));

            // =========================================================================
            // ZONE 2B: CUTAWAY APARTMENT BLOCK A (x = +28.0..34.4) -> ROOFTOP PLANK BRIDGE -> BUILDING B (x = +34..+52)
            // =========================================================================
            Sprite bldgSp = sprites.TryGetValue("BuildingFacade", out Sprite bfSp) ? bfSp : sprites["TileGround"];
            Sprite bldgBSp = sprites.TryGetValue("BuildingFacadeB", out Sprite bbSp) && bbSp != null ? bbSp : bldgSp;
            if (bldgBSp != null)
            {
                GameObject bldgB = CreateSimpleSpriteObj("ApartmentBlockB_Facade", envRoot.transform, bldgBSp, new Vector3(43.5f, -2.5f, 0f), -2);
                bldgB.transform.localScale = new Vector3(1.0f, 0.85f, 1f);
            }

            // Impassable pile of collapsed rubble and stacked wrecked cars sealing the alley under the plank bridge
            if (sprites.TryGetValue("AlleyRubbleBlockade", out Sprite alleyRubbleSp) && alleyRubbleSp != null)
            {
                CreateSimpleSpriteObj("AlleyRubble_CarPile", envRoot.transform, alleyRubbleSp, new Vector3(37.25f, -2.5f, 0f), 5);
            }
            GameObject truckBlockCol = new GameObject("AlleyRubbleBlockerCollider");
            truckBlockCol.transform.SetParent(envRoot.transform);
            truckBlockCol.transform.position = new Vector3(37.25f, -0.15f, 0f);
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            if (obsLayer >= 0) truckBlockCol.layer = obsLayer;
            truckBlockCol.AddComponent<BoxCollider2D>().size = new Vector2(5.4f, 4.7f);

            // In-Place 2-Story Cutaway Apartment Block A (x = 28.0..34.4, y = -2.50..+2.45)
            if (sprites.TryGetValue("CutawayRoomWall_Brick", out Sprite aptWallSp) && aptWallSp != null)
            {
                GameObject bldgAWall = CreateSimpleSpriteObj("BldgACutawayWall", envRoot.transform, aptWallSp, new Vector3(31.2f, -2.5f, 0f), -3);
                bldgAWall.transform.localScale = new Vector3(6.4f / 6.0f, 4.95f / 5.0f, 1f);
            }
            else
            {
                CreateBlock("BldgACutawayWall", envRoot.transform, sprites["TileGround"], new Vector3(31.2f, 0.0f, 0f), new Vector2(6.4f, 5.0f), "Default", new Color(0.17f, 0.15f, 0.16f), -3);
            }
            AddShadowCaster(CreateBlock("BldgAWallL_Upper", envRoot.transform, sprites["TileGround"], new Vector3(28.15f, 1.04f, 0f), new Vector2(0.35f, 2.84f), "Ground", new Color(0.28f, 0.27f, 0.29f), 3));
            AddShadowCaster(CreateBlock("BldgAWallR_Solid", envRoot.transform, sprites["TileGround"], new Vector3(34.25f, -0.02f, 0f), new Vector2(0.38f, 4.95f), "Ground", new Color(0.28f, 0.27f, 0.29f), 3));
            CreateDoorBarrier("BldgA_StreetDoor", "Apartment A Entrance", envRoot.transform, sprites, new Vector3(28.15f, -2.5f, 0f), false, "");

            // Cutaway Stairs Floor 1 -> Floor 2 -> Roof Deck
            if (sprites.TryGetValue("InteriorStairs", out Sprite stairSp) && stairSp != null)
            {
                CreateSimpleSpriteObj("BldgA_StairsFloor1", envRoot.transform, stairSp, new Vector3(32.5f, -2.50f, 0f), -1);
                CreateSimpleSpriteObj("BldgA_StairsFloor2", envRoot.transform, stairSp, new Vector3(29.8f, 0.18f, 0f), -1);
            }
            CreateOneWayPlatform("BldgA_StairStep1", envRoot.transform, sprites["TileGround"], new Vector3(31.8f, -1.62f, 0f), new Vector2(1.4f, 0.18f), new Color(0.42f, 0.36f, 0.30f));
            CreateOneWayPlatform("BldgA_StairStep2", envRoot.transform, sprites["TileGround"], new Vector3(33.0f, -0.78f, 0f), new Vector2(1.4f, 0.18f), new Color(0.42f, 0.36f, 0.30f));
            CreateOneWayPlatform("BuildingA_Floor2", envRoot.transform, sprites["TileGround"], new Vector3(31.2f, 0.05f, 0f), new Vector2(5.9f, 0.26f), new Color(0.35f, 0.33f, 0.32f));
            CreateOneWayPlatform("BldgA_StairStep3", envRoot.transform, sprites["TileGround"], new Vector3(30.5f, 0.98f, 0f), new Vector2(1.4f, 0.18f), new Color(0.42f, 0.36f, 0.30f));
            CreateOneWayPlatform("BldgA_StairStep4", envRoot.transform, sprites["TileGround"], new Vector3(29.3f, 1.78f, 0f), new Vector2(1.4f, 0.18f), new Color(0.42f, 0.36f, 0.30f));

            CreateTableWithNote("TableNote_ApartmentLobby", envRoot.transform, sprites, new Vector3(29.6f, -2.5f, 0f), "doc_apt",
                "TENANT NOTE — ROOFTOP BRIDGE",
                "Infected overran the street! We nailed heavy timber planks from our roof across to the building next door.\n\nHeard the medical team carried the Eastern Tunnel Keycard into the Field Clinic past Safehouse 01.",
                "HINT: Climb Interior Stairs -> Rooftop Planks -> Safehouse -> Field Clinic.");
            if (sprites.TryGetValue("ShelterBed", out Sprite bedSp) && bedSp != null)
            {
                CreateSimpleSpriteObj("BldgA_Floor2Bed", envRoot.transform, bedSp, new Vector3(32.5f, 0.18f, 0f), 1);
            }
            CreatePickup("Ammo_Stairwell", new Vector3(31.0f, 0.65f, 0f), sprites["AmmoBox"], LootType.PistolAmmo, 12);

            CreateHangingBulb("BldgABulb_F1", envRoot.transform, sprites, new Vector3(30.6f, -0.08f, 0f), new Color(0.95f, 0.78f, 0.56f, 1f), 0.95f, 6.2f, streetLampLights);
            CreateHangingBulb("BldgABulb_F2", envRoot.transform, sprites, new Vector3(31.5f, 2.28f, 0f), new Color(0.86f, 0.90f, 1f, 1f), 1.0f, 6.5f, streetLampLights);

            // Brick/concrete rooftop stairwell bulkhead housing atop Roof Deck (cosmetic exit hatch)
            if (sprites.TryGetValue("RoofStairBulkhead", out Sprite bulkheadSp) && bulkheadSp != null)
            {
                CreateSimpleSpriteObj("ApartmentA_RoofBulkhead", envRoot.transform, bulkheadSp, new Vector3(29.5f, 2.60f, 0f), 0);
            }

            // Building A Roof Deck (One-Way Climbable + Shadow Caster) + Wooden Plank Bridge + Building B Roof Deck + Fire Escape Descent
            AddShadowCaster(CreateOneWayPlatform("BuildingA_RoofDeck", envRoot.transform, sprites["TileGround"], new Vector3(31.2f, 2.45f, 0f), new Vector2(6.5f, 0.34f), new Color(0.32f, 0.34f, 0.38f)));
            CreateCutawayExteriorOverlay("ApartmentBlockA_Facade", envRoot.transform, bldgSp, new Vector2(31.2f, 0.02f), new Vector2(6.6f, 5.10f), new Vector2(5.9f, 4.9f));

            GameObject plankGo = new GameObject("WoodenPlankBridge");
            plankGo.transform.SetParent(envRoot.transform);
            plankGo.transform.position = new Vector3(37.25f, 2.42f, 0f);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0) plankGo.layer = groundLayer;
            SpriteRenderer plankSr = plankGo.AddComponent<SpriteRenderer>();
            plankSr.sprite = sprites["WoodenPlankBridge"];
            plankSr.drawMode = SpriteDrawMode.Tiled;
            plankSr.size = new Vector2(6.8f, 0.42f);
            plankSr.sortingOrder = 4;
            if (_litSpriteMat != null) plankSr.sharedMaterial = _litSpriteMat;
            plankGo.AddComponent<BoxCollider2D>().size = new Vector2(6.8f, 0.36f);

            CreateOneWayPlatform("BuildingB_RoofDeck", envRoot.transform, sprites["TileGround"], new Vector3(43.5f, 2.45f, 0f), new Vector2(6.0f, 0.34f), new Color(0.32f, 0.34f, 0.38f));
            CreateOneWayPlatform("FireEscape_LedgeTop", envRoot.transform, sprites["TileGround"], new Vector3(47.9f, 1.05f, 0f), new Vector2(2.6f, 0.34f), new Color(0.35f, 0.38f, 0.42f));
            CreateOneWayPlatform("FireEscape_LedgeLow", envRoot.transform, sprites["TileGround"], new Vector3(49.4f, -0.65f, 0f), new Vector2(2.6f, 0.34f), new Color(0.35f, 0.38f, 0.42f));

            // Rooftop Props & Supplies atop Building B
            if (sprites.TryGetValue("RoofACUnit", out Sprite acSp) && acSp != null)
            {
                CreateSimpleSpriteObj("RoofACUnit_A", envRoot.transform, acSp, new Vector3(32.5f, 2.60f, 0f), 2);
                CreateSimpleSpriteObj("RoofACUnit_B", envRoot.transform, acSp, new Vector3(41.8f, 2.60f, 0f), 2);
            }
            CreateContainer("SupplyCrate_Rooftop", new Vector3(45.2f, 3.10f, 0f), sprites["LootSupplyCrate"], 0, 20, 25, 1);
            CreatePickup("Ammo_Rooftop", new Vector3(37.25f, 3.05f, 0f), sprites["AmmoBox"], LootType.RifleAmmo, 18);

            // =========================================================================
            // ZONE 3: SAFEHOUSE 01 (x = +55 to +69) — Rest, Save, Upgrade (Cutaway Shelter)
            // =========================================================================
            if (sprites.TryGetValue("CutawayRoomWall_Safehouse", out Sprite safeWallSp) && safeWallSp != null)
            {
                GameObject safeWallGo = CreateSimpleSpriteObj("SafehouseBackdrop", envRoot.transform, safeWallSp, new Vector3(62f, -2.5f, 0f), -3);
                safeWallGo.transform.localScale = new Vector3(13.0f / 8.0f, 5.2f / 5.0f, 1f);
            }
            else if (sprites.TryGetValue("SafehouseExterior", out Sprite safeExtSp) && safeExtSp != null)
            {
                GameObject safeExtGo = CreateSimpleSpriteObj("SafehouseBackdrop", envRoot.transform, safeExtSp, new Vector3(62f, -2.5f, 0f), -3);
                safeExtGo.transform.localScale = new Vector3(1.5f, 1.0f, 1f);
            }
            else
            {
                CreateBlock("SafehouseBackdrop", envRoot.transform, sprites["TileGround"], new Vector3(62f, 0.2f, 0f), new Vector2(13f, 5.2f), "Default", new Color(0.22f, 0.25f, 0.22f), -3);
            }
            AddShadowCaster(CreateBlock("SafehouseRoof", envRoot.transform, sprites["TileGround"], new Vector3(62f, 2.75f, 0f), new Vector2(13.4f, 0.42f), "Ground", new Color(0.24f, 0.26f, 0.25f), 3));

            if (bedSp != null) CreateSimpleSpriteObj("SafehouseBed", envRoot.transform, bedSp, new Vector3(56.6f, -2.5f, 0f), 2);
            if (shelfSp != null) CreateSimpleSpriteObj("SafehouseBookshelf", envRoot.transform, shelfSp, new Vector3(67.4f, -2.5f, 0f), 2);
            if (sprites.TryGetValue("HangingBulbLamp", out Sprite safeBulbSp) && safeBulbSp != null)
            {
                CreateSimpleSpriteObj("SafehouseBulb_L", envRoot.transform, safeBulbSp, new Vector3(58.8f, 2.54f, 0f), 4);
                CreateSimpleSpriteObj("SafehouseBulb_R", envRoot.transform, safeBulbSp, new Vector3(65.2f, 2.54f, 0f), 4);
            }

            GameObject safeLightGo = new GameObject("SafehouseLight2D");
            safeLightGo.transform.position = new Vector3(62f, 1.8f, 0f);
            Light2D safeLight = safeLightGo.AddComponent<Light2D>();
            safeLight.lightType = Light2D.LightType.Point;
            safeLight.color = new Color(1f, 0.85f, 0.55f, 1f);
            safeLight.intensity = 1.4f;
            safeLight.pointLightOuterRadius = 10f;
            safeLight.shadowsEnabled = true;
            safeLight.shadowIntensity = 0.78f;
            safeLight.enabled = false;

            GameObject genObj = CreateSimpleSpriteObj("SafehouseGenerator", envRoot.transform, sprites["Generator"], new Vector3(58.5f, -1.85f, 0f), 4);
            genObj.AddComponent<BoxCollider2D>().isTrigger = true;
            genObj.AddComponent<GeneratorCheckpoint>().Configure("Safehouse_01", new[] { safeLight });

            CreateContainer("SupplyCrate_Safehouse", new Vector3(61.5f, -2.0f, 0f), sprites["LootSupplyCrate"], 10, 15, 25, 1);

            GameObject benchObj = CreateSimpleSpriteObj("UpgradeWorkbench", envRoot.transform, sprites["Workbench"], new Vector3(65.5f, -2.0f, 0f), 4);
            benchObj.AddComponent<BoxCollider2D>().isTrigger = true;
            benchObj.AddComponent<UpgradeStation>();

            // =========================================================================
            // ZONE 4: OVERRUN BRIDGE & FIELD CLINIC (x = +73 to +118) — Enterable #2 (Shotgun + TunnelKey)
            // =========================================================================
            if (carSp != null)
            {
                GameObject car2 = CreateSimpleSpriteObj("WreckedCar_Bridge", envRoot.transform, carSp, new Vector3(79.5f, -2.5f, 0f), 2);
                car2.transform.localScale = new Vector3(1.45f, 1.45f, 1f);
            }
            CreateOneWayPlatform("Platform_BridgeCarRoof", envRoot.transform, sprites["TileGround"], new Vector3(79.5f, -0.9f, 0f), new Vector2(3.2f, 0.30f), new Color(0.45f, 0.5f, 0.55f, 0f));

            CreateBlock("Platform_Catwalk1", envRoot.transform, sprites["TileGround"], new Vector3(84.5f, -0.2f, 0f), new Vector2(4.2f, 0.5f), "Ground", new Color(0.46f, 0.45f, 0.42f));
            CreateBlock("Platform_Catwalk2", envRoot.transform, sprites["TileGround"], new Vector3(91f, 1.0f, 0f), new Vector2(4.8f, 0.5f), "Ground", new Color(0.46f, 0.45f, 0.42f));
            AddShadowCaster(CreateBlock("ClinicYardCoverWall", envRoot.transform, sprites["TileGround"], new Vector3(95.5f, -1.55f, 0f), new Vector2(1.1f, 1.9f), "Obstacle", new Color(0.38f, 0.38f, 0.42f)));
            CreateBarbedWireHazard("BarbedWireHazard_3", envRoot.transform, sprites["BarbedWire"], new Vector3(98.5f, -2.14f, 0f));

            CreatePickup("Ammo_Catwalk", new Vector3(91f, 1.75f, 0f), sprites["AmmoBox"], LootType.PistolAmmo, 16);
            CreateContainer("SupplyCrate_ClinicYard", new Vector3(100.1f, -2.0f, 0f), sprites["LootSupplyCrate"], 0, 20, 30, 1);

            // In-Place 2-Story Cutaway Field Clinic (x = 102.0..112.0, y = -2.50..+2.55)
            if (sprites.TryGetValue("CutawayRoomWall_Clinic", out Sprite clWallSp) && clWallSp != null)
            {
                GameObject clWall = CreateSimpleSpriteObj("ClinicCutawayWall", envRoot.transform, clWallSp, new Vector3(107f, -2.5f, 0f), -3);
                clWall.transform.localScale = new Vector3(10.0f / 8.0f, 5.05f / 5.0f, 1f);
            }
            else
            {
                CreateBlock("ClinicCutawayWall", envRoot.transform, sprites["TileGround"], new Vector3(107f, 0.0f, 0f), new Vector2(10.0f, 5.0f), "Default", new Color(0.15f, 0.19f, 0.19f), -3);
            }
            AddShadowCaster(CreateBlock("ClinicRoof", envRoot.transform, sprites["TileGround"], new Vector3(107f, 2.55f, 0f), new Vector2(10.3f, 0.38f), "Ground", new Color(0.24f, 0.28f, 0.29f), 3));
            AddShadowCaster(CreateBlock("ClinicWallL_Upper", envRoot.transform, sprites["TileGround"], new Vector3(102.15f, 1.04f, 0f), new Vector2(0.35f, 2.84f), "Ground", new Color(0.29f, 0.33f, 0.34f), 3));
            AddShadowCaster(CreateBlock("ClinicWallR_Upper", envRoot.transform, sprites["TileGround"], new Vector3(111.85f, 1.04f, 0f), new Vector2(0.35f, 2.84f), "Ground", new Color(0.29f, 0.33f, 0.34f), 3));

            CreateDoorBarrier("ClinicDoor_Left", "FieldClinicDoor", envRoot.transform, sprites, new Vector3(102.15f, -2.5f, 0f), false, "");
            CreateDoorBarrier("ClinicDoor_Right", "FieldClinicExitDoor", envRoot.transform, sprites, new Vector3(111.85f, -2.5f, 0f), false, "");

            // Floor 1 Clinic Triage + Interior Stairs to Loft
            CreateTableWithNote("TableNote_Clinic", envRoot.transform, sprites, new Vector3(104.2f, -2.5f, 0f), "doc_3",
                "EMERGENCY CLINIC REPORT",
                "SPECIMEN ALERT: Eastern highway collapsed under fallen building ruins — no exit above ground!\n\nA heavy Brute guards the Subway Tunnel Entrance just before the rubble.\nClimb to the Clinic Loft above for the Pump Shotgun and Tunnel Keycard.",
                "HINT: Grab the Tunnel Keycard on the Clinic Loft, defeat the Brute, and enter the Subway Tunnel!");
            if (sprites.TryGetValue("ClinicBed", out Sprite clBedSp) && clBedSp != null)
            {
                CreateSimpleSpriteObj("ClinicTriageBed", envRoot.transform, clBedSp, new Vector3(106.4f, -2.5f, 0f), 1);
            }
            CreatePickup("Medkit_Clinic", new Vector3(106.4f, -1.35f, 0f), sprites["Medkit"], LootType.Medkit, 1);

            if (stairSp != null)
            {
                CreateSimpleSpriteObj("Clinic_StairsFloor1", envRoot.transform, stairSp, new Vector3(110.0f, -2.50f, 0f), -1);
            }
            CreateOneWayPlatform("Clinic_StairStep1", envRoot.transform, sprites["TileGround"], new Vector3(109.7f, -1.35f, 0f), new Vector2(1.5f, 0.18f), new Color(0.40f, 0.42f, 0.44f));
            CreateOneWayPlatform("Clinic_Floor2Loft", envRoot.transform, sprites["TileGround"], new Vector3(106.4f, -0.15f, 0f), new Vector2(7.8f, 0.26f), new Color(0.32f, 0.36f, 0.37f));

            if (shelfSp != null)
            {
                CreateSimpleSpriteObj("ClinicLoftBookshelf", envRoot.transform, shelfSp, new Vector3(103.5f, -0.02f, 0f), 1);
            }
            CreatePickup("Unlock_Shotgun", new Vector3(105.0f, 0.50f, 0f), sprites["Shotgun"] != null ? sprites["Shotgun"] : sprites["Weapon"], LootType.WeaponUnlock, 12, "shotgun",
                WeaponType.Shotgun, "Recovered Pump Shotgun!", "Fight past the Brute guarding the Eastern Tunnel Gate.");
            CreatePickup("Ammo_Shotgun_01", new Vector3(106.9f, 0.50f, 0f), sprites["AmmoBox"], LootType.ShotgunAmmo, 12);
            CreatePickup("Key_Tunnel", new Vector3(108.8f, 0.50f, 0f), sprites["KeyItem"], LootType.Key, 1, "TunnelKey",
                WeaponType.Pistol, "Acquired Underground Tunnel Keycard!", "Unlock the Eastern Tunnel Gate at the end of the quarantine road.");

            CreateHangingBulb("ClinicBulb_F1", envRoot.transform, sprites, new Vector3(106.0f, -0.28f, 0f), new Color(0.76f, 0.96f, 0.88f, 1f), 1.05f, 7.2f, streetLampLights);
            CreateHangingBulb("ClinicBulb_Loft", envRoot.transform, sprites, new Vector3(106.5f, 2.36f, 0f), new Color(0.84f, 0.94f, 1f, 1f), 0.95f, 7.0f, streetLampLights);

            Sprite clExtSp = sprites.TryGetValue("ClinicExterior", out Sprite cle) ? cle : sprites["TileGround"];
            CreateCutawayExteriorOverlay("ClinicFacade", envRoot.transform, clExtSp, new Vector2(107f, 0.02f), new Vector2(10.2f, 5.15f), new Vector2(9.3f, 4.9f));

            // Secondary Generator Checkpoint outside Clinic before the Brute Gauntlet
            GameObject genLight2Go = new GameObject("CheckpointLight2D");
            genLight2Go.transform.position = new Vector3(116f, 1.5f, 0f);
            Light2D genLight2 = genLight2Go.AddComponent<Light2D>();
            genLight2.lightType = Light2D.LightType.Point;
            genLight2.color = new Color(1f, 0.82f, 0.50f, 1f);
            genLight2.intensity = 1.2f;
            genLight2.pointLightOuterRadius = 7.5f;
            genLight2.enabled = false;

            GameObject genObj2 = CreateSimpleSpriteObj("CheckpointGenerator_Clinic", envRoot.transform, sprites["Generator"], new Vector3(116f, -1.85f, 0f), 4);
            genObj2.AddComponent<BoxCollider2D>().isTrigger = true;
            genObj2.AddComponent<GeneratorCheckpoint>().Configure("Checkpoint_Clinic", new[] { genLight2 });

            // =========================================================================
            // ZONE 5: QUARANTINE CHECKPOINT & BRUTE SHOWDOWN (x = +120 to +150)
            // =========================================================================
            CreateBlock("Crate_Checkpoint1", envRoot.transform, sprites["Crate"], new Vector3(122f, -2.0f, 0f), new Vector2(1f, 1f), "Ground", Color.white, 3);
            CreateBlock("Crate_Checkpoint2", envRoot.transform, sprites["Crate"], new Vector3(122f, -1.0f, 0f), new Vector2(1f, 1f), "Ground", Color.white, 3);
            CreateBlock("Platform_CheckpointCatwalk", envRoot.transform, sprites["TileGround"], new Vector3(129f, 0.6f, 0f), new Vector2(5.0f, 0.5f), "Ground", new Color(0.45f, 0.46f, 0.50f));
            AddShadowCaster(CreateBlock("CheckpointCoverWall", envRoot.transform, sprites["TileGround"], new Vector3(134f, -1.55f, 0f), new Vector2(1.1f, 1.9f), "Obstacle", new Color(0.38f, 0.36f, 0.38f)));

            CreatePickup("Ammo_Shotgun_02", new Vector3(128.5f, 1.35f, 0f), sprites["AmmoBox"], LootType.ShotgunAmmo, 12);
            CreatePickup("Medkit_Checkpoint", new Vector3(130.5f, 1.35f, 0f), sprites["Medkit"], LootType.Medkit, 1);

            // =========================================================================
            // LIVING ENVIRONMENT DRESSING: Jersey Barriers, Signs, Weeds, Blood, Burning Barrels
            // =========================================================================
            if (sprites.TryGetValue("JerseyBarrier", out Sprite barrierSp) && barrierSp != null)
            {
                float[] barrierXs = { -17.5f, 15.6f, 71.0f, 52.0f, 74.5f, 119.5f, 132.5f };
                for (int i = 0; i < barrierXs.Length; i++)
                {
                    CreateSimpleSpriteObj($"JerseyBarrier_{i}", envRoot.transform, barrierSp, new Vector3(barrierXs[i], -2.5f, 0f), 2);
                }
            }
            if (sprites.TryGetValue("QuarantineSignProp", out Sprite signSp) && signSp != null)
            {
                float[] signXs = { -15.2f, 27.25f, 53.0f, 118.2f };
                for (int i = 0; i < signXs.Length; i++)
                {
                    CreateSimpleSpriteObj($"QuarantineSign_{i}", envRoot.transform, signSp, new Vector3(signXs[i], -2.5f, 0f), 1);
                }
            }
            if (sprites.TryGetValue("DeadVegetation", out Sprite weedSp) && weedSp != null)
            {
                float[] weedXs = { -21.2f, -4.5f, 11.2f, 55.2f, 73.2f, 93.0f, 114.2f, 141.0f };
                for (int i = 0; i < weedXs.Length; i++)
                {
                    CreateSimpleSpriteObj($"DeadWeed_{i}", envRoot.transform, weedSp, new Vector3(weedXs[i], -2.5f, 0f), 1);
                }
            }
            if (sprites.TryGetValue("BloodDecal", out Sprite bloodSp) && bloodSp != null)
            {
                Vector3[] bloodPos =
                {
                    new Vector3(-5.5f, -2.42f, 0f),
                    new Vector3(43.2f, 2.65f, 0f),
                    new Vector3(31.0f, -2.42f, 0f),
                    new Vector3(88.5f, -2.42f, 0f),
                    new Vector3(138.0f, -2.42f, 0f)
                };
                for (int i = 0; i < bloodPos.Length; i++)
                {
                    CreateSimpleSpriteObj($"BloodDecal_{i}", envRoot.transform, bloodSp, bloodPos[i], 1);
                }
            }
            if (sprites.TryGetValue("Barrel", out Sprite barrelSp) && barrelSp != null)
            {
                float[] barrelXs = { -14f, -3f, 15.0f, 54.5f, 75f, 94.5f, 120.5f, 143.5f };
                for (int i = 0; i < barrelXs.Length; i++)
                {
                    Vector3 bPos = new Vector3(barrelXs[i], -2.0f, 0f);
                    CreateSimpleSpriteObj($"Barrel_{i}", envRoot.transform, barrelSp, bPos, 3);
                    // Burning trash barrel glow & rising sparks on key landmarks
                    if (i == 0 || i == 3)
                    {
                        Light2D fireL = CreateStreetLamp($"BurningBarrelLight_{i}", envRoot.transform, bPos + new Vector3(0f, 0.7f, 0f),
                            new Color(1f, 0.48f, 0.14f, 1f), 1.15f, 4.8f);
                        fireBarrelLights.Add(fireL);
                        fireBarrelPositions.Add(bPos);
                    }
                }
            }

            // Ambient Ash, Flickering Lamps & Sparks Manager
            GameObject ch1AtmoGo = new GameObject("Chapter1Atmosphere");
            ch1AtmoGo.AddComponent<Chapter1Atmosphere>().Configure(camGo.transform, streetLampLights, fireBarrelLights, fireBarrelPositions);

            // =========================================================================
            // ENEMIES ACROSS ALL ZONES (including interior stairwell & rooftop ambush!)
            // =========================================================================
            SpawnEnemyInScene(walkerPrefab, "Walker_Street1", new Vector3(-5.5f, -1.5f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_Street2", new Vector3(10.5f, -1.5f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_BldgALobby", new Vector3(31.2f, -1.5f, 0f));
            SpawnEnemyInScene(runnerPrefab, "Runner_RooftopB", new Vector3(43.2f, 3.55f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_PostBridge", new Vector3(52.5f, -1.5f, 0f));
            SpawnEnemyInScene(runnerPrefab, "Runner_Bridge", new Vector3(82f, -1.5f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_Yard1", new Vector3(89f, -1.5f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_Yard2", new Vector3(97f, -1.5f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_ClinicInterior", new Vector3(108.4f, -1.5f, 0f));
            SpawnEnemyInScene(runnerPrefab, "Runner_Checkpoint", new Vector3(125f, -1.5f, 0f));
            SpawnEnemyInScene(brutePrefab, "Brute_Gatekeeper", new Vector3(138f, -1.4f, 0f));
            SpawnEnemyInScene(walkerPrefab, "Walker_Final", new Vector3(143f, -1.5f, 0f));

            // Subway Tunnel Entrance + Impassable Collapsed Building Ruins -> Chapter 2
            if (sprites.TryGetValue("SubwayEntrance", out Sprite subSp) && subSp != null)
            {
                CreateSimpleSpriteObj("SubwayEntrance_Arch", envRoot.transform, subSp, new Vector3(147.2f, -2.5f, 0f), 1);
            }
            Light2D subLight = CreateStreetLamp("SubwayEmergencyLight", envRoot.transform, new Vector3(147.2f, 0.65f, 0f),
                new Color(0.32f, 0.96f, 0.68f, 1f), 1.25f, 5.2f);
            streetLampLights.Add(subLight);

            GameObject exitGate = new GameObject("Chapter1ExitGate");
            exitGate.transform.SetParent(envRoot.transform);
            exitGate.transform.position = new Vector3(147.2f, -1.5f, 0f);
            BoxCollider2D exitCol = exitGate.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(1.6f, 2.2f);
            exitGate.AddComponent<ChapterExitTrigger>().Configure("Chapter2", "TunnelKey", "Navigate the underground subway tunnel.");

            // Massive impassable collapsed building rubble blocking the road right past the subway entrance
            if (sprites.TryGetValue("CollapsedRuinsWall", out Sprite ruinsWallSp) && ruinsWallSp != null)
            {
                CreateSimpleSpriteObj("CollapsedRuins_EndRoad", envRoot.transform, ruinsWallSp, new Vector3(154.0f, -2.5f, 0f), 5);
            }
            GameObject ruinsBlocker = new GameObject("CollapsedRuinsBlocker");
            ruinsBlocker.transform.SetParent(envRoot.transform);
            ruinsBlocker.transform.position = new Vector3(154.0f, 2.5f, 0f);
            int ruinsObsLayer = LayerMask.NameToLayer("Obstacle");
            if (ruinsObsLayer >= 0) ruinsBlocker.layer = ruinsObsLayer;
            ruinsBlocker.AddComponent<BoxCollider2D>().size = new Vector2(8.0f, 10.5f);

            // Gameplay Canvas: HUD + Pause Menu + Safehouse UI + Document Note Reader
            sprites.TryGetValue("PaperSheetUI", out Sprite paperSheetSp);
            BuildGameplayUI(sprites["WhiteSquare"], paperSheetSp);

            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Chapter1.unity");
        }

        private static void CreateParallaxBand(
            string name,
            Transform parent,
            Transform camTransform,
            Sprite sprite,
            float startX,
            float yPos,
            float tileWidth,
            int halfTileCount,
            Vector2 parallaxFactor,
            float scale,
            Color tint,
            int sortingOrder)
        {
            GameObject band = new GameObject(name);
            band.transform.SetParent(parent, false);
            band.transform.position = new Vector3(startX, yPos, 0f);

            for (int i = -halfTileCount; i <= halfTileCount; i++)
            {
                GameObject tile = CreateSimpleSpriteObj($"{name}_Tile_{i + halfTileCount}", band.transform, sprite, new Vector3(i * tileWidth, 0f, 0f), sortingOrder);
                tile.transform.localScale = new Vector3(scale, scale, 1f);
                tile.GetComponent<SpriteRenderer>().color = tint;
            }

            ParallaxLayer2D pl = band.AddComponent<ParallaxLayer2D>();
            pl.Configure(camTransform, parallaxFactor, tileWidth, true);
        }

        private static Light2D CreateStreetLamp(string name, Transform parent, Vector3 pos, Color color, float intensity, float radius)
        {
            GameObject lamp = new GameObject(name);
            lamp.transform.SetParent(parent);
            lamp.transform.position = pos;
            Light2D light = lamp.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.shadowsEnabled = true;
            light.shadowIntensity = 0.82f;
            return light;
        }

        private static ShadowCaster2D AddShadowCaster(GameObject go)
        {
            if (go == null) return null;
            ShadowCaster2D sc = go.GetComponent<ShadowCaster2D>();
            if (sc == null) sc = go.AddComponent<ShadowCaster2D>();
            sc.castingOption = ShadowCaster2D.ShadowCastingOptions.CastShadow;
            sc.castsShadows = true;
            return sc;
        }

        private static void CreatePostProcessVolume(Transform parent)
        {
            const string profilePath = "Assets/Settings/Chapter1PostProcess.asset";
            VolumeProfile existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if (existing != null) AssetDatabase.DeleteAsset(profilePath);

            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            ColorAdjustments colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.Override(0.08f);
            colorAdj.contrast.Override(18f);
            colorAdj.saturation.Override(-34f);
            colorAdj.colorFilter.Override(new Color(0.92f, 0.94f, 0.98f, 1f));

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.02f, 0.025f, 0.03f, 1f));
            vignette.intensity.Override(0.36f);
            vignette.smoothness.Override(0.45f);

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.75f);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.96f);
            bloom.intensity.Override(0.32f);
            bloom.scatter.Override(0.55f);

            AssetDatabase.CreateAsset(profile, profilePath);
            foreach (VolumeComponent comp in profile.components)
            {
                if (comp != null && !AssetDatabase.IsSubAsset(comp))
                {
                    AssetDatabase.AddObjectToAsset(comp, profile);
                }
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            GameObject volGo = new GameObject("Chapter1PostProcessVolume");
            if (parent != null) volGo.transform.SetParent(parent, false);
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static void CreateCutawayExteriorOverlay(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 visualCenter,
            Vector2 visualSize,
            Vector2 interiorBoundsSize)
        {
            if (sprite == null) return;
            Bounds b = sprite.bounds;
            float sx = visualSize.x / Mathf.Max(0.1f, b.size.x);
            float sy = visualSize.y / Mathf.Max(0.1f, b.size.y);
            float bottomY = visualCenter.y - visualSize.y * 0.5f;

            GameObject overlayGo = CreateSimpleSpriteObj(name, parent, sprite, Vector3.zero, 14);
            overlayGo.transform.localScale = new Vector3(sx, sy, 1f);
            overlayGo.transform.position = new Vector3(visualCenter.x, bottomY - b.min.y * sy, 0f);
            SpriteRenderer sr = overlayGo.GetComponent<SpriteRenderer>();

            GameObject faderGo = new GameObject(name + "_CutawayFade");
            faderGo.transform.SetParent(parent, false);
            faderGo.AddComponent<CutawayBuildingFade>().Configure(visualCenter, interiorBoundsSize, new[] { sr });
        }

        private static GameObject CreateDoorBarrier(
            string goName,
            string doorLabel,
            Transform parent,
            Dictionary<string, Sprite> sprites,
            Vector3 floorPos,
            bool locked,
            string keyId)
        {
            Sprite closedSp = sprites.TryGetValue("CrossSectionDoor_Closed", out Sprite dc) && dc != null ? dc : sprites["Door"];
            Sprite openSp = sprites.TryGetValue("CrossSectionDoor_Open", out Sprite doSp) && doSp != null ? doSp : closedSp;

            GameObject doorGo = CreateSimpleSpriteObj(goName, parent, closedSp, floorPos, 15);
            BoxCollider2D triggerCol = doorGo.AddComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;
            triggerCol.offset = new Vector2(0f, 1.05f);
            triggerCol.size = new Vector2(1.45f, 2.1f);
            ShadowCaster2D caster = AddShadowCaster(doorGo);

            GameObject blockerGo = new GameObject("DoorPhysicalBlocker");
            blockerGo.transform.SetParent(doorGo.transform, false);
            blockerGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            int obsLayer = LayerMask.NameToLayer("Obstacle");
            if (obsLayer >= 0) blockerGo.layer = obsLayer;
            BoxCollider2D solidCol = blockerGo.AddComponent<BoxCollider2D>();
            solidCol.size = new Vector2(0.26f, 2.1f);

            doorGo.AddComponent<DoorInteractable>().Configure(doorLabel, locked, keyId, null, true, solidCol, caster, closedSp, openSp);
            return doorGo;
        }

        private static Light2D CreateHangingBulb(
            string name,
            Transform parent,
            Dictionary<string, Sprite> sprites,
            Vector3 ceilingAttachPos,
            Color color,
            float intensity,
            float radius,
            List<Light2D> flickerList = null)
        {
            if (sprites.TryGetValue("HangingBulbLamp", out Sprite bulbSp) && bulbSp != null)
            {
                CreateSimpleSpriteObj(name + "_Fixture", parent, bulbSp, ceilingAttachPos, 4);
            }
            Light2D bulbLight = CreateStreetLamp(name + "_Light2D", parent, ceilingAttachPos + new Vector3(0f, -0.68f, 0f), color, intensity, radius);
            if (flickerList != null) flickerList.Add(bulbLight);
            return bulbLight;
        }

        private static GameObject CreateOneWayPlatform(string name, Transform parent, Sprite sprite, Vector3 pos, Vector2 size, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            int layer = LayerMask.NameToLayer("Ground");
            if (layer >= 0) go.layer = layer;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = 2;
            if (_litSpriteMat != null) sr.sharedMaterial = _litSpriteMat;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.usedByEffector = true;

            PlatformEffector2D eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 160f;
            return go;
        }

        private static void CreateBarbedWireHazard(string name, Transform parent, Sprite sprite, Vector3 pos)
        {
            GameObject wire = new GameObject(name);
            wire.transform.SetParent(parent);
            wire.transform.position = pos;
            SpriteRenderer wireSr = wire.AddComponent<SpriteRenderer>();
            wireSr.sprite = sprite;
            wireSr.drawMode = SpriteDrawMode.Tiled;
            wireSr.size = new Vector2(2.6f, 0.72f);
            wireSr.sortingOrder = 5;
            if (_litSpriteMat != null) wireSr.sharedMaterial = _litSpriteMat;
            BoxCollider2D wireCol = wire.AddComponent<BoxCollider2D>();
            wireCol.isTrigger = true;
            wireCol.size = new Vector2(2.4f, 0.55f);
            wire.AddComponent<EnvironmentalHazard>();
        }

        private static void CreateTableWithNote(
            string name,
            Transform parent,
            Dictionary<string, Sprite> sprites,
            Vector3 floorPos,
            string docId,
            string noteTitle,
            string noteBody,
            string hintHighlight)
        {
            sprites.TryGetValue("WoodenTable", out Sprite tableSp);
            sprites.TryGetValue("PaperNoteProp", out Sprite paperSp);

            GameObject tableGo = CreateSimpleSpriteObj(name, parent, tableSp, floorPos, 2);
            BoxCollider2D col = tableGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 0.65f);
            col.size = new Vector2(1.1f, 1.4f);

            if (paperSp != null)
            {
                GameObject noteProp = CreateSimpleSpriteObj("PaperOnDesk", tableGo.transform, paperSp, new Vector3(0.08f, 0.86f, 0f), 4);
                noteProp.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            }

            DocumentInteractable doc = tableGo.AddComponent<DocumentInteractable>();
            doc.Configure(docId, noteTitle, noteBody, hintHighlight);
        }

        private static void SpawnEnemyInScene(GameObject prefab, string name, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = name;
            enemy.transform.position = pos;
        }

        private static void BuildGameplayUI(Sprite whiteSprite, Sprite paperSheetSprite)
        {
            CreateEventSystem();
            GameObject canvasGo = CreateCanvas("GameplayCanvas");

            HUDController hud = canvasGo.AddComponent<HUDController>();
            PauseMenuController pause = canvasGo.AddComponent<PauseMenuController>();
            SafehouseUI safehouse = canvasGo.AddComponent<SafehouseUI>();
            DocumentNoteUI docUI = canvasGo.AddComponent<DocumentNoteUI>();

            // Top-Left: Charcoal Sketchy Survival Vitals Card
            GameObject statsCard = CreatePanel(canvasGo.transform, "HUD_StatsCard", new Vector2(292f, 168f), whiteSprite, new Vector2(0.142f, 0.858f));
            statsCard.GetComponent<Image>().color = new Color(0.06f, 0.065f, 0.075f, 0.78f);
            GameObject statsTrim = CreatePanel(statsCard.transform, "StatsCardTrim", new Vector2(292f, 2f), whiteSprite, new Vector2(0.5f, 0f));
            statsTrim.GetComponent<Image>().color = new Color(0.52f, 0.50f, 0.45f, 0.42f);

            Slider hpSlider = CreateSlider(canvasGo.transform, "HPSlider", new Vector2(0.14f, 0.928f), new Vector2(260f, 20f), new Color(0.66f, 0.16f, 0.15f), whiteSprite);
            Text hpText = CreateText(canvasGo.transform, "HPText", "HP 100 / 100", 15, TextAnchor.MiddleLeft, new Color(0.90f, 0.89f, 0.86f), new Vector2(0.14f, 0.885f), new Vector2(260f, 26f));
            Text medText = CreateText(canvasGo.transform, "MedkitText", "MEDKIT [E]: 1/3", 15, TextAnchor.MiddleLeft, new Color(0.86f, 0.48f, 0.46f), new Vector2(0.14f, 0.847f), new Vector2(260f, 24f));
            Text scrText = CreateText(canvasGo.transform, "ScrapText", "SCRAP: 15", 15, TextAnchor.MiddleLeft, new Color(0.86f, 0.76f, 0.42f), new Vector2(0.14f, 0.812f), new Vector2(260f, 24f));
            Text keyText = CreateText(canvasGo.transform, "KeysText", "KEYS: None", 14, TextAnchor.MiddleLeft, new Color(0.74f, 0.82f, 0.88f), new Vector2(0.14f, 0.778f), new Vector2(260f, 24f));

            // Top-Right: Objective Card
            GameObject objCard = CreatePanel(canvasGo.transform, "HUD_ObjectiveCard", new Vector2(490f, 72f), whiteSprite, new Vector2(0.76f, 0.906f));
            objCard.GetComponent<Image>().color = new Color(0.06f, 0.065f, 0.075f, 0.74f);
            Text objText = CreateText(canvasGo.transform, "ObjectiveText", "OBJECTIVE: Search the outskirts.", 16, TextAnchor.UpperRight, new Color(0.88f, 0.89f, 0.86f), new Vector2(0.76f, 0.908f), new Vector2(458f, 58f));

            // Bottom-Right: Weapon & Ammo Card
            GameObject wpnCard = CreatePanel(canvasGo.transform, "HUD_WeaponCard", new Vector2(478f, 118f), whiteSprite, new Vector2(0.778f, 0.082f));
            wpnCard.GetComponent<Image>().color = new Color(0.06f, 0.065f, 0.075f, 0.78f);
            GameObject wpnTrim = CreatePanel(wpnCard.transform, "WeaponCardTrim", new Vector2(478f, 2f), whiteSprite, new Vector2(0.5f, 1f));
            wpnTrim.GetComponent<Image>().color = new Color(0.52f, 0.50f, 0.45f, 0.42f);

            Text wpnText = CreateText(canvasGo.transform, "WeaponText", "PISTOL", 20, TextAnchor.MiddleRight, new Color(0.92f, 0.91f, 0.88f), new Vector2(0.84f, 0.13f), new Vector2(300f, 32f));
            Text ammoText = CreateText(canvasGo.transform, "AmmoText", "12 / 24", 28, TextAnchor.MiddleRight, new Color(0.90f, 0.80f, 0.48f), new Vector2(0.84f, 0.08f), new Vector2(300f, 38f));
            Text slotsText = CreateText(canvasGo.transform, "SlotsText", "[1] *PISTOL*  [2] ---  [3] ---  |  [RMB] Knife", 14, TextAnchor.MiddleRight, new Color(0.72f, 0.74f, 0.76f), new Vector2(0.77f, 0.036f), new Vector2(456f, 24f));

            // Bottom-Center: Interaction Prompt & Progress Bar
            GameObject promptPanel = CreatePanel(canvasGo.transform, "PromptPanel", new Vector2(376f, 42f), whiteSprite, new Vector2(0.5f, 0.16f));
            promptPanel.GetComponent<Image>().color = new Color(0.06f, 0.065f, 0.075f, 0.86f);
            Text promptText = CreateText(promptPanel.transform, "PromptText", "Press F to Interact", 17, TextAnchor.MiddleCenter, new Color(0.92f, 0.84f, 0.48f), new Vector2(0.5f, 0.5f), new Vector2(354f, 34f));

            GameObject progPanel = CreatePanel(canvasGo.transform, "ProgressPanel", new Vector2(272f, 48f), whiteSprite, new Vector2(0.5f, 0.24f));
            progPanel.GetComponent<Image>().color = new Color(0.06f, 0.065f, 0.075f, 0.86f);
            Text progText = CreateText(progPanel.transform, "ProgressText", "Reloading...", 14, TextAnchor.MiddleCenter, new Color(0.90f, 0.89f, 0.86f), new Vector2(0.5f, 0.7f), new Vector2(246f, 22f));
            Slider progSlider = CreateSlider(progPanel.transform, "ProgressSlider", new Vector2(0.5f, 0.28f), new Vector2(226f, 12f), new Color(0.34f, 0.68f, 0.42f), whiteSprite);

            // Top-Center Toast
            Text toastText = CreateText(canvasGo.transform, "ToastText", "", 18, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.5f), new Vector2(0.5f, 0.84f), new Vector2(640f, 44f));

            // Death Overlay
            GameObject deathOverlay = CreatePanel(canvasGo.transform, "DeathOverlay", new Vector2(1920f, 1080f), whiteSprite);
            deathOverlay.GetComponent<Image>().color = new Color(0.08f, 0f, 0f, 0.85f);
            CreateText(deathOverlay.transform, "DeathTitle", "YOU DIED", 52, TextAnchor.MiddleCenter, new Color(0.85f, 0.12f, 0.12f), new Vector2(0.5f, 0.54f), new Vector2(600f, 80f));
            CreateText(deathOverlay.transform, "DeathSub", "Restoring last checkpoint...", 20, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.44f), new Vector2(500f, 40f));

            hud.BindReferences(hpSlider, hpText, wpnText, ammoText, slotsText, medText, scrText, keyText, objText,
                promptPanel, promptText, progPanel, progSlider, progText, toastText, deathOverlay);

            // Pause Panel
            GameObject pausePanel = CreatePanel(canvasGo.transform, "PausePanel", new Vector2(420f, 360f), whiteSprite);
            CreateText(pausePanel.transform, "PauseTitle", "PAUSED", 30, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.85f), new Vector2(360f, 44f));
            Button resBtn = CreateButton(pausePanel.transform, "ResumeBtn", "Resume", new Vector2(0.5f, 0.66f), new Vector2(280f, 42f), out _);
            Button chkBtn = CreateButton(pausePanel.transform, "RestartCheckpointBtn", "Restart from Checkpoint", new Vector2(0.5f, 0.52f), new Vector2(280f, 42f), out _);
            Button ctrlBtn = CreateButton(pausePanel.transform, "ControlsBtn", "Options / Key Bindings", new Vector2(0.5f, 0.38f), new Vector2(280f, 42f), out _);
            Button mmBtn = CreateButton(pausePanel.transform, "MainMenuBtn", "Main Menu", new Vector2(0.5f, 0.24f), new Vector2(280f, 42f), out _);

            KeyBindingOptionsUI pauseKeyUI = BuildKeyBindingOptionsPanel(canvasGo.transform, whiteSprite, pause.CloseControls);

            GameObject confirmMain = CreatePanel(canvasGo.transform, "ConfirmMainMenuPanel", new Vector2(460f, 200f), whiteSprite);
            CreateText(confirmMain.transform, "ConfirmMainText", "Return to Main Menu?\nUnsaved progress since last checkpoint will be lost.", 18, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.66f), new Vector2(420f, 70f));
            Button cmYes = CreateButton(confirmMain.transform, "YesMainBtn", "Yes", new Vector2(0.33f, 0.25f), new Vector2(140f, 38f), out _);
            Button cmNo = CreateButton(confirmMain.transform, "NoMainBtn", "Cancel", new Vector2(0.67f, 0.25f), new Vector2(140f, 38f), out _);

            UnityEventTools.AddPersistentListener(resBtn.onClick, pause.Resume);
            UnityEventTools.AddPersistentListener(chkBtn.onClick, pause.RestartFromCheckpoint);
            UnityEventTools.AddBoolPersistentListener(ctrlBtn.onClick, pause.ToggleControls, true);
            UnityEventTools.AddPersistentListener(mmBtn.onClick, pause.AskReturnMainMenu);
            UnityEventTools.AddPersistentListener(cmYes.onClick, pause.ConfirmReturnMainMenu);
            UnityEventTools.AddPersistentListener(cmNo.onClick, pause.CancelReturnMainMenu);

            pause.BindPanels(pausePanel, null, pauseKeyUI, confirmMain);

            // Safehouse Upgrade UI
            GameObject safePanel = CreatePanel(canvasGo.transform, "SafehousePanel", new Vector2(560f, 460f), whiteSprite);
            Text safeHeader = CreateText(safePanel.transform, "SafeHeader", "SAFEHOUSE WORKBENCH | SCRAP: 0", 22, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.35f), new Vector2(0.5f, 0.9f), new Vector2(500f, 40f));
            Text[] upgLabels = new Text[6];
            for (int i = 0; i < 5; i++)
            {
                Button uBtn = CreateButton(safePanel.transform, $"UpgradeBtn_{i}", "Upgrade", new Vector2(0.5f, 0.77f - i * 0.11f), new Vector2(460f, 40f), out upgLabels[i]);
                UnityEventTools.AddIntPersistentListener(uBtn.onClick, safehouse.PurchaseUpgrade, i);
            }
            Button buyMedBtn = CreateButton(safePanel.transform, "BuyMedkitBtn", "Buy Medkit — 25 Scrap", new Vector2(0.5f, 0.22f), new Vector2(460f, 40f), out upgLabels[5]);
            UnityEventTools.AddPersistentListener(buyMedBtn.onClick, safehouse.BuyMedkit);

            Text safeStatus = CreateText(safePanel.transform, "SafeStatus", "Select an upgrade or supply.", 15, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 0.75f), new Vector2(0.5f, 0.13f), new Vector2(480f, 28f));
            Button safeClose = CreateButton(safePanel.transform, "SafeCloseBtn", "Close [Esc]", new Vector2(0.5f, 0.06f), new Vector2(180f, 34f), out _);
            UnityEventTools.AddPersistentListener(safeClose.onClick, safehouse.Close);

            safehouse.BindUI(safePanel, safeHeader, safeStatus, upgLabels);

            // Document Note Reader Modal (aged paper sheet resting on dark backdrop)
            GameObject docOverlay = CreatePanel(canvasGo.transform, "DocumentNoteOverlay", new Vector2(1920f, 1080f), whiteSprite);
            docOverlay.GetComponent<Image>().color = new Color(0.01f, 0.015f, 0.02f, 0.78f);

            GameObject paperCard = new GameObject("PaperSheetCard");
            paperCard.transform.SetParent(docOverlay.transform, false);
            RectTransform paperRt = paperCard.AddComponent<RectTransform>();
            paperRt.anchorMin = new Vector2(0.5f, 0.5f);
            paperRt.anchorMax = new Vector2(0.5f, 0.5f);
            paperRt.pivot = new Vector2(0.5f, 0.5f);
            paperRt.sizeDelta = new Vector2(560f, 690f);
            Image paperImg = paperCard.AddComponent<Image>();
            paperImg.sprite = paperSheetSprite != null ? paperSheetSprite : whiteSprite;
            paperImg.color = paperSheetSprite != null ? Color.white : new Color(0.86f, 0.83f, 0.76f, 1f);
            paperImg.preserveAspect = true;

            Text docTitle = CreateText(paperCard.transform, "NoteTitle", "FIELD LOG", 24, TextAnchor.MiddleCenter,
                new Color(0.10f, 0.09f, 0.08f), new Vector2(0.5f, 0.885f), new Vector2(460f, 44f));

            // Clean thin horizontal divider beneath document title
            GameObject divGo = CreatePanel(paperCard.transform, "NoteTitleDivider", new Vector2(440f, 2f), whiteSprite, new Vector2(0.5f, 0.835f));
            divGo.GetComponent<Image>().color = new Color(0.25f, 0.22f, 0.20f, 0.55f);

            Text docBody = CreateText(paperCard.transform, "NoteBody", "", 19, TextAnchor.UpperLeft,
                new Color(0.12f, 0.11f, 0.10f), new Vector2(0.5f, 0.54f), new Vector2(440f, 340f));
            docBody.lineSpacing = 1.24f;

            // Subtle highlighted hint box near bottom of HVS paper
            GameObject hintBox = CreatePanel(paperCard.transform, "NoteHintBox", new Vector2(444f, 74f), whiteSprite, new Vector2(0.5f, 0.225f));
            hintBox.GetComponent<Image>().color = new Color(0.76f, 0.64f, 0.58f, 0.35f);
            Text docHint = CreateText(hintBox.transform, "NoteHint", "", 17, TextAnchor.MiddleLeft,
                new Color(0.56f, 0.08f, 0.08f), new Vector2(0.5f, 0.5f), new Vector2(416f, 64f));

            Text docFooter = CreateText(paperCard.transform, "NoteFooter", "Press [F] or [Esc] to put paper down", 14, TextAnchor.MiddleCenter,
                new Color(0.30f, 0.27f, 0.24f), new Vector2(0.5f, 0.13f), new Vector2(440f, 28f));

            Button docClose = CreateButton(paperCard.transform, "NoteCloseBtn", "Close", new Vector2(0.5f, 0.065f), new Vector2(150f, 34f), out _);
            UnityEventTools.AddPersistentListener(docClose.onClick, docUI.CloseNote);

            docUI.BindUI(docOverlay, docTitle, docBody, docHint, docFooter);
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/Chapter1.unity", true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        #region Helper Builders
        private static GameObject CreateBlock(string name, Transform parent, Sprite sprite, Vector3 pos, Vector2 size, string layerName, Color tint, int sortingOrder = 0)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0) go.layer = layer;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = sortingOrder;
            if (_litSpriteMat != null) sr.sharedMaterial = _litSpriteMat;

            if (layerName == "Ground" || layerName == "Obstacle")
            {
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = size;
            }
            return go;
        }

        private static GameObject CreateSimpleSpriteObj(string name, Transform parent, Sprite sprite, Vector3 pos, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            if (_litSpriteMat != null) sr.sharedMaterial = _litSpriteMat;
            return go;
        }

        private static void CreatePickup(
            string name,
            Vector3 pos,
            Sprite sprite,
            LootType type,
            int amount,
            string extraId = "",
            WeaponType unlockType = WeaponType.Pistol,
            string msg = "",
            string nextObj = "")
        {
            GameObject go = CreateSimpleSpriteObj(name, null, sprite, pos, 5);
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;
            go.AddComponent<LootPickup>().Configure(name, type, amount, extraId, unlockType, msg, nextObj);
        }

        private static void CreateContainer(string name, Vector3 pos, Sprite sprite, int pistol, int rifle, int scrap, int medkit)
        {
            GameObject go = CreateSimpleSpriteObj(name, null, sprite, pos, 4);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.1f, 1.1f);

            // Subtle warm indicator glow distinguishing lootable military chests from solid wooden crates
            GameObject glowGo = new GameObject("LootChestLight2D");
            glowGo.transform.SetParent(go.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
            Light2D glow = glowGo.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1f, 0.84f, 0.42f, 1f);
            glow.intensity = 0.58f;
            glow.pointLightOuterRadius = 2.2f;

            go.AddComponent<LootContainer>().Configure(name, pistol, rifle, scrap, medkit, glow);
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject CreateCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            cs.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 size, Sprite sprite, Vector2? anchor = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            Vector2 anc = anchor ?? new Vector2(0.5f, 0.5f);
            rt.anchorMin = anc;
            rt.anchorMax = anc;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = new Color(0.08f, 0.09f, 0.12f, 0.92f);
            return go;
        }

        private static Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Color color, Vector2 anchor, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Text txt = go.AddComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.22f, 0.27f, 1f);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.45f, 0.16f, 0.16f, 1f);
            cb.pressedColor = new Color(0.3f, 0.1f, 0.1f, 1f);
            cb.disabledColor = new Color(0.12f, 0.12f, 0.14f, 0.6f);
            btn.colors = cb;

            labelText = CreateText(go.transform, "Text", label, 18, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 0.5f), size - new Vector2(16f, 6f));
            return btn;
        }

        private static Button CreateLeftButton(Transform parent, string name, string label, Vector2 anchor, Vector2 size, int fontSize, out Text labelText)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.16f, 0.20f, 0.92f);
            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(0.62f, 0.14f, 0.14f, 1f);
            cb.pressedColor = new Color(0.42f, 0.08f, 0.08f, 1f);
            cb.disabledColor = new Color(0.10f, 0.10f, 0.12f, 0.5f);
            btn.colors = cb;

            labelText = CreateText(go.transform, "Text", label, fontSize, TextAnchor.MiddleLeft, Color.white, new Vector2(0.5f, 0.5f), size - new Vector2(36f, 6f));
            return btn;
        }

        private static Button CreateInteractiveLeftButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchor,
            Vector2 size,
            int fontSize,
            Sprite whiteSprite,
            Sprite accentIconSprite,
            RectTransform knifePointer,
            bool defaultFocus,
            out Text labelText)
        {
            // Outer thin frame acting as border highlight
            GameObject borderGo = new GameObject(name);
            borderGo.transform.SetParent(parent, false);
            RectTransform borderRt = borderGo.AddComponent<RectTransform>();
            borderRt.anchorMin = anchor;
            borderRt.anchorMax = anchor;
            borderRt.pivot = new Vector2(0.5f, 0.5f);
            borderRt.sizeDelta = size;

            Image borderImg = borderGo.AddComponent<Image>();
            borderImg.sprite = whiteSprite;
            borderImg.color = new Color(0.24f, 0.27f, 0.28f, 0.65f);

            // Inner dark translucent fill leaving 2px border inset
            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(borderGo.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            Image fillImg = fillGo.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.color = new Color(0.11f, 0.13f, 0.14f, 0.84f);

            Button btn = borderGo.AddComponent<Button>();
            btn.targetGraphic = fillImg;
            btn.transition = Selectable.Transition.None;

            labelText = CreateText(fillGo.transform, "Text", label, fontSize, TextAnchor.MiddleLeft,
                new Color(0.84f, 0.85f, 0.84f, 1f), new Vector2(0.5f, 0.5f), size - new Vector2(56f, 8f));
            RectTransform lblRt = labelText.rectTransform;
            lblRt.anchoredPosition = new Vector2(-6f, 0f);

            Image iconImg = null;
            if (accentIconSprite != null)
            {
                GameObject iconGo = new GameObject("AccentIcon");
                iconGo.transform.SetParent(fillGo.transform, false);
                RectTransform iconRt = iconGo.AddComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(1f, 0.5f);
                iconRt.anchorMax = new Vector2(1f, 0.5f);
                iconRt.pivot = new Vector2(1f, 0.5f);
                iconRt.anchoredPosition = new Vector2(-18f, 0f);
                iconRt.sizeDelta = new Vector2(46f, 20f);

                iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = accentIconSprite;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
            }

            MenuButtonInteractive interactive = borderGo.AddComponent<MenuButtonInteractive>();
            interactive.Configure(btn, fillImg, borderImg, labelText, lblRt, iconImg, knifePointer, defaultFocus);

            return btn;
        }

        private static KeyBindingOptionsUI BuildKeyBindingOptionsPanel(Transform parent, Sprite whiteSprite, UnityAction onClose)
        {
            GameObject panel = CreatePanel(parent, "OptionsKeyBindingsPanel", new Vector2(860f, 580f), whiteSprite);
            KeyBindingOptionsUI ui = panel.AddComponent<KeyBindingOptionsUI>();

            CreateText(panel.transform, "OptionsTitle", "OPTIONS — KEY BINDINGS", 26, TextAnchor.MiddleCenter,
                new Color(0.95f, 0.25f, 0.25f), new Vector2(0.5f, 0.92f), new Vector2(780f, 40f));
            Text hintText = CreateText(panel.transform, "OptionsHint", "Click any button to rebind a key or mouse button.", 15, TextAnchor.MiddleCenter,
                new Color(0.8f, 0.85f, 0.92f), new Vector2(0.5f, 0.86f), new Vector2(780f, 28f));

            GameAction[] actions =
            {
                GameAction.MoveLeft,
                GameAction.MoveRight,
                GameAction.Jump,
                GameAction.Shoot,
                GameAction.Knife,
                GameAction.Reload,
                GameAction.UseMedkit,
                GameAction.Interact,
                GameAction.ToggleFlashlight,
                GameAction.Weapon1,
                GameAction.Weapon2,
                GameAction.Weapon3,
                GameAction.Pause
            };

            var actionList = new List<GameAction>(actions);
            var valueTexts = new List<Text>();

            for (int i = 0; i < actions.Length; i++)
            {
                int col = i < 7 ? 0 : 1;
                int row = i < 7 ? i : i - 7;
                float xLabel = col == 0 ? 0.17f : 0.65f;
                float xBtn = col == 0 ? 0.37f : 0.85f;
                float yPos = 0.77f - row * 0.088f;

                CreateText(panel.transform, $"Label_{actions[i]}", KeyBindingManager.GetActionDisplayName(actions[i]), 16, TextAnchor.MiddleLeft,
                    Color.white, new Vector2(xLabel, yPos), new Vector2(190f, 34f));

                Button bindBtn = CreateButton(panel.transform, $"BindBtn_{actions[i]}", KeyBindingManager.GetKeyLabel(actions[i]),
                    new Vector2(xBtn, yPos), new Vector2(145f, 34f), out Text valTxt);
                valueTexts.Add(valTxt);

                UnityEventTools.AddIntPersistentListener(bindBtn.onClick, ui.StartRebind, i);
            }

            Button resetBtn = CreateButton(panel.transform, "ResetDefaultsBtn", "Reset Defaults", new Vector2(0.35f, 0.08f), new Vector2(210f, 40f), out _);
            Button backBtn = CreateButton(panel.transform, "OptionsBackBtn", "Back", new Vector2(0.65f, 0.08f), new Vector2(210f, 40f), out _);

            UnityEventTools.AddPersistentListener(resetBtn.onClick, ui.ResetToDefaults);
            UnityEventTools.AddPersistentListener(backBtn.onClick, onClose);

            ui.Bind(panel, hintText, actionList, valueTexts);
            return ui;
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 anchor, Vector2 size, Color fillColor, Sprite whiteSprite)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            Image bg = root.AddComponent<Image>();
            bg.sprite = whiteSprite;
            bg.color = new Color(0.15f, 0.15f, 0.17f, 0.9f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(root.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = whiteSprite;
            fillImg.color = fillColor;

            Slider slider = root.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = fRt;
            slider.targetGraphic = fillImg;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }
        #endregion
    }
}
#endif

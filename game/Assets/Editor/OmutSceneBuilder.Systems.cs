using Omut.Core;
using Omut.Player;
using Omut.World;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using Omut.Inventory;
using Omut.UI;
using UnityEngine;

namespace Omut.EditorTools
{
    // Системные объекты и окна интерфейса, которые добавляются в сцену.
    public static partial class OmutSceneBuilder
    {
        static partial void BuildSystems()
        {
            GameObject systems = EnsureRoot("Systems");
            SetRef(EnsureComponent<GameSession>(systems), "database", Database);

            FogController fog = EnsureComponent<FogController>(systems);
            SetRef(fog, "puffSprite", OmutDataBuilder.FindSprite("fx_fog_puff"));
            SetRef(fog, "holeSprite", OmutDataBuilder.FindSprite("fx_fog_hole"));
            SetRef(fog, "whiteSprite", OmutDataBuilder.FindSprite("fx_white"));
            SetRef(fog, "unlitMaterial", Database.unlitMaterial);

            WeatherController weather = EnsureComponent<WeatherController>(systems);
            SetRef(weather, "unlitMaterial", Database.unlitMaterial);

            EnsureComponent<ZoneTracker>(systems);
            EnsureComponent<PlayerThoughts>(systems);
            SetupAudio(EnsureComponent<AudioManager>(systems));

            PanicEffects panic = EnsureComponent<PanicEffects>(systems);
            SetRef(panic, "silhouetteSprite", OmutDataBuilder.FindSprite("obj_reef_rock"));
            SetRef(panic, "unlitMaterial", Database.unlitMaterial);

            // Свет героя на причале ночью.
            Lantern lantern = Object.FindAnyObjectByType<Lantern>();
            GameObject heroLight = GameObject.Find("World/Dock/Hero/WalkerLight");
            if (lantern != null && heroLight != null)
                SetRef(lantern, "walkerLight", heroLight.GetComponent<Light2D>());

            // Свет суток всегда из кода (DayNightCycle.CreateDefault...), чтобы правки цветов попадали в сцену.
            var cycle = Object.FindAnyObjectByType<Omut.World.DayNightCycle>();
            if (cycle != null)
            {
                var so = new UnityEditor.SerializedObject(cycle);
                so.FindProperty("lightColor").gradientValue = Omut.World.DayNightCycle.CreateDefaultColors();
                so.FindProperty("lightIntensity").animationCurveValue = Omut.World.DayNightCycle.CreateDefaultIntensity();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Звуки Лизы из Assets/Audio: sfx_<id>.wav и music_day/music_night. Чего нет, синтезируется кодом.
        private static void SetupAudio(AudioManager audio)
        {
            var so = new SerializedObject(audio);
            SerializedProperty list = so.FindProperty("clips");
            list.ClearArray();
            foreach (string id in ProceduralSounds.Ids)
            {
                AudioClip clip = FindClip("sfx_" + id);
                if (clip == null)
                    continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                SerializedProperty item = list.GetArrayElementAtIndex(list.arraySize - 1);
                item.FindPropertyRelative("id").stringValue = id;
                item.FindPropertyRelative("clip").objectReferenceValue = clip;
            }

            so.FindProperty("dayMusic").objectReferenceValue = FindClip("music_day");
            so.FindProperty("nightMusic").objectReferenceValue = FindClip("music_night");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip FindClip(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets(name + " t:AudioClip", new[] { "Assets/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }

            return null;
        }

        public const string UiSkinPath = "Assets/Resources/UiSkin.asset";

        // Оформление интерфейса: шрифты из Art/Fonts и картинки из Art/UI (стиль макета Ульяны).
        private static void EnsureUiSkin()
        {
            UiSkin skin = OmutDataBuilder.LoadOrCreate<UiSkin>(UiSkinPath, out _);
            skin.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/PTSans-Regular.ttf");
            skin.boldFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/PTSans-Bold.ttf");
            skin.titleFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/Lora.ttf");
            skin.panel = OmutDataBuilder.FindSprite("ui_panel");
            skin.plank = OmutDataBuilder.FindSprite("ui_button_plank");
            skin.button = OmutDataBuilder.FindSprite("ui_button_wood");
            skin.slot = OmutDataBuilder.FindSprite("ui_slot");
            skin.slotSelected = OmutDataBuilder.FindSprite("ui_slot_selected");
            skin.hud = OmutDataBuilder.FindSprite("ui_hud");
            skin.bar = OmutDataBuilder.FindSprite("ui_bar");
            skin.tag = OmutDataBuilder.FindSprite("ui_tag");
            skin.markQuest = OmutDataBuilder.FindSprite("ui_mark_quest");
            skin.markTurnIn = OmutDataBuilder.FindSprite("ui_mark_turnin");
            skin.arrow = OmutDataBuilder.FindSprite("ui_arrow");
            skin.mapBoat = OmutDataBuilder.FindSprite("ui_map_boat");
            skin.mapHero = OmutDataBuilder.FindSprite("ui_map_hero");
            skin.mapLighthouse = OmutDataBuilder.FindSprite("ui_map_lighthouse");
            skin.mapStation = OmutDataBuilder.FindSprite("ui_map_station");
            skin.mapFrame = OmutDataBuilder.FindSprite("ui_map_frame");
            skin.compassRose = OmutDataBuilder.FindSprite("ui_compass_rose");
            skin.agedMap = OmutDataBuilder.FindSprite("ui_world_map_aged");
            skin.fishFrame = OmutDataBuilder.FindSprite("ui_fish_frame");
            skin.fishWater = OmutDataBuilder.FindSprite("ui_fish_water");
            skin.fishZone = OmutDataBuilder.FindSprite("ui_fish_zone");
            skin.fishDanger = OmutDataBuilder.FindSprite("ui_fish_danger");
            skin.fishBobber = OmutDataBuilder.FindSprite("ui_fish_bobber");
            skin.fishTarget = OmutDataBuilder.FindSprite("ui_fish_target");
            skin.fishProgress = OmutDataBuilder.FindSprite("ui_fish_progress");
            skin.fishReelIcon = OmutDataBuilder.FindSprite("ui_fish_reel_icon");
            skin.castFrame = OmutDataBuilder.FindSprite("ui_cast_frame");
            skin.castFill = OmutDataBuilder.FindSprite("ui_cast_fill");
            skin.biteBanner = OmutDataBuilder.FindSprite("ui_bite_banner");
            skin.castAim = OmutDataBuilder.FindSprite("fx_cast_aim");
            skin.sackBack = OmutDataBuilder.FindSprite("hero_sack_back");
            skin.sackSide = OmutDataBuilder.FindSprite("hero_sack_side");
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
        }

        [InitializeOnLoadMethod]
        private static void AutoSyncFishingUiSkin()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                UiSkin skin = AssetDatabase.LoadAssetAtPath<UiSkin>(UiSkinPath);
                if (skin == null || (skin.fishFrame != null && skin.castAim != null && skin.biteBanner != null
                    && skin.sackBack != null && skin.sackSide != null))
                    return;
                if (OmutDataBuilder.FindSprite("ui_fish_frame") == null)
                    return;
                ArtImportSettings.FixBorders();
                ArtImportSettings.FixPivots();
                EnsureUiSkin();
            };
        }

        public const string UnlitMaterialPath = "Assets/Art/Materials/SpriteUnlit.mat";

        // Материал спрайтов без освещения (туман, метки эхолота, значок поклёвки видны в темноте).
        private static void EnsureUnlitMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            if (material == null)
            {
                OmutDataBuilder.EnsureFolder("Assets/Art/Materials");
                material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
                AssetDatabase.CreateAsset(material, UnlitMaterialPath);
            }

            GameDatabase db = Database;
            db.unlitMaterial = material;
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }

        public static Light2D PointLight(Transform parent, string name, Vector2 localPosition, float radius, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.2f;
            light.intensity = intensity;
            light.color = color;
            light.falloffIntensity = 0.6f;
            return light;
        }

        // Свет на причале: маяк (безопасная зона), окна хаты, лампа гаража.
        static partial void BuildWorldExtras(Transform world, System.Random random)
        {
            Transform dock = world.Find("Dock");
            Transform lighthouse = dock.Find("Lighthouse");
            Light2D beacon = PointLight(lighthouse, "Beacon", new Vector2(0f, 9.3f), 11f, 1.3f, new Color(1f, 0.9f, 0.65f));
            beacon.gameObject.AddComponent<NightLight>().Setup(true, 9f, 0f);

            Light2D hut = PointLight(dock.Find("Hut"), "Windows", new Vector2(0f, 1.2f), 4f, 0.9f, new Color(1f, 0.75f, 0.45f));
            hut.gameObject.AddComponent<NightLight>().Setup(false, 0f, 0.2f);

            Light2D garage = PointLight(dock.Find("Garage"), "Lamp", new Vector2(0f, 0.8f), 3.5f, 0.9f, new Color(1f, 0.8f, 0.5f));
            garage.gameObject.AddComponent<NightLight>().Setup(false, 0f, 0.1f);

            // Фонари на мостках, как на карте Ульяны.
            Vector2[] lamps = { new Vector2(1.3f, -11.6f), new Vector2(5.8f, -11.6f), new Vector2(-5.2f, -18.0f), new Vector2(16.7f, -14.0f) };
            for (int i = 0; i < lamps.Length; i++)
            {
                Light2D lamp = PointLight(dock, "PierLamp" + i, lamps[i], 2.6f, 0.9f, new Color(1f, 0.8f, 0.5f));
                lamp.gameObject.AddComponent<NightLight>().Setup(false, 0f, 0.15f);
            }

            // Водоворот Хозяина Омута в центре омута (появляется ночью после письма деда).
            var boss = new GameObject("BossWhirlpool");
            boss.transform.SetParent(world, false);
            boss.transform.position = BossCenter;
            BossEncounter encounter = boss.AddComponent<BossEncounter>();
            SetRef(encounter, "rippleSprite", OmutDataBuilder.FindSprite("fx_ripple"));
            SetRef(encounter, "unlitMaterial", Database.unlitMaterial);

            SpriteRenderer chest = Solid(dock, "DockChest", "obj_dock_chest", ChestPosition, new Vector2(1.3f, 0.5f), new Vector2(0f, 0.25f));
            SetRef(chest.gameObject.AddComponent<DockChest>(), "sprite", chest);

            Transform hero = dock.Find("Hero");
            EnsureComponent<HeldItemView>(hero.gameObject).Setup(hero.GetComponent<SpriteRenderer>());
            Light2D heroLight = PointLight(hero, "WalkerLight", new Vector2(0f, 0.6f), 2.2f, 0.7f, new Color(1f, 0.85f, 0.6f));
            heroLight.enabled = false;
        }

        static partial void SetupBoat(BoatController boat)
        {
            Transform old = boat.transform.Find("LanternLight");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            // Опора лодки снизу (вид 45°): коллайдер по корпусу у воды, фонарь на палубе.
            var capsule = boat.GetComponent<CapsuleCollider2D>();
            if (capsule != null)
            {
                capsule.size = new Vector2(1.8f, 0.6f);
                capsule.offset = new Vector2(0f, 0.35f);
            }

            // Фонарь на мачте лодки Ульяны (справа сверху).
            Light2D light = PointLight(boat.transform, "LanternLight", new Vector2(0.75f, 1.0f), 2.5f, 1.1f, new Color(1f, 0.85f, 0.55f));
            Lantern lantern = EnsureComponent<Lantern>(boat.gameObject);
            SetRef(lantern, "lanternLight", light);

            // Сымон сидит в лодке с удочкой.
            EnsureComponent<BoatRider>(boat.gameObject).Setup(boat.GetComponentInChildren<SpriteRenderer>(),
                OmutDataBuilder.FindSprite("hero_symon_sit"), OmutDataBuilder.FindSprite("item_rod_bamboo"),
                OmutDataBuilder.FindSprite("hero_symon_up_sit"));

            // Водный след при движении.
            EnsureComponent<BoatWake>(boat.gameObject).Setup(OmutDataBuilder.FindSprite("fx_ripple") ?? OmutDataBuilder.FindSprite("fx_soft_circle"));
            EditorUtility.SetDirty(boat);
        }

        static partial void BuildMoreDockPeople(Transform dock)
        {
            GameObject mikhalych = Npc(dock, "Mikhalych", "npc_mikhalych", MikhalychPosition);
            AddMikhalych(mikhalych).Setup(Omut.NPC.NpcId.Mikhalych, "Михалыч", OmutDataBuilder.FindSprite("npc_mikhalych_portrait"),
                Database.FindDialogue("mikhalych_first"),
                new System.Collections.Generic.List<string> { "Ну что, лодка цела?", "Железо привёз?", "Мотор слышу издалека. Заходи." });

            // Персонажи Ульяны: соседка пани Ядвига гуляет у дома, дед Язэп появляется после финала.
            GameObject yadviga = Npc(dock, "Yadviga", "npc_yadviga", YadvigaPosition);
            yadviga.AddComponent<Omut.NPC.Npc>().Setup(Omut.NPC.NpcId.Yadviga, "Пани Ядвига", OmutDataBuilder.FindSprite("npc_yadviga_portrait"),
                Database.FindDialogue("yadviga_first"),
                new System.Collections.Generic.List<string> { "Чай пил сегодня?", "Тарас опять ворчит? Он добрый, просто старый.", "Язэп любил вечером сидеть на мостках.", "Береги себя на воде, детка." });

            GameObject yazep = Npc(dock, "Yazep", "npc_yazep", YazepPosition);
            yazep.AddComponent<Omut.NPC.Yazep>().Setup(Omut.NPC.NpcId.Yazep, "Язэп", OmutDataBuilder.FindSprite("npc_yazep_portrait"),
                Database.FindDialogue("yazep_first"),
                new System.Collections.Generic.List<string> { "Озеро стало тише. Слышишь?", "Тарас всё не простит мне ту щуку.", "Лови, внук. А я посижу, посмотрю." });

            Animate(dock.Find("Taras").gameObject, "npc_taras", Vector2.zero, "");
            Animate(mikhalych, "npc_mikhalych", Vector2.zero, "");
            Animate(yadviga, "npc_yadviga", new Vector2(4f, 0f), "");
            Animate(yazep, "npc_yazep", Vector2.zero, Omut.World.BossEncounter.FinaleFlag);
        }

        // Кадры Ульяны: покой и два шага в три стороны.
        private static void Animate(GameObject npc, string name, Vector2 walk, string flag)
        {
            Sprite[] Frames(string dir) => new[]
            {
                OmutDataBuilder.FindSprite($"{name}_{dir}_idle"), OmutDataBuilder.FindSprite($"{name}_{dir}_walk_01"), OmutDataBuilder.FindSprite($"{name}_{dir}_walk_02")
            };
            EnsureComponent<Omut.NPC.NpcAnimator>(npc).Setup(npc.GetComponent<SpriteRenderer>(), Frames("down"), Frames("up"), Frames("side"), walk, flag);
        }

        private static Omut.NPC.Npc AddMikhalych(GameObject go) => go.AddComponent<Omut.NPC.Shipyard>();

        static partial void BuildUi(GameObject ui)
        {
            EnsureComponent<Hud>(ui);
            EnsureComponent<ShopUI>(ui);
            EnsureComponent<JournalUI>(ui);
            EnsureComponent<QuestLogUI>(ui);
            EnsureComponent<ShipyardUI>(ui);
            EnsureComponent<LoginUI>(ui);
            SetRef(EnsureComponent<PanicBar>(ui), "vignetteSprite", OmutDataBuilder.FindSprite("fx_vignette"));
            EnsureComponent<ScreenFader>(ui);
            EnsureComponent<MapUI>(ui).Setup(OmutDataBuilder.FindSprite("world_map"), Lake);
            EnsureComponent<ZoneBanner>(ui);
            EnsureComponent<CreditsUI>(ui);
            SetRef(EnsureComponent<DialogueUI>(ui), "heroPortrait", OmutDataBuilder.FindSprite("hero_symon_portrait"));
            SetRef(EnsureComponent<DialogueUI>(ui), "yazepPortrait", OmutDataBuilder.FindSprite("npc_yazep_portrait"));
            EnsureComponent<InventoryUI>(ui);

            // Подсказки: цели справа, стрелка к цели, таблички над жителями.
            EnsureComponent<Guide>(ui);

            // Панель предметов (1-6) и сумка (B).
            Sprite[] baits =
            {
                OmutDataBuilder.FindSprite("item_worm"), OmutDataBuilder.FindSprite("item_maggot"), OmutDataBuilder.FindSprite("item_dough"),
                OmutDataBuilder.FindSprite("item_spoon"), OmutDataBuilder.FindSprite("item_phosphor_spoon"), OmutDataBuilder.FindSprite("item_glow_leech")
            };
            EnsureComponent<Hotbar>(ui).SetSprites(OmutDataBuilder.FindSprite("item_rod_bamboo"), OmutDataBuilder.FindSprite("item_lantern"),
                OmutDataBuilder.FindSprite("item_thermos"), OmutDataBuilder.FindSprite("item_map"), baits);
            EnsureComponent<BagUI>(ui).SetSprites(OmutDataBuilder.FindSprite("item_rod_bamboo"), OmutDataBuilder.FindSprite("item_lantern"),
                OmutDataBuilder.FindSprite("item_thermos"), OmutDataBuilder.FindSprite("item_map"), OmutDataBuilder.FindSprite("item_scrap"),
                OmutDataBuilder.FindSprite("item_diary_page"), OmutDataBuilder.FindSprite("item_coin"), baits);
            EditorUtility.SetDirty(ui);
        }
    }
}

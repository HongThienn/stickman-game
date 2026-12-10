using System.Collections.Generic;
using System.IO;
using StickmanRPG.Core;
using StickmanRPG.Runtime;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace StickmanRPG.Editor
{
    public static class VerticalSliceSceneBuilder
    {
        private const string DataRoot = "Assets/_Game/Data";
        private const string ArtMaterialsRoot = "Assets/_Game/Art/Materials";
        private const string ScenesRoot = "Assets/_Game/Scenes";
        private const string ResourcesRoot = "Assets/_Game/Resources";

        [MenuItem("Tools/StickmanRPG/Build Vertical Slice")]
        public static void BuildAllMenu()
        {
            BuildAllInternal();
            EditorUtility.DisplayDialog("StickmanRPG", "Đã tạo xong toàn bộ Assets, Prefabs và 3 Scenes Vertical Slice!", "OK");
        }

        public static void BuildAllBatchmode()
        {
            BuildAllInternal();
            Debug.Log("VerticalSliceSceneBuilder: BuildAll completed successfully");
        }

        public static void BuildWindowsStandaloneBatchmode()
        {
            BuildAllInternal();

            string buildDir = Path.GetFullPath("Builds/Windows");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "StickmanAwakening.exe");

            var scenes = new[]
            {
                $"{ScenesRoot}/Bootstrap.unity",
                $"{ScenesRoot}/NewbieHub.unity",
                $"{ScenesRoot}/Field_01.unity"
            };

            var opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"Windows build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"Windows build succeeded: {exePath} ({report.summary.totalSize} bytes)");
        }

        private static void BuildAllInternal()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder("Assets/_Game/Art");
            EnsureFolder(ArtMaterialsRoot);
            EnsureFolder(DataRoot);
            EnsureFolder($"{DataRoot}/Elements");
            EnsureFolder($"{DataRoot}/Skills");
            EnsureFolder($"{DataRoot}/Items");
            EnsureFolder($"{DataRoot}/LootTables");
            EnsureFolder($"{DataRoot}/Enemies");
            EnsureFolder($"{DataRoot}/Quests");
            EnsureFolder($"{DataRoot}/Recipes");
            EnsureFolder($"{DataRoot}/UI");
            EnsureFolder(ScenesRoot);
            EnsureFolder(ResourcesRoot);

            var db = CreateOrLoadAsset<GameDatabaseSO>($"{ResourcesRoot}/GameDatabase.asset");
            db.TemplateUrpLit = CreateOrLoadShaderTemplateMaterial("Mat_Template_URP_Lit", "Universal Render Pipeline/Lit", Color.white);
            db.TemplateUrpUnlit = CreateOrLoadShaderTemplateMaterial("Mat_Template_URP_Unlit", "Universal Render Pipeline/Unlit", Color.white);
            db.TemplateUrpParticle = CreateOrLoadShaderTemplateMaterial("Mat_Template_URP_Particles", "Universal Render Pipeline/Particles/Unlit", Color.white);
            db.TemplateToonOutline = CreateOrLoadShaderTemplateMaterial("Mat_Template_ToonOutline", "Custom/StickmanToonOutline", new Color(0.2f, 0.22f, 0.28f, 1f));
            db.TemplateVfxAdditive = CreateOrLoadShaderTemplateMaterial("Mat_Template_VfxAdditive", "Custom/StickmanVfxAdditive", Color.white);
            db.TemplateWaterDome = CreateOrLoadShaderTemplateMaterial("Mat_Template_WaterDome", "Custom/StickmanWaterDome", new Color(0.20f, 0.72f, 1.0f, 1f));

            db.DesignTheme = CreateOrLoadAsset<UIDesignThemeSO>($"{DataRoot}/UI/UIDesignTheme.asset");
            UIDesignSpriteGenerator.GenerateAll(db.DesignTheme);
            VfxTextureGenerator.GenerateAll(db);
            db.ElementMatrix = CreateOrLoadAsset<ElementMatrixSO>($"{DataRoot}/Elements/ElementMatrix.asset");

            db.Skills = BuildSkills();
            db.Items = BuildItems();
            var itemMap = db.BuildItemDictionary();
            var lootTables = BuildLootTables(itemMap);
            db.Enemies = BuildEnemies(lootTables);
            db.Quests = BuildQuests(itemMap);
            db.Recipes = BuildRecipes(itemMap);
            GameAssetIconGenerator.GenerateAll(db);

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var volumeProfile = EnsureBloomVolumeProfile();
            BuildBootstrapScene(db, volumeProfile);
            BuildNewbieHubScene(db, volumeProfile);
            BuildField01Scene(db, volumeProfile);
            BuildDesignSystemShowcaseScene(db, volumeProfile);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesRoot}/Bootstrap.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/NewbieHub.unity", true),
                new EditorBuildSettingsScene($"{ScenesRoot}/Field_01.unity", true)
            };

            AssetDatabase.SaveAssets();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static T CreateOrLoadAsset<T>(string assetPath) where T : ScriptableObject
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;
            var created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static VolumeProfile EnsureBloomVolumeProfile()
        {
            string path = $"{DataRoot}/StickmanBloomProfile.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (!profile.TryGet<Bloom>(out var bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.75f);
            bloom.scatter.Override(0.68f);

            if (!profile.TryGet<Tonemapping>(out var tone))
            {
                tone = profile.Add<Tonemapping>(true);
            }
            tone.mode.Override(TonemappingMode.ACES);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static List<SkillDefinitionSO> BuildSkills()
        {
            var list = new List<SkillDefinitionSO>();
            list.Add(MakeSkill("skill_slash_flurry", "Chém Liên Hoàn", "Tung 3 nhát chém tốc độ cao kèm tia lửa Kim (Video 2).", ElementType.Kim, SkillVisualStyle.SlashFlurry, SkillRoleTag.Offensive, true, 16, 7, 8, 3.0f, 3.5f, 2.5f, StatusEffectType.ArmorPierce, 0, 0));
            list.Add(MakeSkill("skill_dash_wind", "Lướt Né Xung Kích", "Lao nhanh về trước tạo sóng xung kích Phong đẩy lùi kẻ địch.", ElementType.Phong, SkillVisualStyle.DashShockwave, SkillRoleTag.Mobility, true, 12, 5, 10, 4.5f, 4.5f, 2.8f, StatusEffectType.Knockback, 0, 0));
            list.Add(MakeSkill("skill_fire_beam", "Hỏa Quang Pháo", "Tụ cầu năng lượng phóng tia Hỏa bùng nổ tầm xa (Video 1).", ElementType.Hoa, SkillVisualStyle.ElementalBeam, SkillRoleTag.Offensive, false, 24, 9, 16, 5.5f, 9.5f, 2.6f, StatusEffectType.Burn, 0, 0));
            list.Add(MakeSkill("skill_light_pillar", "Pháp Trận Quang Khiên", "Triệu hồi vòng tròn ánh sáng giáng trụ Quang và tạo khiên hộ thể (Video 1).", ElementType.Quang, SkillVisualStyle.LightCirclePillar, SkillRoleTag.Support, false, 14, 6, 18, 8.0f, 3.5f, 3.4f, StatusEffectType.Shield, 0, 45));
            list.Add(MakeSkill("skill_void_vortex", "Hố Đen Trọng Lực", "Tạo hố đen Ám hút kẻ địch vào tâm rồi phát nổ sét tím (Video 1).", ElementType.Am, SkillVisualStyle.GravityVortex, SkillRoleTag.Offensive, false, 26, 10, 20, 7.0f, 6.0f, 3.6f, StatusEffectType.LifeSteal, 0, 0));
            list.Add(MakeSkill("skill_water_dome", "Thủy Hoàn Trị Liệu", "Tạo vòng gợn sóng Thủy hồi phục HP và tăng khả năng sống sót (Video 1).", ElementType.Thuy, SkillVisualStyle.WaterHealDome, SkillRoleTag.Support, false, 0, 0, 15, 9.0f, 3.0f, 3.2f, StatusEffectType.HealOverTime, 48, 0));
            return list;
        }

        private static SkillDefinitionSO MakeSkill(
            string id, string name, string desc, ElementType elem, SkillVisualStyle style, SkillRoleTag role,
            bool isPhys, int baseDmg, int dmgPerRank, int mp, float cd, float range, float radius,
            StatusEffectType status, int heal, int shield)
        {
            var s = CreateOrLoadAsset<SkillDefinitionSO>($"{DataRoot}/Skills/{id}.asset");
            s.SkillId = id;
            s.DisplayName = name;
            s.Description = desc;
            s.Element = elem;
            s.VisualStyle = style;
            s.RoleTag = role;
            s.IsPhysical = isPhys;
            s.BaseDamage = baseDmg;
            s.DamagePerRank = dmgPerRank;
            s.ManaCost = mp;
            s.Cooldown = cd;
            s.Range = range;
            s.Radius = radius;
            s.StatusEffect = status;
            s.HealAmount = heal;
            s.ShieldAmount = shield;
            s.UpgradeMaterialId = "mat_core_shard";
            s.UpgradeMaterialCostPerRank = 3;
            EditorUtility.SetDirty(s);
            return s;
        }

        private static List<ItemDefinitionSO> BuildItems()
        {
            var list = new List<ItemDefinitionSO>();

            // Weapons (Starter + Drops + Crafted)
            list.Add(MakeGear("wpn_starter_sword", "Kiếm Tập Sự", "Thanh kiếm cân bằng cho người mới.", ItemCategory.Weapon, ItemRarity.Common, EquipmentSlotType.Weapon, WeaponArchetype.Sword, ElementType.None, 10, 0, 0, 0, 0f, 0f, "Trang bị tân thủ"));
            list.Add(MakeGear("wpn_starter_spear", "Thương Tập Sự", "Tầm đánh xa, đâm và quét diện rộng.", ItemCategory.Weapon, ItemRarity.Common, EquipmentSlotType.Weapon, WeaponArchetype.Spear, ElementType.None, 10, 0, 0, 0, 0.03f, 0f, "Trang bị tân thủ"));
            list.Add(MakeGear("wpn_starter_hammer", "Búa Nặng Tập Sự", "Đòn nặng cực mạnh, dễ đẩy lùi kẻ địch.", ItemCategory.Weapon, ItemRarity.Common, EquipmentSlotType.Weapon, WeaponArchetype.HeavyHammer, ElementType.None, 13, 0, 10, 0, -0.02f, 0f, "Trang bị tân thủ"));
            list.Add(MakeGear("wpn_starter_staff", "Trượng Tập Sự", "Tăng sát thương phép và hỗ trợ.", ItemCategory.Weapon, ItemRarity.Common, EquipmentSlotType.Weapon, WeaponArchetype.Staff, ElementType.None, 3, 12, 0, 0, 0f, 0f, "Trang bị tân thủ"));

            list.Add(MakeGear("wpn_fire_sword", "Kiếm Lửa Rạn Nứt", "Cộng hưởng mạnh khi dùng cùng kỹ năng Hỏa.", ItemCategory.Weapon, ItemRarity.Rare, EquipmentSlotType.Weapon, WeaponArchetype.Sword, ElementType.Hoa, 16, 4, 0, 0, 0.02f, 0.04f, "Rơi từ Boss / Rèn đúc"));
            list.Add(MakeGear("wpn_light_staff", "Trượng Lõi Sáng", "Tăng mạnh sát thương phép hệ Quang.", ItemCategory.Weapon, ItemRarity.Rare, EquipmentSlotType.Weapon, WeaponArchetype.Staff, ElementType.Quang, 4, 18, 15, 0, 0f, 0.03f, "Rơi từ Boss Thủ Vệ"));
            list.Add(MakeGear("wpn_boss_hammer", "Búa Thổ Thủ Vệ", "Vũ khí đặc trưng của Thủ Vệ Bãi Tập.", ItemCategory.Weapon, ItemRarity.Epic, EquipmentSlotType.Weapon, WeaponArchetype.HeavyHammer, ElementType.Tho, 24, 0, 45, 5, 0f, 0.06f, "Rơi từ Boss Thủ Vệ", reqLv: 5));

            // Armor & Accessories covering all 9 main slots
            list.Add(MakeGear("eq_helm_apprentice", "Mũ Võ Sinh", "Bảo vệ đầu cơ bản.", ItemCategory.Equipment, ItemRarity.Common, EquipmentSlotType.Helmet, WeaponArchetype.Unarmed, ElementType.None, 0, 0, 20, 3, 0f, 0f, "Nhiệm vụ tân thủ"));
            list.Add(MakeGear("eq_armor_apprentice", "Giáp Vải Tập Sự", "Tăng sinh lực và phòng thủ.", ItemCategory.Equipment, ItemRarity.Uncommon, EquipmentSlotType.Armor, WeaponArchetype.Unarmed, ElementType.Kim, 0, 0, 45, 6, 0f, 0f, "Quái thường / Nhiệm vụ"));
            list.Add(MakeGear("eq_gloves_apprentice", "Găng Tay Võ Sinh", "Tăng lực đòn cận chiến.", ItemCategory.Equipment, ItemRarity.Rare, EquipmentSlotType.Gloves, WeaponArchetype.Unarmed, ElementType.Hoa, 5, 0, 15, 2, 0f, 0.04f, "Quái tinh anh"));
            list.Add(MakeGear("eq_boots_swift", "Giày Bứt Tốc", "Tăng tốc độ di chuyển khi né và truy đuổi.", ItemCategory.Equipment, ItemRarity.Rare, EquipmentSlotType.Boots, WeaponArchetype.Unarmed, ElementType.Phong, 0, 0, 15, 2, 0.12f, 0f, "Boss Thủ Vệ"));
            list.Add(MakeGear("acc_pendant_epic", "Dây Chuyền Nhật Thực", "Phụ kiện sử thi tăng cả vật lý lẫn phép.", ItemCategory.Equipment, ItemRarity.Epic, EquipmentSlotType.Necklace, WeaponArchetype.Unarmed, ElementType.Quang, 6, 8, 35, 3, 0f, 0.05f, "Boss Thủ Vệ", reqLv: 5));
            list.Add(MakeGear("acc_lucky_ring", "Nhẫn May Mắn Cũ", "Tăng tỷ lệ chí mạng khi farm đồ.", ItemCategory.Equipment, ItemRarity.Uncommon, EquipmentSlotType.Ring1, WeaponArchetype.Unarmed, ElementType.None, 2, 2, 10, 1, 0f, 0.06f, "Rương Kho Báu Ẩn"));
            list.Add(MakeGear("acc_charm_vital", "Ngọc Bội Hộ Mệnh", "Tăng HP và phòng thủ bền bỉ.", ItemCategory.Equipment, ItemRarity.Rare, EquipmentSlotType.Charm, WeaponArchetype.Unarmed, ElementType.Tho, 0, 0, 50, 5, 0f, 0f, "Quái tinh anh"));

            // Materials & Consumables
            list.Add(MakeMaterial("mat_core_shard", "Mảnh Lõi Quái", "Nguyên liệu cơ bản để cường hóa trang bị và nâng kỹ năng.", ItemCategory.Material, ItemRarity.Common, "Rơi 100% từ quái thường"));
            list.Add(MakeMaterial("mat_guardian_core", "Lõi Thủ Vệ", "Vật phẩm đặc trưng rơi 100% từ Boss Thủ Vệ Bãi Tập.", ItemCategory.Material, ItemRarity.Epic, "Rơi 100% từ Boss Thủ Vệ"));
            list.Add(MakeMaterial("mat_raw_ore", "Quặng Thô", "Khai thác từ mỏ đá dùng cho nghề Rèn đúc.", ItemCategory.Material, ItemRarity.Common, "Khai khoáng / Quái"));
            list.Add(MakeMaterial("mat_green_ore", "Quặng Xanh", "Quặng hiếm tăng sức mạnh rèn vũ khí.", ItemCategory.Material, ItemRarity.Uncommon, "Rương ẩn / Tinh anh"));
            list.Add(MakeMaterial("mat_herb_leaf", "Thảo Dược Rạn Nứt", "Nguyên liệu chính dùng cho nghề Chế dược.", ItemCategory.Material, ItemRarity.Common, "Thu thập ngoài bãi"));

            list.Add(MakeConsumable("con_hp_small", "Thuốc Hồi Phục Nhỏ", "Hồi ngay 60 HP.", ItemRarity.Common, 60, 10));
            list.Add(MakeConsumable("con_hp_alchemy", "Thuốc Hồi Sinh Lực (Chế Dược)", "Hồi 140 HP và 35 MP.", ItemRarity.Uncommon, 140, 35));

            return list;
        }

        private static ItemDefinitionSO MakeGear(
            string id, string name, string desc, ItemCategory cat, ItemRarity rarity, EquipmentSlotType slot,
            WeaponArchetype wpnArch, ElementType elem, int pAtk, int mAtk, int hp, int def, float moveSpd, float crit, string source, int reqLv = 1)
        {
            var item = CreateOrLoadAsset<ItemDefinitionSO>($"{DataRoot}/Items/{id}.asset");
            item.ItemId = id;
            item.DisplayName = name;
            item.Description = desc;
            item.RequiredLevel = Mathf.Max(1, reqLv);
            item.Category = cat;
            item.Rarity = rarity;
            item.Slot = slot;
            item.WeaponArchetype = wpnArch;
            item.Element = elem;
            item.BasePhysicalAtk = pAtk;
            item.BaseMagicAtk = mAtk;
            item.BaseMaxHp = hp;
            item.BaseDefense = def;
            item.BaseMoveSpeedBonus = moveSpd;
            item.BaseCritBonus = crit;
            item.SourceLabel = source;
            item.UpgradeMaterialId = "mat_core_shard";
            item.SalvageMaterialId = "mat_core_shard";
            item.SalvageMaterialYield = (int)rarity + 2;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static ItemDefinitionSO MakeMaterial(string id, string name, string desc, ItemCategory cat, ItemRarity rarity, string source)
        {
            var item = CreateOrLoadAsset<ItemDefinitionSO>($"{DataRoot}/Items/{id}.asset");
            item.ItemId = id;
            item.DisplayName = name;
            item.Description = desc;
            item.Category = cat;
            item.Rarity = rarity;
            item.SourceLabel = source;
            EditorUtility.SetDirty(item);
            return item;
        }

        private static ItemDefinitionSO MakeConsumable(string id, string name, string desc, ItemRarity rarity, int healHp, int healMp)
        {
            var item = CreateOrLoadAsset<ItemDefinitionSO>($"{DataRoot}/Items/{id}.asset");
            item.ItemId = id;
            item.DisplayName = name;
            item.Description = desc;
            item.Category = ItemCategory.Consumable;
            item.Rarity = rarity;
            item.HealHpAmount = healHp;
            item.HealMpAmount = healMp;
            item.SourceLabel = "Rơi từ quái / Chế dược";
            EditorUtility.SetDirty(item);
            return item;
        }

        private static Dictionary<string, LootTableSO> BuildLootTables(Dictionary<string, ItemDefinitionSO> items)
        {
            var dict = new Dictionary<string, LootTableSO>();

            var normal = CreateOrLoadAsset<LootTableSO>($"{DataRoot}/LootTables/Loot_Normal.asset");
            normal.TableId = "loot_normal";
            normal.MaxDropsPerKill = 2; // Cap k = 2 cho quái thường
            normal.Entries = new List<LootEntry>
            {
                new LootEntry { Item = items["mat_core_shard"], DropChance = 1.0f, MinQuantity = 1, MaxQuantity = 2, Priority = 10 },
                new LootEntry { Item = items["con_hp_small"], DropChance = 0.35f, MinQuantity = 1, MaxQuantity = 1, Priority = 5 },
                new LootEntry { Item = items["mat_raw_ore"], DropChance = 0.25f, MinQuantity = 1, MaxQuantity = 2, Priority = 4 },
                new LootEntry { Item = items["eq_armor_apprentice"], DropChance = 0.12f, MinQuantity = 1, MaxQuantity = 1, Priority = 8 }
            };
            EditorUtility.SetDirty(normal);
            dict["normal"] = normal;

            var elite = CreateOrLoadAsset<LootTableSO>($"{DataRoot}/LootTables/Loot_Elite.asset");
            elite.TableId = "loot_elite";
            elite.MaxDropsPerKill = 3; // Cap k = 3 cho tinh anh
            elite.Entries = new List<LootEntry>
            {
                new LootEntry { Item = items["mat_core_shard"], DropChance = 1.0f, MinQuantity = 2, MaxQuantity = 3, Priority = 10 },
                new LootEntry { Item = items["mat_green_ore"], DropChance = 0.65f, MinQuantity = 1, MaxQuantity = 2, Priority = 6 },
                new LootEntry { Item = items["eq_gloves_apprentice"], DropChance = 0.35f, MinQuantity = 1, MaxQuantity = 1, Priority = 8 },
                new LootEntry { Item = items["acc_charm_vital"], DropChance = 0.25f, MinQuantity = 1, MaxQuantity = 1, Priority = 9 }
            };
            EditorUtility.SetDirty(elite);
            dict["elite"] = elite;

            var boss = CreateOrLoadAsset<LootTableSO>($"{DataRoot}/LootTables/Loot_Boss.asset");
            boss.TableId = "loot_boss";
            boss.MaxDropsPerKill = 3; // Cap k = 3 cho boss
            boss.Entries = new List<LootEntry>
            {
                new LootEntry { Item = items["mat_guardian_core"], DropChance = 1.0f, MinQuantity = 1, MaxQuantity = 1, Priority = 15 },
                new LootEntry { Item = items["wpn_fire_sword"], DropChance = 0.45f, MinQuantity = 1, MaxQuantity = 1, Priority = 12 },
                new LootEntry { Item = items["wpn_light_staff"], DropChance = 0.35f, MinQuantity = 1, MaxQuantity = 1, Priority = 11 },
                new LootEntry { Item = items["eq_boots_swift"], DropChance = 0.30f, MinQuantity = 1, MaxQuantity = 1, Priority = 9 },
                new LootEntry { Item = items["acc_pendant_epic"], DropChance = 0.20f, MinQuantity = 1, MaxQuantity = 1, Priority = 13 }
            };
            EditorUtility.SetDirty(boss);
            dict["boss"] = boss;

            return dict;
        }

        private static List<EnemyDefinitionSO> BuildEnemies(Dictionary<string, LootTableSO> loot)
        {
            var list = new List<EnemyDefinitionSO>();
            list.Add(MakeEnemy("dummy_target", "Bao Tập Chiến Đấu", EnemyTier.Dummy, ElementType.None, 1, 9999, 0, 5, 0f, 0f, 0f, 2.0f, 0, null, new Color(0.55f, 0.45f, 0.32f), 1.0f));
            list.Add(MakeEnemy("mob_crystal", "Lính Tinh Thể", EnemyTier.Normal, ElementType.Kim, 3, 95, 11, 4, 3.3f, 11f, 2.1f, 2.0f, 38, loot["normal"], new Color(0.32f, 0.36f, 0.44f), 1.0f));
            list.Add(MakeEnemy("mob_rift_scout", "Vệ Binh Rạn Nứt", EnemyTier.Normal, ElementType.Moc, 5, 115, 13, 6, 3.6f, 11f, 2.2f, 1.9f, 46, loot["normal"], new Color(0.24f, 0.40f, 0.28f), 1.05f));
            list.Add(MakeEnemy("elite_captain", "Thủ Lĩnh Rạn Nứt (Tinh Anh)", EnemyTier.Elite, ElementType.Hoa, 8, 240, 18, 10, 3.8f, 13f, 2.6f, 1.8f, 110, loot["elite"], new Color(0.55f, 0.20f, 0.16f), 1.25f));
            list.Add(MakeEnemy("boss_thuve", "Thủ Vệ Bãi Tập", EnemyTier.Boss, ElementType.Tho, 10, 520, 22, 14, 3.7f, 15f, 3.4f, 1.6f, 260, loot["boss"], new Color(0.22f, 0.18f, 0.26f), 1.55f));
            return list;
        }

        private static EnemyDefinitionSO MakeEnemy(
            string id, string name, EnemyTier tier, ElementType elem, int lv, int hp, int atk, int def,
            float spd, float aggro, float range, float cd, int xp, LootTableSO loot, Color col, float scale)
        {
            var e = CreateOrLoadAsset<EnemyDefinitionSO>($"{DataRoot}/Enemies/{id}.asset");
            e.EnemyId = id;
            e.DisplayName = name;
            e.Tier = tier;
            e.Element = elem;
            e.Level = lv;
            e.MaxHp = hp;
            e.AttackPower = atk;
            e.Defense = def;
            e.MoveSpeed = spd;
            e.AggroRange = aggro;
            e.AttackRange = range;
            e.AttackCooldown = cd;
            e.XpReward = xp;
            e.LootTable = loot;
            e.PrimaryColor = col;
            e.VisualScale = scale;
            EditorUtility.SetDirty(e);
            return e;
        }

        private static List<QuestDefinitionSO> BuildQuests(Dictionary<string, ItemDefinitionSO> items)
        {
            var list = new List<QuestDefinitionSO>();
            list.Add(MakeQuest("quest_01_hub", "1. Làm Quen Khu Tân Thủ", "Nhấn [E] nói chuyện với Võ Sư Hướng Dẫn hoặc thăm Lò Rèn.", QuestObjectiveType.VisitHubPoints, "", 1, 50, items["con_hp_small"], 2, null, "quest_02_dummy"));
            list.Add(MakeQuest("quest_02_dummy", "2. Thử Vũ Khí & Combo", "Đánh Bao Tập 3 lần bằng LMB Combo hoặc RMB Đòn Nặng.", QuestObjectiveType.HitDummyCombo, "dummy", 3, 65, items["mat_core_shard"], 3, null, "quest_03_defense"));
            list.Add(MakeQuest("quest_03_defense", "3. Né Tránh & Phản Công", "Nhấn [Space] để né đòn (hoặc [F] đỡ/Parry khi ra bãi quái).", QuestObjectiveType.PerformDefenseMoves, "", 2, 70, items["eq_helm_apprentice"], 1, null, "quest_04_mobs"));
            list.Add(MakeQuest("quest_04_mobs", "4. Bãi Quái Đầu Tiên", "Đi qua Cổng tới Field 01 và hạ 3 Lính Tinh Thể.", QuestObjectiveType.KillEnemyType, "mob_crystal", 3, 110, items["mat_core_shard"], 3, null, "quest_05_stats"));
            list.Add(MakeQuest("quest_05_stats", "5. Tăng Sức Mạnh Vĩnh Viễn", "Mở bảng Chỉ Số [C], xem trước và Xác Nhận cộng điểm lên cấp.", QuestObjectiveType.AllocateStatPoints, "stats", 1, 60, items["wpn_fire_sword"], 1, "skill_void_vortex", "quest_06_equip"));
            list.Add(MakeQuest("quest_06_equip", "6. Trang Bị & Cường Hóa", "Mở [I] mặc trang bị mới hoặc [B] cường hóa vũ khí.", QuestObjectiveType.EquipAndUpgrade, "", 1, 80, items["con_hp_alchemy"], 2, "skill_water_dome", "quest_07_elite"));
            list.Add(MakeQuest("quest_07_elite", "7. Hạ Quái Tinh Anh", "Đánh bại Thủ Lĩnh Rạn Nứt (Tinh Anh) ở Field 01.", QuestObjectiveType.KillElite, "elite_captain", 1, 160, items["mat_core_shard"], 4, null, "quest_08_boss"));
            list.Add(MakeQuest("quest_08_boss", "8. Khiêu Chiến Boss Thủ Vệ", "Đánh bại Boss Thủ Vệ Bãi Tập ở đấu trường phía cuối Field 01!", QuestObjectiveType.KillBoss, "boss_thuve", 1, 350, items["acc_pendant_epic"], 1, null, ""));
            list.Add(MakeQuest("quest_09_boss_rematch", "Thử Thách Tái Đấu Thủ Vệ", "Nhiệm vụ phụ lặp lại: Hạ lại Boss Thủ Vệ Bãi Tập ở Field 01 để kiếm thêm XP & Quặng Xanh.", QuestObjectiveType.KillBoss, "boss_thuve", 1, 220, items["mat_green_ore"], 2, null, "", isRepeatable: true));
            return list;
        }

        private static QuestDefinitionSO MakeQuest(
            string id, string title, string desc, QuestObjectiveType type, string targetId, int count,
            int xp, ItemDefinitionSO rewardItem, int rewardQty, string unlockSkill, string nextId, bool isRepeatable = false)
        {
            var q = CreateOrLoadAsset<QuestDefinitionSO>($"{DataRoot}/Quests/{id}.asset");
            q.QuestId = id;
            q.Title = title;
            q.Description = desc;
            q.ObjectiveType = type;
            q.TargetId = targetId;
            q.RequiredCount = count;
            q.RewardXp = xp;
            q.RewardItem = rewardItem;
            q.RewardItemQuantity = rewardQty;
            q.RewardUnlockSkillId = unlockSkill;
            q.NextQuestId = nextId;
            q.IsRepeatable = isRepeatable;
            EditorUtility.SetDirty(q);
            return q;
        }

        private static List<CraftingRecipeSO> BuildRecipes(Dictionary<string, ItemDefinitionSO> items)
        {
            var list = new List<CraftingRecipeSO>();

            var r1 = CreateOrLoadAsset<CraftingRecipeSO>($"{DataRoot}/Recipes/Recipe_FireSword.asset");
            r1.RecipeId = "rec_fire_sword";
            r1.DisplayName = "Kiếm Lửa Rạn Nứt";
            r1.RequiredLifeSkill = LifeSkillType.SmithingMining;
            r1.OutputItem = items["wpn_fire_sword"];
            r1.OutputQuantity = 1;
            r1.Ingredients = new List<RecipeIngredient>
            {
                new RecipeIngredient { ItemId = "mat_raw_ore", DisplayName = "Quặng Thô", Quantity = 3 },
                new RecipeIngredient { ItemId = "mat_core_shard", DisplayName = "Mảnh Lõi Quái", Quantity = 2 }
            };
            EditorUtility.SetDirty(r1);
            list.Add(r1);

            var r2 = CreateOrLoadAsset<CraftingRecipeSO>($"{DataRoot}/Recipes/Recipe_BossHammer.asset");
            r2.RecipeId = "rec_boss_hammer";
            r2.DisplayName = "Búa Thổ Thủ Vệ";
            r2.RequiredLifeSkill = LifeSkillType.SmithingMining;
            r2.OutputItem = items["wpn_boss_hammer"];
            r2.OutputQuantity = 1;
            r2.Ingredients = new List<RecipeIngredient>
            {
                new RecipeIngredient { ItemId = "mat_guardian_core", DisplayName = "Lõi Thủ Vệ", Quantity = 1 },
                new RecipeIngredient { ItemId = "mat_green_ore", DisplayName = "Quặng Xanh", Quantity = 2 }
            };
            EditorUtility.SetDirty(r2);
            list.Add(r2);

            var r3 = CreateOrLoadAsset<CraftingRecipeSO>($"{DataRoot}/Recipes/Recipe_AlchemyPotion.asset");
            r3.RecipeId = "rec_alchemy_potion";
            r3.DisplayName = "Thuốc Hồi Sinh Lực (Chế Dược)";
            r3.RequiredLifeSkill = LifeSkillType.Alchemy;
            r3.OutputItem = items["con_hp_alchemy"];
            r3.OutputQuantity = 2;
            r3.Ingredients = new List<RecipeIngredient>
            {
                new RecipeIngredient { ItemId = "mat_herb_leaf", DisplayName = "Thảo Dược Rạn Nứt", Quantity = 2 }
            };
            EditorUtility.SetDirty(r3);
            list.Add(r3);

            return list;
        }

        private static void SetupLightingAndBloom(VolumeProfile profile, Color skyColor, float sunPitch = 48f)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = skyColor * 0.65f;

            var sunGo = new GameObject("Directional Light");
            var light = sunGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(1.0f, 0.96f, 0.90f);
            light.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(sunPitch, -35f, 0f);

            var volGo = new GameObject("GlobalVolume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
        }

        private static void BuildBootstrapScene(GameDatabaseSO db, VolumeProfile profile)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndBloom(profile, new Color(0.24f, 0.28f, 0.40f), 40f);

            var sessionGo = new GameObject("GameSession");
            var session = sessionGo.AddComponent<GameSession>();
            session.Database = db;

            // Pedestal & Preview Stickman
            var floor = CreateBlock("Pedestal", new Vector3(1.6f, -0.25f, 0f), new Vector3(3.2f, 0.5f, 3.2f), new Color(0.16f, 0.18f, 0.24f));
            var previewGo = new GameObject("PreviewStickman");
            previewGo.transform.position = new Vector3(1.6f, 0f, 0f);
            previewGo.transform.rotation = Quaternion.Euler(0, 165f, 0);
            var rig = previewGo.AddComponent<StickmanVisualRig>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.08f, 0.10f, 0.16f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0.4f, 1.85f, -4.2f);
            camGo.transform.LookAt(new Vector3(0.8f, 1.15f, 0f));
            camGo.AddComponent<AudioListener>();
            var bootCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            bootCamData.renderPostProcessing = true;

            var uiGo = new GameObject("CharacterCreatorUI");
            var creator = uiGo.AddComponent<CharacterCreatorUI>();
            creator.PreviewRig = rig;

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/Bootstrap.unity");
        }

        private static void BuildDesignSystemShowcaseScene(GameDatabaseSO db, VolumeProfile profile)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndBloom(profile, new Color(0.24f, 0.28f, 0.40f), 40f);

            var sessionGo = new GameObject("GameSession");
            var session = sessionGo.AddComponent<GameSession>();
            session.Database = db;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.051f, 0.067f, 0.102f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var showcaseGo = new GameObject("DesignSystemShowcaseUI");
            showcaseGo.AddComponent<DesignSystemShowcaseUI>();

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/DesignSystemShowcase.unity");
        }

        private static void BuildNewbieHubScene(GameDatabaseSO db, VolumeProfile profile)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndBloom(profile, new Color(0.38f, 0.48f, 0.60f), 50f);

            // Courtyard ground & training platform with stylized slate grid tile
            var gridTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Materials/floor_stylized_grid.png");
            CreateBlock("Ground_Courtyard", new Vector3(0f, -0.5f, 0f), new Vector3(44f, 1f, 44f), new Color(0.90f, 0.92f, 0.96f), null, gridTex, new Vector2(11f, 11f));
            CreateBlock("CenterRing", new Vector3(0f, 0.02f, 0f), new Vector3(10f, 0.05f, 10f), new Color(0.28f, 0.34f, 0.44f), null, null, null, true);

            // Boundary walls
            CreateBlock("Wall_N", new Vector3(0f, 2f, 22f), new Vector3(44f, 4f, 1f), new Color(0.18f, 0.20f, 0.25f));
            CreateBlock("Wall_S", new Vector3(0f, 2f, -22f), new Vector3(44f, 4f, 1f), new Color(0.18f, 0.20f, 0.25f));
            CreateBlock("Wall_E", new Vector3(22f, 2f, 0f), new Vector3(1f, 4f, 44f), new Color(0.18f, 0.20f, 0.25f));
            CreateBlock("Wall_W", new Vector3(-22f, 2f, 0f), new Vector3(1f, 4f, 44f), new Color(0.18f, 0.20f, 0.25f));

            // Spawn markers
            CreateSpawnMarker("Default", new Vector3(0f, 0.1f, -6f), Quaternion.identity);
            CreateSpawnMarker("FromField", new Vector3(0f, 0.1f, 14f), Quaternion.Euler(0, 180f, 0));

            // Player + Camera + HUD
            SpawnPlayerAndCamera(new Vector3(0f, 0.1f, -6f));

            // NPC Mentor
            var npcGo = new GameObject("NPC_VoSuHuongDan");
            npcGo.transform.position = new Vector3(-4.5f, 0f, 2f);
            npcGo.transform.rotation = Quaternion.Euler(0, 145f, 0);
            var npcRig = npcGo.AddComponent<StickmanVisualRig>();
            npcRig.BodyColor = new Color(0.85f, 0.78f, 0.65f);
            npcRig.AccentColor = new Color(1f, 0.8f, 0.2f);
            npcRig.NpcAccessory = NpcAccessoryKind.MentorCape;
            var npc = npcGo.AddComponent<NPCInteractable>();
            npc.NpcName = "Võ Sư Hướng Dẫn";
            npc.VisitPointId = "hub_mentor";
            npc.RoleKind = NpcRoleKind.Mentor;
            var npcBadge = npcGo.AddComponent<WorldOverheadBadge>();
            npcBadge.IsNpcBadge = true;
            npcBadge.NpcRole = NpcRoleKind.Mentor;
            npcBadge.DisplayLabel = "Võ Sư Hướng Dẫn";

            // NPC Blacksmith (near Forge Station)
            var smithGo = new GameObject("NPC_ThoRen");
            smithGo.transform.position = new Vector3(-8.8f, 0f, 5.2f);
            smithGo.transform.rotation = Quaternion.Euler(0, 115f, 0);
            var smithRig = smithGo.AddComponent<StickmanVisualRig>();
            smithRig.BodyColor = new Color(0.45f, 0.36f, 0.30f);
            smithRig.AccentColor = new Color(1f, 0.48f, 0.16f);
            smithRig.NpcAccessory = NpcAccessoryKind.BlacksmithApron;
            var smith = smithGo.AddComponent<NPCInteractable>();
            smith.NpcName = "Thợ Rèn Lửa Đỏ";
            smith.VisitPointId = "hub_forge";
            smith.RoleKind = NpcRoleKind.Blacksmith;
            var smithBadge = smithGo.AddComponent<WorldOverheadBadge>();
            smithBadge.IsNpcBadge = true;
            smithBadge.NpcRole = NpcRoleKind.Blacksmith;
            smithBadge.DisplayLabel = "Thợ Rèn Lửa Đỏ";

            // NPC Alchemist (near Alchemy Station)
            var alchNpcGo = new GameObject("NPC_NhaGiaKim");
            alchNpcGo.transform.position = new Vector3(-8.8f, 0f, -1.6f);
            alchNpcGo.transform.rotation = Quaternion.Euler(0, 75f, 0);
            var alchRig = alchNpcGo.AddComponent<StickmanVisualRig>();
            alchRig.BodyColor = new Color(0.28f, 0.42f, 0.36f);
            alchRig.AccentColor = new Color(0.30f, 0.92f, 0.62f);
            alchRig.NpcAccessory = NpcAccessoryKind.AlchemistScarf;
            var alchNpc = alchNpcGo.AddComponent<NPCInteractable>();
            alchNpc.NpcName = "Nhà Giả Kim";
            alchNpc.VisitPointId = "hub_alchemy";
            alchNpc.RoleKind = NpcRoleKind.Alchemist;
            var alchBadge = alchNpcGo.AddComponent<WorldOverheadBadge>();
            alchBadge.IsNpcBadge = true;
            alchBadge.NpcRole = NpcRoleKind.Alchemist;
            alchBadge.DisplayLabel = "Nhà Giả Kim";

            // Muted Villager background NPCs (TASK 2)
            SpawnVillager("NPC_DanLang_1", new Vector3(4.5f, 0f, -6f), 205f, "Võ Sinh Tập Sự");
            SpawnVillager("NPC_DanLang_2", new Vector3(-5.5f, 0f, -7.5f), 25f, "Người Qua Đường");

            // Forge Station
            var forgeGo = CreateBlock("ForgeStation", new Vector3(-11f, 0.7f, 6f), new Vector3(2.4f, 1.4f, 1.8f), new Color(0.55f, 0.24f, 0.12f), new Color(1f, 0.45f, 0.1f) * 1.4f, null, null, true);
            var forge = forgeGo.AddComponent<StationInteractable>();
            forge.Kind = StationInteractable.StationKind.Forge;
            forge.VisitPointId = "hub_forge";

            // Alchemy Station
            var alchGo = CreateBlock("AlchemyStation", new Vector3(-11f, 0.7f, -2f), new Vector3(2.2f, 1.4f, 1.8f), new Color(0.14f, 0.48f, 0.30f), new Color(0.2f, 1f, 0.55f) * 1.3f, null, null, true);
            var alch = alchGo.AddComponent<StationInteractable>();
            alch.Kind = StationInteractable.StationKind.Alchemy;
            alch.VisitPointId = "hub_alchemy";

            // Training Dummy (Bao Tập)
            var dummyDef = db.Enemies.Find(e => e.EnemyId == "dummy_target");
            var dummyGo = new GameObject("TrainingDummy");
            dummyGo.transform.position = new Vector3(9f, 0.1f, 2f);
            var dummyCc = dummyGo.AddComponent<CharacterController>();
            dummyCc.height = 2f;
            dummyCc.center = new Vector3(0, 1f, 0);
            var dummyRig = dummyGo.AddComponent<StickmanVisualRig>();
            var dummyEnemy = dummyGo.AddComponent<EnemyAIController>();
            dummyEnemy.Definition = dummyDef;
            var dummyBadge = dummyGo.AddComponent<WorldOverheadBadge>();
            dummyBadge.IsNpcBadge = false;
            dummyBadge.DisplayLabel = "Bia Tập (Lv.1)";

            // Portal to Field_01
            var portalGo = CreateBlock("Portal_ToField01", new Vector3(0f, 1.6f, 18.5f), new Vector3(4.0f, 3.2f, 0.6f), new Color(0.20f, 0.65f, 1.0f), new Color(0.25f, 0.80f, 1.0f) * 2.5f);
            var portal = portalGo.AddComponent<ScenePortal>();
            portal.TargetSceneName = "Field_01";
            portal.TargetSpawnTag = "FromHub";
            portal.DisplayLabel = "Vào Bãi Tập & Đồng Cỏ Rạn Nứt (Field 01)";

            var uiGo = new GameObject("UIManager");
            uiGo.AddComponent<UIManager>();
            uiGo.AddComponent<DialoguePanelUI>();
            uiGo.AddComponent<MapSystemUI>();

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/NewbieHub.unity");
        }

        private static void BuildField01Scene(GameDatabaseSO db, VolumeProfile profile)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupLightingAndBloom(profile, new Color(0.32f, 0.44f, 0.54f), 45f);

            // Genshin-inspired tiered starter valley: Lower meadow -> Mid terrace -> High hidden ridge -> Boss Arena
            var gridTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Game/Art/Materials/floor_stylized_grid.png");
            CreateBlock("Terrain_LowerField", new Vector3(0f, -0.5f, 15f), new Vector3(60f, 1f, 55f), new Color(0.68f, 0.85f, 0.65f), null, gridTex, new Vector2(15f, 14f));
            CreateBlock("Path_Stone", new Vector3(0f, 0.02f, 25f), new Vector3(5.5f, 0.06f, 65f), new Color(0.86f, 0.84f, 0.80f), null, gridTex, new Vector2(2f, 16f));

            // Mid terrace & ramp
            CreateBlock("Terrain_MidTerrace", new Vector3(-16f, 1.5f, 28f), new Vector3(22f, 3f, 22f), new Color(0.74f, 0.88f, 0.70f), null, gridTex, new Vector2(6f, 6f));
            var ramp1 = CreateBlock("Ramp_ToMid", new Vector3(-4f, 1.0f, 22f), new Vector3(5f, 0.5f, 10f), new Color(0.44f, 0.42f, 0.38f));
            ramp1.transform.rotation = Quaternion.Euler(-16f, 90f, 0f);

            // Hidden elevated ridge + hidden chest (Exploration!)
            CreateBlock("Terrain_HiddenRidge", new Vector3(20f, 3.0f, 18f), new Vector3(14f, 6f, 14f), new Color(0.65f, 0.70f, 0.78f), null, gridTex, new Vector2(4f, 4f));
            var ramp2 = CreateBlock("Ramp_HiddenPath", new Vector3(11f, 2.5f, 10f), new Vector3(4f, 0.5f, 12f), new Color(0.36f, 0.34f, 0.30f));
            ramp2.transform.rotation = Quaternion.Euler(-24f, -35f, 0f);

            // Boss Arena at northern end
            CreateBlock("Terrain_BossArena", new Vector3(0f, 0.0f, 62f), new Vector3(34f, 1.0f, 34f), new Color(0.56f, 0.52f, 0.66f), null, gridTex, new Vector2(9f, 9f));
            CreateBlock("BossArenaRing", new Vector3(0f, 0.52f, 62f), new Vector3(24f, 0.06f, 24f), new Color(0.36f, 0.22f, 0.28f), new Color(0.65f, 0.18f, 0.24f) * 0.45f, null, null, true);

            // Spawn point & Player
            CreateSpawnMarker("FromHub", new Vector3(0f, 0.1f, -6f), Quaternion.identity);
            CreateSpawnMarker("Default", new Vector3(0f, 0.1f, -6f), Quaternion.identity);
            SpawnPlayerAndCamera(new Vector3(0f, 0.1f, -6f));

            // Return portal to Hub
            var retPortalGo = CreateBlock("Portal_ToHub", new Vector3(0f, 1.6f, -11f), new Vector3(4.0f, 3.2f, 0.6f), new Color(0.20f, 0.85f, 0.55f), new Color(0.20f, 1f, 0.6f) * 2.2f);
            var retPortal = retPortalGo.AddComponent<ScenePortal>();
            retPortal.TargetSceneName = "NewbieHub";
            retPortal.TargetSpawnTag = "FromField";
            retPortal.DisplayLabel = "Quay Về Trung Tâm Tân Thủ";

            // Monster Camps (Pokexgame farm loop)
            var mobCrystal = db.Enemies.Find(e => e.EnemyId == "mob_crystal");
            var mobScout = db.Enemies.Find(e => e.EnemyId == "mob_rift_scout");
            var eliteCapt = db.Enemies.Find(e => e.EnemyId == "elite_captain");
            var bossDef = db.Enemies.Find(e => e.EnemyId == "boss_thuve");

            CreateCamp("Camp_Normal_1", mobCrystal, new Vector3(8f, 0.1f, 8f), 3, 4.5f, false);
            CreateCamp("Camp_Normal_2", mobScout, new Vector3(-8f, 0.1f, 16f), 3, 4.5f, false);
            CreateCamp("Camp_Elite_Terrace", eliteCapt, new Vector3(-16f, 3.1f, 28f), 1, 1f, false);
            CreateCamp("Camp_Boss_Arena", bossDef, new Vector3(0f, 0.6f, 64f), 1, 1f, true);

            // Gathering nodes (Mining + Alchemy)
            CreateGatheringNode("OreNode_1", LifeSkillType.SmithingMining, "mat_raw_ore", 2, new Vector3(13f, 0.6f, 2f), new Color(0.35f, 0.78f, 0.95f));
            CreateGatheringNode("OreNode_2", LifeSkillType.SmithingMining, "mat_raw_ore", 2, new Vector3(-14f, 3.5f, 34f), new Color(0.35f, 0.78f, 0.95f));
            CreateGatheringNode("HerbNode_1", LifeSkillType.Alchemy, "mat_herb_leaf", 2, new Vector3(-6f, 0.4f, 6f), new Color(0.25f, 0.95f, 0.45f));
            CreateGatheringNode("HerbNode_2", LifeSkillType.Alchemy, "mat_herb_leaf", 2, new Vector3(10f, 0.4f, 26f), new Color(0.25f, 0.95f, 0.45f));

            // Hidden Chest on elevated ridge
            var chestGo = CreateBlock("HiddenChest", new Vector3(21f, 6.5f, 19f), new Vector3(1.2f, 0.9f, 0.9f), new Color(0.95f, 0.75f, 0.2f), new Color(1f, 0.85f, 0.2f) * 1.4f, null, null, true);
            chestGo.AddComponent<HiddenChestInteractable>();

            var uiGo = new GameObject("UIManager");
            uiGo.AddComponent<UIManager>();
            uiGo.AddComponent<DialoguePanelUI>();
            uiGo.AddComponent<MapSystemUI>();

            EditorSceneManager.SaveScene(scene, $"{ScenesRoot}/Field_01.unity");
        }

        private static void SpawnVillager(string goName, Vector3 pos, float yaw, string npcName)
        {
            var vGo = new GameObject(goName);
            vGo.transform.position = pos;
            vGo.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var vRig = vGo.AddComponent<StickmanVisualRig>();
            vRig.BodyColor = new Color(0.38f, 0.40f, 0.45f);
            vRig.AccentColor = new Color(0.55f, 0.58f, 0.64f);
            vRig.NpcAccessory = NpcAccessoryKind.None;
            var vNpc = vGo.AddComponent<NPCInteractable>();
            vNpc.NpcName = npcName;
            vNpc.VisitPointId = "";
            vNpc.RoleKind = NpcRoleKind.Villager;
        }

        private static Material CreateOrLoadShaderTemplateMaterial(string assetName, string shaderName, Color color)
        {
            string path = $"{ArtMaterialsRoot}/{assetName}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            var shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Material CreateOrLoadMaterialAsset(string name, Color color, float smoothness = 0.35f, float metallic = 0.1f, Color? emission = null, Texture2D mainTex = null, Vector2? tiling = null, bool useToonOutline = false)
        {
            string safeName = name.Replace(" ", "_");
            string path = $"{ArtMaterialsRoot}/Mat_{safeName}.mat";
            string targetShaderName = useToonOutline ? "Custom/StickmanToonOutline" : "Universal Render Pipeline/Lit";
            var shader = Shader.Find(targetShaderName) ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_ShadeColor")) mat.SetColor("_ShadeColor", Color.Lerp(color * 0.5f, new Color(0.06f, 0.08f, 0.14f), 0.3f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            }

            if (emission.HasValue && emission.Value.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject CreateBlock(string name, Vector3 pos, Vector3 scale, Color color, Color? emission = null, Texture2D mainTex = null, Vector2? tiling = null, bool useToonOutline = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = CreateOrLoadMaterialAsset(name, color, 0.35f, 0.1f, emission, mainTex, tiling, useToonOutline);
            return go;
        }

        private static void CreateSpawnMarker(string tag, Vector3 pos, Quaternion rot)
        {
            var go = new GameObject($"Spawn_{tag}");
            go.transform.position = pos;
            go.transform.rotation = rot;
            var marker = go.AddComponent<SpawnPointMarker>();
            marker.SpawnTag = tag;
        }

        private static void SpawnPlayerAndCamera(Vector3 pos)
        {
            var playerGo = new GameObject("StickmanPlayer");
            playerGo.transform.position = pos;
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 2.0f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 1.0f, 0f);
            playerGo.AddComponent<StickmanVisualRig>();
            playerGo.AddComponent<LockOnSystem>();
            playerGo.AddComponent<CombatController>();
            playerGo.AddComponent<PlayerController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.45f, 0.65f, 0.85f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            var tpc = camGo.AddComponent<ThirdPersonCameraController>();
            tpc.Target = playerGo.transform;
        }

        private static void CreateCamp(string name, EnemyDefinitionSO def, Vector3 pos, int count, float spread, bool isBoss)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var spawner = go.AddComponent<EnemyCampSpawner>();
            spawner.EnemyDefinition = def;
            spawner.Count = count;
            spawner.SpreadRadius = spread;
            spawner.IsBossCamp = isBoss;
        }

        private static void CreateGatheringNode(string name, LifeSkillType type, string itemId, int qty, Vector3 pos, Color color)
        {
            var go = GameObject.CreatePrimitive(type == LifeSkillType.SmithingMining ? PrimitiveType.Cube : PrimitiveType.Sphere);
            go.name = name;
            go.transform.position = pos;
            go.transform.localScale = type == LifeSkillType.SmithingMining ? new Vector3(1.2f, 1.0f, 1.1f) : new Vector3(0.9f, 0.7f, 0.9f);
            go.GetComponent<Renderer>().sharedMaterial = CreateOrLoadMaterialAsset(name, color, 0.7f, 0.2f, color * 1.4f, null, null, true);
            var node = go.AddComponent<GatheringNode>();
            node.SkillType = type;
            node.RewardItemId = itemId;
            node.RewardQuantity = qty;
        }
    }
}

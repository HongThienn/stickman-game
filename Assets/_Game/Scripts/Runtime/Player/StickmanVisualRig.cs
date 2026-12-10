using System.Collections.Generic;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    public enum NpcAccessoryKind
    {
        None = 0,
        MentorCape = 1,
        BlacksmithApron = 2,
        AlchemistScarf = 3
    }

    public enum StickmanPoseState
    {
        Idle = 0,
        Run = 1,
        Combo1 = 2,
        Combo2 = 3,
        Combo3 = 4,
        HeavySlam = 5,
        Dodge = 6,
        Block = 7,
        ParryCounter = 8,
        CastSkill = 9,
        HitReact = 10,
        Death = 11
    }

    /// <summary>
    /// Dựng hình Stickman 3D có khớp cử động + socket vũ khí (Kiếm, Thương, Búa, Trượng, Cung) + giáp.
    /// Có thể thay bằng model/Animator từ Blender/Mixamo sau này mà không cần sửa logic combat.
    /// </summary>
    public class StickmanVisualRig : MonoBehaviour
    {
        public Color BodyColor = new Color(0.14f, 0.16f, 0.21f);
        public Color AccentColor = new Color(0.24f, 0.88f, 0.98f);
        public bool IsEnemyStyle = false;
        public NpcAccessoryKind NpcAccessory = NpcAccessoryKind.None;

        private Transform _rootRig;
        private Transform _torsoPivot;
        private Transform _headPivot;
        private Transform _leftArmPivot;
        private Transform _rightArmPivot;
        private Transform _leftLegPivot;
        private Transform _rightLegPivot;
        private Transform _weaponSocket;
        private Transform _headbandTail1;
        private Transform _headbandTail2;

        private GameObject _currentWeaponVisual;
        private TrailRenderer _weaponTrail;
        private GameObject _armorChestVisual;
        private GameObject _armorShoulderL;
        private GameObject _armorShoulderR;
        private GameObject _bracerL;
        private GameObject _bracerR;
        private GameObject _helmetVisual;

        private Material _bodyMat;
        private Material _accentMat;
        private Material _visorMat;
        private Material _steelArmorMat;
        private Material _weaponBladeMat;
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>();

        private StickmanPoseState _pose = StickmanPoseState.Idle;
        private float _poseTimer;
        private float _poseDuration = 0.35f;
        private float _runCycle;
        private float _flashTimer;
        private Color _flashColor;
        private Color _visorBaseColor;
        private ElementType _currentWeaponElement = ElementType.None;

        private static Shader _toonOutlineShader;
        private static Shader _urpLitShader;

        private void Awake()
        {
            if (_rootRig == null) BuildRig();
        }

        public static Material CreateUrpMaterial(Color baseColor, float smoothness = 0.45f, float metallic = 0.1f, Color? emission = null)
        {
            return CreateToonMaterial(baseColor, emission, 0.014f, 0.22f);
        }

        public static Material CreateToonMaterial(Color baseColor, Color? emission = null, float outlineWidth = 0.015f, float rimAlpha = 0.30f)
        {
            Material mat;
            var toonTmpl = GameSession.Instance != null && GameSession.Instance.Database != null
                ? GameSession.Instance.Database.TemplateToonOutline
                : null;
            if (toonTmpl != null)
            {
                mat = new Material(toonTmpl);
            }
            else
            {
                if (_toonOutlineShader == null) _toonOutlineShader = Shader.Find("Custom/StickmanToonOutline");
                if (_toonOutlineShader != null)
                {
                    mat = new Material(_toonOutlineShader);
                }
                else
                {
                    if (_urpLitShader == null)
                        _urpLitShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    mat = new Material(_urpLitShader);
                }
            }

            Color shadeColor = Color.Lerp(baseColor * 0.48f, new Color(0.06f, 0.08f, 0.14f), 0.32f);
            shadeColor.a = baseColor.a;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);
            if (mat.HasProperty("_ShadeColor")) mat.SetColor("_ShadeColor", shadeColor);
            if (mat.HasProperty("_OutlineWidth")) mat.SetFloat("_OutlineWidth", outlineWidth);
            if (mat.HasProperty("_OutlineColor")) mat.SetColor("_OutlineColor", new Color(0.03f, 0.04f, 0.07f, 1f));
            if (mat.HasProperty("_RimColor"))
                mat.SetColor("_RimColor", new Color(0.60f, 0.86f, 1.0f, rimAlpha));

            if (emission.HasValue && emission.Value.maxColorComponent > 0.01f)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emission.Value);
            }
            else if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.black);
            }
            return mat;
        }

        public void SetColors(Color bodyColor, Color accentColor)
        {
            BodyColor = bodyColor;
            AccentColor = accentColor;
            _visorBaseColor = AccentColor * 2.6f;
            if (_bodyMat != null)
            {
                Color shadeColor = Color.Lerp(BodyColor * 0.48f, new Color(0.06f, 0.08f, 0.14f), 0.32f);
                if (_bodyMat.HasProperty("_BaseColor")) _bodyMat.SetColor("_BaseColor", BodyColor);
                if (_bodyMat.HasProperty("_Color")) _bodyMat.SetColor("_Color", BodyColor);
                if (_bodyMat.HasProperty("_ShadeColor")) _bodyMat.SetColor("_ShadeColor", shadeColor);
            }
            if (_accentMat != null)
            {
                if (_accentMat.HasProperty("_BaseColor")) _accentMat.SetColor("_BaseColor", AccentColor);
                if (_accentMat.HasProperty("_EmissionColor")) _accentMat.SetColor("_EmissionColor", AccentColor * 1.4f);
            }
            if (_visorMat != null)
            {
                if (_visorMat.HasProperty("_BaseColor")) _visorMat.SetColor("_BaseColor", AccentColor);
                if (_visorMat.HasProperty("_EmissionColor")) _visorMat.SetColor("_EmissionColor", _visorBaseColor);
            }
        }

        public void BuildRig()
        {
            if (_rootRig != null) return;

            var existingRig = transform.Find("StickmanRig");
            if (existingRig != null)
            {
                if (Application.isPlaying) Destroy(existingRig.gameObject);
                else DestroyImmediate(existingRig.gameObject);
            }

            bool isHero = !IsEnemyStyle && NpcAccessory == NpcAccessoryKind.None;
            _visorBaseColor = AccentColor * 2.6f;
            _bodyMat = CreateToonMaterial(BodyColor, null, 0.016f, isHero ? 0.38f : 0.25f);
            _accentMat = CreateToonMaterial(AccentColor, AccentColor * 1.2f, 0.008f, 0.25f);
            _visorMat = CreateToonMaterial(Color.Lerp(AccentColor, Color.white, 0.35f), _visorBaseColor, 0.0f, 0.0f);
            _steelArmorMat = CreateToonMaterial(new Color(0.56f, 0.62f, 0.72f), null, 0.012f, 0.45f);
            _weaponBladeMat = CreateToonMaterial(new Color(0.84f, 0.90f, 0.98f), AccentColor * 0.9f, 0.011f, 0.5f);

            _rootRig = new GameObject("StickmanRig").transform;
            _rootRig.SetParent(transform, false);
            _rootRig.localPosition = Vector3.zero;

            // Pelvis / Center
            CreateSegment("Pelvis", _rootRig, new Vector3(0, 0.92f, 0), new Vector3(0.22f, 0.14f, 0.18f), PrimitiveType.Sphere, _bodyMat);

            // Torso pivot at pelvis
            _torsoPivot = new GameObject("TorsoPivot").transform;
            _torsoPivot.SetParent(_rootRig, false);
            _torsoPivot.localPosition = new Vector3(0, 0.95f, 0);

            CreateSegment("Spine", _torsoPivot, new Vector3(0, 0.28f, 0), new Vector3(0.17f, 0.30f, 0.15f), PrimitiveType.Capsule, _bodyMat);

            // Sculpted Fantasy Steel Chestplate (TASK 1 reference look)
            _armorChestVisual = CreateMeshSegment("ArmorChest", _torsoPivot, StylizedMeshFactory.GetChestplateMesh(), new Vector3(0, 0.12f, 0f), Vector3.one * 1.15f, _steelArmorMat);
            _armorChestVisual.SetActive(isHero);

            // Head + Curved Glowing Visor + Flowing Ninja Headband
            _headPivot = new GameObject("HeadPivot").transform;
            _headPivot.SetParent(_torsoPivot, false);
            _headPivot.localPosition = new Vector3(0, 0.64f, 0);
            CreateSegment("Head", _headPivot, new Vector3(0, 0.14f, 0), new Vector3(0.32f, 0.32f, 0.32f), PrimitiveType.Sphere, _bodyMat);

            // Glowing Visor slit on front of head
            CreateMeshSegment("Visor", _headPivot, StylizedMeshFactory.GetCurvedVisorMesh(), new Vector3(0, 0.145f, 0.002f), Vector3.one, _visorMat);
            // Headband wrapping cleanly around brow + rear knot + dual animated tails
            CreateMeshSegment("HeadbandRing", _headPivot, StylizedMeshFactory.GetHeadbandRingMesh(), new Vector3(0, 0.21f, 0), Vector3.one, _accentMat);
            CreateSegment("HeadbandKnot", _headPivot, new Vector3(0, 0.21f, -0.16f), new Vector3(0.065f, 0.065f, 0.065f), PrimitiveType.Sphere, _accentMat);

            if (!IsEnemyStyle)
            {
                var tail1Go = CreateMeshSegment("HeadbandTail1", _headPivot, StylizedMeshFactory.GetRibbonTailMesh(), new Vector3(-0.02f, 0.21f, -0.16f), Vector3.one, _accentMat, Quaternion.Euler(14f, -18f, 6f));
                _headbandTail1 = tail1Go.transform;
                var tail2Go = CreateMeshSegment("HeadbandTail2", _headPivot, StylizedMeshFactory.GetRibbonTailMesh(), new Vector3(0.02f, 0.19f, -0.16f), new Vector3(0.85f, 0.85f, 0.85f), _accentMat, Quaternion.Euler(24f, 16f, -8f));
                _headbandTail2 = tail2Go.transform;
            }

            _helmetVisual = CreateSegment("HelmetCrest", _headPivot, new Vector3(0, 0.33f, 0), new Vector3(0.08f, 0.14f, 0.26f), PrimitiveType.Cube, _steelArmorMat);
            _helmetVisual.SetActive(false);

            // Lightweight NPC accessories preserving stickman silhouette (TASK 2)
            BuildNpcAccessoryVisual();

            // Arms + Sculpted Pauldrons + Forearm Bracers
            _leftArmPivot = new GameObject("LeftArmPivot").transform;
            _leftArmPivot.SetParent(_torsoPivot, false);
            _leftArmPivot.localPosition = new Vector3(-0.19f, 0.50f, 0);
            CreateSegment("LeftArm", _leftArmPivot, new Vector3(0, -0.26f, 0), new Vector3(0.105f, 0.28f, 0.105f), PrimitiveType.Capsule, _bodyMat);
            _armorShoulderL = CreateMeshSegment("ShoulderL", _leftArmPivot, StylizedMeshFactory.GetPauldronMesh(), new Vector3(-0.02f, 0.02f, 0), Vector3.one, _steelArmorMat, Quaternion.Euler(0, 0, 18f));
            _armorShoulderL.SetActive(isHero);
            _bracerL = CreateSegment("BracerL", _leftArmPivot, new Vector3(0, -0.34f, 0), new Vector3(0.125f, 0.11f, 0.125f), PrimitiveType.Cylinder, _steelArmorMat);
            _bracerL.SetActive(isHero);

            _rightArmPivot = new GameObject("RightArmPivot").transform;
            _rightArmPivot.SetParent(_torsoPivot, false);
            _rightArmPivot.localPosition = new Vector3(0.19f, 0.50f, 0);
            CreateSegment("RightArm", _rightArmPivot, new Vector3(0, -0.26f, 0), new Vector3(0.105f, 0.28f, 0.105f), PrimitiveType.Capsule, _bodyMat);
            _armorShoulderR = CreateMeshSegment("ShoulderR", _rightArmPivot, StylizedMeshFactory.GetPauldronMesh(), new Vector3(0.02f, 0.02f, 0), Vector3.one, _steelArmorMat, Quaternion.Euler(0, 0, -18f));
            _armorShoulderR.SetActive(isHero);
            _bracerR = CreateSegment("BracerR", _rightArmPivot, new Vector3(0, -0.34f, 0), new Vector3(0.125f, 0.11f, 0.125f), PrimitiveType.Cylinder, _steelArmorMat);
            _bracerR.SetActive(isHero);

            _weaponSocket = new GameObject("WeaponSocket").transform;
            _weaponSocket.SetParent(_rightArmPivot, false);
            _weaponSocket.localPosition = new Vector3(0, -0.50f, 0.06f);
            _weaponSocket.localRotation = Quaternion.Euler(78f, 0f, 0f);

            // Legs + Stylized Feet
            _leftLegPivot = new GameObject("LeftLegPivot").transform;
            _leftLegPivot.SetParent(_rootRig, false);
            _leftLegPivot.localPosition = new Vector3(-0.11f, 0.90f, 0);
            CreateSegment("LeftLeg", _leftLegPivot, new Vector3(0, -0.42f, 0), new Vector3(0.115f, 0.44f, 0.115f), PrimitiveType.Capsule, _bodyMat);
            CreateSegment("LeftFoot", _leftLegPivot, new Vector3(0, -0.84f, 0.05f), new Vector3(0.12f, 0.08f, 0.21f), PrimitiveType.Capsule, _bodyMat);

            _rightLegPivot = new GameObject("RightLegPivot").transform;
            _rightLegPivot.SetParent(_rootRig, false);
            _rightLegPivot.localPosition = new Vector3(0.11f, 0.90f, 0);
            CreateSegment("RightLeg", _rightLegPivot, new Vector3(0, -0.42f, 0), new Vector3(0.115f, 0.44f, 0.115f), PrimitiveType.Capsule, _bodyMat);
            CreateSegment("RightFoot", _rightLegPivot, new Vector3(0, -0.84f, 0.05f), new Vector3(0.12f, 0.08f, 0.21f), PrimitiveType.Capsule, _bodyMat);

            EquipWeaponVisual(WeaponArchetype.Sword, ElementType.None);
        }

        private void BuildNpcAccessoryVisual()
        {
            if (NpcAccessory == NpcAccessoryKind.MentorCape)
            {
                var capeMat = CreateUrpMaterial(new Color(0.96f, 0.77f, 0.26f), 0.45f, 0.1f, new Color(0.96f, 0.77f, 0.26f) * 0.4f);
                var scarf = CreateSegment("MentorScarf", _torsoPivot, new Vector3(0f, 0.56f, 0f), new Vector3(0.28f, 0.09f, 0.24f), PrimitiveType.Cylinder, capeMat);
                var cape = CreateSegment("MentorCape", _torsoPivot, new Vector3(0f, 0.16f, -0.14f), new Vector3(0.42f, 0.72f, 0.04f), PrimitiveType.Cube, capeMat);
                cape.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            }
            else if (NpcAccessory == NpcAccessoryKind.BlacksmithApron)
            {
                var apronMat = CreateUrpMaterial(new Color(0.48f, 0.29f, 0.16f), 0.3f, 0.05f);
                CreateSegment("SmithApron", _torsoPivot, new Vector3(0f, 0.18f, 0.09f), new Vector3(0.26f, 0.46f, 0.06f), PrimitiveType.Cube, apronMat);
            }
            else if (NpcAccessory == NpcAccessoryKind.AlchemistScarf)
            {
                var scarfMat = CreateUrpMaterial(new Color(0.22f, 0.85f, 0.46f), 0.5f, 0.1f, new Color(0.22f, 0.85f, 0.46f) * 0.6f);
                CreateSegment("AlchScarf", _torsoPivot, new Vector3(0f, 0.56f, 0f), new Vector3(0.28f, 0.09f, 0.24f), PrimitiveType.Cylinder, scarfMat);
                var flask = CreateSegment("AlchFlask", _leftArmPivot, new Vector3(0f, -0.52f, 0.06f), new Vector3(0.18f, 0.22f, 0.18f), PrimitiveType.Sphere, scarfMat);
            }
        }

        private GameObject CreateMeshSegment(string segName, Transform parent, Mesh mesh, Vector3 localPos, Vector3 scale, Material mat, Quaternion? localRot = null)
        {
            var go = new GameObject(segName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            return go;
        }

        private GameObject CreateSegment(string segName, Transform parent, Vector3 localPos, Vector3 scale, PrimitiveType type, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = segName;
            var col = go.GetComponent<Collider>();
            if (col != null) DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null)
            {
                r.sharedMaterial = mat;
                if (mat == _bodyMat) _bodyRenderers.Add(r);
            }
            return go;
        }

        public void SyncEquipmentVisuals(InventorySystem inv)
        {
            if (_rootRig == null) BuildRig();
            if (inv == null) return;

            var wpn = inv.GetEquipped(EquipmentSlotType.Weapon);
            var archetype = wpn != null && wpn.Definition != null ? wpn.Definition.WeaponArchetype : WeaponArchetype.Unarmed;
            var elem = wpn != null && wpn.Definition != null ? wpn.Definition.Element : ElementType.None;
            EquipWeaponVisual(archetype, elem);

            bool hasChest = inv.GetEquipped(EquipmentSlotType.Armor) != null;
            bool hasHelm = inv.GetEquipped(EquipmentSlotType.Helmet) != null;
            bool hasGloves = inv.GetEquipped(EquipmentSlotType.Gloves) != null;
            bool isHero = !IsEnemyStyle && NpcAccessory == NpcAccessoryKind.None;

            if (_armorChestVisual != null) _armorChestVisual.SetActive(isHero || hasChest);
            if (_helmetVisual != null) _helmetVisual.SetActive(hasHelm);
            if (_armorShoulderL != null) _armorShoulderL.SetActive(isHero || hasChest || hasGloves);
            if (_armorShoulderR != null) _armorShoulderR.SetActive(isHero || hasChest || hasGloves);
            if (_bracerL != null) _bracerL.SetActive(isHero || hasGloves);
            if (_bracerR != null) _bracerR.SetActive(isHero || hasGloves);
        }

        public void EquipWeaponVisual(WeaponArchetype archetype, ElementType elem)
        {
            if (_weaponSocket == null) return;
            if (_currentWeaponVisual != null) Destroy(_currentWeaponVisual);
            _currentWeaponElement = elem;

            Color elemColor = elem == ElementType.None ? AccentColor : elem.GetElementColor();
            _weaponBladeMat = CreateToonMaterial(Color.Lerp(new Color(0.76f, 0.84f, 0.94f), elemColor, elem == ElementType.None ? 0.18f : 0.45f), elem == ElementType.None ? AccentColor * 0.45f : elemColor * 1.35f, 0.011f, 0.55f);
            var handleMat = CreateToonMaterial(new Color(0.24f, 0.18f, 0.14f), null, 0.009f, 0.18f);
            var woodMat = CreateToonMaterial(new Color(0.46f, 0.30f, 0.16f), null, 0.009f, 0.20f);
            var goldMat = CreateToonMaterial(new Color(0.95f, 0.78f, 0.30f), new Color(1f, 0.85f, 0.35f) * 0.6f, 0.010f, 0.45f);

            _currentWeaponVisual = new GameObject($"Weapon_{archetype}");
            _currentWeaponVisual.transform.SetParent(_weaponSocket, false);

            Vector3 trailTipPos = new Vector3(0, 1.0f, 0);
            switch (archetype)
            {
                case WeaponArchetype.Unarmed:
                    trailTipPos = new Vector3(0, 0.25f, 0);
                    break;

                case WeaponArchetype.Sword:
                {
                    bool isFire = elem == ElementType.Hoa;
                    var guardMat = isFire
                        ? CreateToonMaterial(new Color(0.78f, 0.24f, 0.10f), elemColor * 0.9f, 0.010f)
                        : _steelArmorMat;
                    CreateSegment("Pommel", _currentWeaponVisual.transform, new Vector3(0, -0.02f, 0), new Vector3(0.08f, 0.08f, 0.08f), PrimitiveType.Sphere, guardMat);
                    CreateSegment("Handle", _currentWeaponVisual.transform, new Vector3(0, 0.09f, 0), new Vector3(0.055f, 0.11f, 0.055f), PrimitiveType.Cylinder, handleMat);
                    CreateMeshSegment("Guard", _currentWeaponVisual.transform, StylizedMeshFactory.GetCrossguardMesh(isFire), new Vector3(0, 0.20f, 0), Vector3.one, guardMat);
                    CreateSegment("GuardGem", _currentWeaponVisual.transform, new Vector3(0, 0.20f, 0), new Vector3(0.075f, 0.075f, 0.095f), PrimitiveType.Sphere,
                        CreateToonMaterial(elemColor, elemColor * (isFire ? 2.4f : 1.5f), 0.0f, 0.2f));
                    CreateMeshSegment("Blade", _currentWeaponVisual.transform, StylizedMeshFactory.GetSwordBladeMesh(isFire), new Vector3(0, 0.21f, 0), Vector3.one, _weaponBladeMat);
                    if (isFire)
                    {
                        var coreMat = CreateToonMaterial(new Color(1f, 0.72f, 0.24f), elemColor * 2.5f, 0.0f, 0.2f);
                        CreateMeshSegment("FlameCore", _currentWeaponVisual.transform, StylizedMeshFactory.GetSwordBladeMesh(true), new Vector3(0, 0.24f, 0), new Vector3(0.45f, 0.88f, 1.35f), coreMat);
                    }
                    trailTipPos = new Vector3(0, 1.24f, 0);
                    break;
                }

                case WeaponArchetype.Spear:
                    CreateSegment("Shaft", _currentWeaponVisual.transform, new Vector3(0, 0.56f, 0), new Vector3(0.048f, 0.68f, 0.048f), PrimitiveType.Cylinder, woodMat);
                    CreateSegment("Collar", _currentWeaponVisual.transform, new Vector3(0, 1.20f, 0), new Vector3(0.075f, 0.04f, 0.075f), PrimitiveType.Cylinder, _steelArmorMat);
                    CreateMeshSegment("SpearTip", _currentWeaponVisual.transform, StylizedMeshFactory.GetSpearHeadMesh(), new Vector3(0, 1.22f, 0), Vector3.one, _weaponBladeMat);
                    trailTipPos = new Vector3(0, 1.66f, 0);
                    break;

                case WeaponArchetype.HeavyHammer:
                {
                    bool isBossVolcanic = elem == ElementType.Tho;
                    var headMat = isBossVolcanic
                        ? CreateToonMaterial(new Color(0.20f, 0.17f, 0.22f), null, 0.013f, 0.35f)
                        : _steelArmorMat;
                    CreateSegment("Pommel", _currentWeaponVisual.transform, new Vector3(0, -0.02f, 0), new Vector3(0.085f, 0.085f, 0.085f), PrimitiveType.Sphere, _steelArmorMat);
                    CreateSegment("Shaft", _currentWeaponVisual.transform, new Vector3(0, 0.52f, 0), new Vector3(0.068f, 0.56f, 0.068f), PrimitiveType.Cylinder, woodMat);
                    CreateSegment("NeckCollar", _currentWeaponVisual.transform, new Vector3(0, 1.00f, 0), new Vector3(0.11f, 0.06f, 0.11f), PrimitiveType.Cylinder, isBossVolcanic ? goldMat : _steelArmorMat);
                    CreateMeshSegment("HammerHead", _currentWeaponVisual.transform, StylizedMeshFactory.GetBeveledHammerMesh(), new Vector3(0, 1.20f, 0), Vector3.one * (isBossVolcanic ? 1.15f : 0.95f), headMat);
                    if (isBossVolcanic)
                    {
                        var magmaMat = CreateToonMaterial(new Color(1f, 0.50f, 0.12f), new Color(1f, 0.45f, 0.08f) * 2.8f, 0f, 0f);
                        CreateSegment("MagmaVein1", _currentWeaponVisual.transform, new Vector3(0, 1.20f, 0), new Vector3(0.56f, 0.065f, 0.68f), PrimitiveType.Cube, magmaMat);
                        CreateSegment("MagmaVein2", _currentWeaponVisual.transform, new Vector3(0, 1.20f, 0), new Vector3(0.20f, 0.45f, 0.70f), PrimitiveType.Cube, magmaMat);
                    }
                    trailTipPos = new Vector3(0, 1.38f, 0);
                    break;
                }

                case WeaponArchetype.Staff:
                {
                    bool isLight = elem == ElementType.Quang;
                    CreateSegment("Rod", _currentWeaponVisual.transform, new Vector3(0, 0.58f, 0), new Vector3(0.048f, 0.62f, 0.048f), PrimitiveType.Cylinder, isLight ? goldMat : woodMat);
                    var crystalMat = CreateToonMaterial(elemColor, elemColor * (isLight ? 2.8f : 1.8f), 0f, 0.4f);
                    CreateMeshSegment("StaffCrown", _currentWeaponVisual.transform, StylizedMeshFactory.GetCrossguardMesh(isLight), new Vector3(0, 1.22f, 0), new Vector3(0.72f, 1.1f, 0.8f), isLight ? goldMat : woodMat);
                    CreateSegment("Orb", _currentWeaponVisual.transform, new Vector3(0, 1.38f, 0), new Vector3(0.22f, 0.22f, 0.22f), PrimitiveType.Sphere, crystalMat);
                    if (isLight)
                    {
                        CreateSegment("LightHalo", _currentWeaponVisual.transform, new Vector3(0, 1.38f, 0), new Vector3(0.36f, 0.03f, 0.36f), PrimitiveType.Cylinder, crystalMat);
                    }
                    trailTipPos = new Vector3(0, 1.44f, 0);
                    break;
                }

                case WeaponArchetype.Bow:
                    CreateSegment("Arc", _currentWeaponVisual.transform, new Vector3(0, 0.35f, 0), new Vector3(0.06f, 0.85f, 0.14f), PrimitiveType.Cube, _weaponBladeMat);
                    trailTipPos = new Vector3(0, 0.75f, 0);
                    break;
            }

            var trailObj = new GameObject("WeaponTrail");
            trailObj.transform.SetParent(_currentWeaponVisual.transform, false);
            trailObj.transform.localPosition = trailTipPos;
            _weaponTrail = trailObj.AddComponent<TrailRenderer>();
            _weaponTrail.time = 0.20f;
            _weaponTrail.startWidth = archetype == WeaponArchetype.HeavyHammer ? 0.50f : 0.26f;
            _weaponTrail.endWidth = 0.02f;
            _weaponTrail.emitting = false;
            var vfxTmpl = GameSession.Instance != null && GameSession.Instance.Database != null
                ? GameSession.Instance.Database.TemplateVfxAdditive
                : null;
            var pTmpl = GameSession.Instance != null && GameSession.Instance.Database != null
                ? GameSession.Instance.Database.TemplateUrpParticle
                : null;
            Material tMat;
            if (vfxTmpl != null)
            {
                tMat = new Material(vfxTmpl);
            }
            else if (pTmpl != null)
            {
                tMat = new Material(pTmpl);
            }
            else
            {
                var trailShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                tMat = new Material(trailShader);
            }
            Color trailHdr = elemColor * 2.2f;
            trailHdr.a = 0.9f;
            if (tMat.HasProperty("_BaseColor")) tMat.SetColor("_BaseColor", trailHdr);
            if (tMat.HasProperty("_Color")) tMat.SetColor("_Color", trailHdr);
            _weaponTrail.sharedMaterial = tMat;
            _weaponTrail.startColor = elemColor;
            _weaponTrail.endColor = new Color(elemColor.r, elemColor.g, elemColor.b, 0f);
        }

        public void SetWeaponTrailActive(bool active)
        {
            if (_weaponTrail != null) _weaponTrail.emitting = active;
        }

        public void TriggerPose(StickmanPoseState pose, float duration = 0.35f)
        {
            _pose = pose;
            _poseDuration = Mathf.Max(0.1f, duration);
            _poseTimer = _poseDuration;
        }

        public void TriggerFlash(Color color, float duration = 0.12f)
        {
            _flashColor = color;
            _flashTimer = duration;
        }

        public void UpdateProceduralAnimation(float speedNormalized, float dt)
        {
            if (_rootRig == null) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= dt;
                if (_bodyMat != null)
                {
                    Color c = _flashTimer > 0f ? _flashColor : BodyColor;
                    if (_bodyMat.HasProperty("_BaseColor")) _bodyMat.SetColor("_BaseColor", c);
                }
            }

            if (_poseTimer > 0f)
            {
                _poseTimer -= dt;
                if (_poseTimer <= 0f && _pose != StickmanPoseState.Death)
                {
                    _pose = speedNormalized > 0.1f ? StickmanPoseState.Run : StickmanPoseState.Idle;
                    SetWeaponTrailActive(false);
                }
            }
            else if (_pose != StickmanPoseState.Block && _pose != StickmanPoseState.Death)
            {
                _pose = speedNormalized > 0.1f ? StickmanPoseState.Run : StickmanPoseState.Idle;
            }

            // Target joint rotations
            Quaternion torsoRot = Quaternion.identity;
            Quaternion lArmRot = Quaternion.Euler(8f, 0, 8f);
            Quaternion rArmRot = Quaternion.Euler(8f, 0, -8f);
            Quaternion lLegRot = Quaternion.identity;
            Quaternion rLegRot = Quaternion.identity;
            Vector3 rigOffset = Vector3.zero;

            float t = _poseDuration > 0f ? 1f - Mathf.Clamp01(_poseTimer / _poseDuration) : 0f;

            switch (_pose)
            {
                case StickmanPoseState.Idle:
                    float breathe = Mathf.Sin(Time.time * 2.5f) * 2.5f;
                    torsoRot = Quaternion.Euler(breathe, 0, 0);
                    rArmRot = Quaternion.Euler(-18f + breathe, 0, -12f);
                    lArmRot = Quaternion.Euler(10f - breathe, 0, 10f);
                    break;

                case StickmanPoseState.Run:
                    _runCycle += dt * (8f + speedNormalized * 5f);
                    float swing = Mathf.Sin(_runCycle) * 42f;
                    torsoRot = Quaternion.Euler(16f, Mathf.Cos(_runCycle) * 5f, 0);
                    lLegRot = Quaternion.Euler(swing, 0, 0);
                    rLegRot = Quaternion.Euler(-swing, 0, 0);
                    lArmRot = Quaternion.Euler(-swing * 0.85f, 0, 12f);
                    rArmRot = Quaternion.Euler(swing * 0.65f - 20f, 0, -14f);
                    rigOffset = new Vector3(0, Mathf.Abs(Mathf.Sin(_runCycle)) * 0.06f, 0);
                    break;

                case StickmanPoseState.Combo1:
                    torsoRot = Quaternion.Euler(14f, Mathf.Lerp(-45f, 55f, t), 0);
                    rArmRot = Quaternion.Euler(Mathf.Lerp(-120f, -15f, t), Mathf.Lerp(40f, -65f, t), -35f);
                    lArmRot = Quaternion.Euler(25f, 0, 22f);
                    break;

                case StickmanPoseState.Combo2:
                    torsoRot = Quaternion.Euler(18f, Mathf.Lerp(55f, -55f, t), 0);
                    rArmRot = Quaternion.Euler(-55f, Mathf.Lerp(-75f, 70f, t), -70f);
                    lArmRot = Quaternion.Euler(-30f, 20f, 35f);
                    break;

                case StickmanPoseState.Combo3:
                case StickmanPoseState.HeavySlam:
                    float arc = t < 0.4f ? Mathf.Lerp(-150f, -155f, t / 0.4f) : Mathf.Lerp(-155f, 35f, (t - 0.4f) / 0.6f);
                    torsoRot = Quaternion.Euler(Mathf.Lerp(-15f, 38f, t), 0, 0);
                    rArmRot = Quaternion.Euler(arc, 0, -10f);
                    lArmRot = Quaternion.Euler(arc * 0.7f, 0, 18f);
                    rigOffset = new Vector3(0, t < 0.45f ? Mathf.Sin(t * Mathf.PI) * 0.35f : 0f, 0);
                    break;

                case StickmanPoseState.Dodge:
                    torsoRot = Quaternion.Euler(35f, 0, 0);
                    lArmRot = Quaternion.Euler(45f, 0, 22f);
                    rArmRot = Quaternion.Euler(45f, 0, -22f);
                    lLegRot = Quaternion.Euler(-30f, 0, 0);
                    rLegRot = Quaternion.Euler(35f, 0, 0);
                    break;

                case StickmanPoseState.Block:
                    torsoRot = Quaternion.Euler(6f, -20f, 0);
                    rArmRot = Quaternion.Euler(-75f, -45f, -45f);
                    lArmRot = Quaternion.Euler(-65f, 35f, 25f);
                    break;

                case StickmanPoseState.ParryCounter:
                    torsoRot = Quaternion.Euler(10f, Mathf.Lerp(-30f, 65f, t), 0);
                    rArmRot = Quaternion.Euler(-85f, Mathf.Lerp(45f, -85f, t), -55f);
                    lArmRot = Quaternion.Euler(20f, 0, 25f);
                    break;

                case StickmanPoseState.CastSkill:
                    torsoRot = Quaternion.Euler(-12f, 0, 0);
                    rArmRot = Quaternion.Euler(-115f, 0, -25f);
                    lArmRot = Quaternion.Euler(-115f, 0, 25f);
                    break;

                case StickmanPoseState.HitReact:
                    torsoRot = Quaternion.Euler(-24f, 0, 0);
                    lArmRot = Quaternion.Euler(25f, 0, 35f);
                    rArmRot = Quaternion.Euler(25f, 0, -35f);
                    break;

                case StickmanPoseState.Death:
                    torsoRot = Quaternion.Euler(82f, 0, 15f);
                    rigOffset = new Vector3(0, -0.65f, 0);
                    break;
            }

            float lerpSpeed = 18f * dt;
            _rootRig.localPosition = Vector3.Lerp(_rootRig.localPosition, rigOffset, lerpSpeed);
            _torsoPivot.localRotation = Quaternion.Slerp(_torsoPivot.localRotation, torsoRot, lerpSpeed);
            _leftArmPivot.localRotation = Quaternion.Slerp(_leftArmPivot.localRotation, lArmRot, lerpSpeed);
            _rightArmPivot.localRotation = Quaternion.Slerp(_rightArmPivot.localRotation, rArmRot, lerpSpeed);
            _leftLegPivot.localRotation = Quaternion.Slerp(_leftLegPivot.localRotation, lLegRot, lerpSpeed);
            _rightLegPivot.localRotation = Quaternion.Slerp(_rightLegPivot.localRotation, rLegRot, lerpSpeed);

            // Flowing Ninja Headband Tails + Visor Awakening Flash (TASK 1)
            float streamPitch = (_pose == StickmanPoseState.Dodge || speedNormalized > 0.1f)
                ? -4f + Mathf.Sin(Time.time * 16f) * 7f
                : 18f + Mathf.Sin(Time.time * 3.5f) * 4f;
            float waveYaw = Mathf.Cos(Time.time * (speedNormalized > 0.1f ? 14f : 3f)) * 9f;
            if (_headbandTail1 != null)
                _headbandTail1.localRotation = Quaternion.Slerp(_headbandTail1.localRotation, Quaternion.Euler(streamPitch, -16f + waveYaw, 6f), 12f * dt);
            if (_headbandTail2 != null)
                _headbandTail2.localRotation = Quaternion.Slerp(_headbandTail2.localRotation, Quaternion.Euler(streamPitch + 10f, 16f - waveYaw * 0.8f, -8f), 12f * dt);

            if (_visorMat != null && _visorMat.HasProperty("_EmissionColor"))
            {
                Color targetEmissive = _pose == StickmanPoseState.CastSkill
                    ? new Color(1.0f, 0.42f, 0.10f) * 3.2f
                    : (_pose == StickmanPoseState.ParryCounter ? new Color(1.0f, 0.82f, 0.24f) * 3.2f : _visorBaseColor);
                Color cur = _visorMat.GetColor("_EmissionColor");
                _visorMat.SetColor("_EmissionColor", Color.Lerp(cur, targetEmissive, 12f * dt));
            }
        }
    }
}

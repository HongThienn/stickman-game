using System.Collections;
using StickmanRPG.Core;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Tạo các hiệu ứng VFX 3D chất lượng stylized sử dụng Custom Shaders (Additive / WaterDome Fresnel)
    /// và bộ texture 512x512 (Slash Arc, Magic Rune Circle, Void Spiral, Wind Ribbon, Impact Crack, Caustic).
    /// Khớp trực tiếp ngôn ngữ hình ảnh TASK 3.
    /// </summary>
    public class SkillVFXFactory : MonoBehaviour
    {
        private static SkillVFXFactory _instance;
        private static Shader _vfxAddShader;
        private static Shader _waterDomeShader;

        private static GameDatabaseSO Db => GameSession.Instance != null ? GameSession.Instance.Database : null;

        public static SkillVFXFactory EnsureInstance()
        {
            if (_instance != null) return _instance;
            _instance = FindFirstObjectByType<SkillVFXFactory>();
            if (_instance != null) return _instance;
            var go = new GameObject("SkillVFXFactory");
            _instance = go.AddComponent<SkillVFXFactory>();
            return _instance;
        }

        private static Material CreateAdditiveVfxMat(Color color, float emissionMult = 2.6f, Texture2D tex = null, Vector4? scrollSpeed = null)
        {
            var tmpl = Db != null ? Db.TemplateVfxAdditive : null;
            Material mat;
            if (tmpl != null)
            {
                mat = new Material(tmpl);
            }
            else
            {
                if (_vfxAddShader == null) _vfxAddShader = Shader.Find("Custom/StickmanVfxAdditive");
                var shader = _vfxAddShader ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
            }

            if (tex != null && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            Color hdr = color * emissionMult;
            hdr.a = color.a;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdr);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", hdr);
            if (mat.HasProperty("_ScrollSpeed")) mat.SetVector("_ScrollSpeed", scrollSpeed ?? Vector4.zero);
            if (mat.HasProperty("_AlphaMult")) mat.SetFloat("_AlphaMult", 1.15f);
            return mat;
        }

        private static Material CreateWaterDomeMat(Color color)
        {
            var tmpl = Db != null ? Db.TemplateWaterDome : null;
            Material mat;
            if (tmpl != null)
            {
                mat = new Material(tmpl);
            }
            else
            {
                if (_waterDomeShader == null) _waterDomeShader = Shader.Find("Custom/StickmanWaterDome");
                var shader = _waterDomeShader ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
            }

            if (Db != null && Db.VfxWaterCausticTex != null && mat.HasProperty("_MainTex"))
                mat.SetTexture("_MainTex", Db.VfxWaterCausticTex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color * 1.1f);
            if (mat.HasProperty("_RimColor")) mat.SetColor("_RimColor", new Color(0.68f, 0.95f, 1.0f, 1.0f) * 1.45f);
            if (mat.HasProperty("_CenterAlpha")) mat.SetFloat("_CenterAlpha", 0.14f);
            return mat;
        }

        private static GameObject SpawnMeshVfx(string goName, Mesh mesh, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = new GameObject(goName);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static GameObject SpawnQuadVfx(string goName, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = goName;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.position = pos;
            go.transform.rotation = rot;
            go.transform.localScale = scale;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        public static void SpawnDashAfterimage(Vector3 pos, Vector3 dir, Color color)
        {
            var inst = EnsureInstance();
            Vector3 fwd = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            inst.StartCoroutine(inst.RunWindDash(pos, fwd, color, 2.2f));
        }

        public static void SpawnMeleeSlashArc(Vector3 origin, Vector3 forward, Color color, float scale = 1.6f, float tiltDeg = 12f)
        {
            var inst = EnsureInstance();
            Vector3 fwd = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            inst.StartCoroutine(inst.AnimateSlashArc(origin + Vector3.up * 0.95f, Quaternion.LookRotation(fwd) * Quaternion.Euler(0f, 0f, tiltDeg), color, scale));
        }

        public static void SpawnHitSparks(Vector3 pos, Color color, int count = 12)
        {
            var go = new GameObject("HitSparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.35f;
            main.startLifetime = 0.25f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = color * 2.5f;
            main.loop = false;

            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            emission.rateOverTime = 0;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = CreateAdditiveVfxMat(color, 2.6f, Db != null ? Db.VfxImpactCrackTex : null);

            Destroy(go, 0.7f);
        }

        public static void SpawnGroundTelegraph(Vector3 groundPos, float radius, bool isUnparryableRed, float duration)
        {
            var inst = EnsureInstance();
            inst.StartCoroutine(inst.AnimateGroundTelegraph(groundPos, radius, isUnparryableRed, duration));
        }

        private IEnumerator AnimateGroundTelegraph(Vector3 groundPos, float radius, bool isUnparryableRed, float duration)
        {
            Color col = isUnparryableRed ? new Color(1f, 0.18f, 0.29f, 0.85f) : new Color(1f, 0.82f, 0.23f, 0.85f);
            Texture2D tex = Db != null ? (isUnparryableRed ? Db.VfxImpactCrackTex : Db.VfxRuneCircleTex) : null;
            var mat = CreateAdditiveVfxMat(col, 2.1f, tex);
            var quad = SpawnQuadVfx("GroundTelegraph", new Vector3(groundPos.x, groundPos.y + 0.08f, groundPos.z),
                Quaternion.Euler(90f, 0f, 0f), Vector3.one * (radius * 1.9f), mat);

            float t = 0f;
            float dur = Mathf.Max(0.15f, duration);
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float pulse = 0.88f + 0.14f * Mathf.Sin(p * Mathf.PI * 6f);
                quad.transform.localScale = Vector3.one * (radius * 1.9f * pulse);
                if (mat.HasProperty("_AlphaMult")) mat.SetFloat("_AlphaMult", Mathf.Lerp(0.75f, 1.35f, p));
                yield return null;
            }
            Destroy(quad);
        }

        public static void SpawnSkillVfx(SkillVisualStyle style, ElementType element, Vector3 origin, Vector3 forward, float radius)
        {
            var inst = EnsureInstance();
            Color elemColor = element.GetElementColor();
            Vector3 fwd = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;

            switch (style)
            {
                case SkillVisualStyle.SlashFlurry:
                    inst.StartCoroutine(inst.RunSlashFlurry(origin, fwd, elemColor));
                    break;
                case SkillVisualStyle.DashShockwave:
                    inst.StartCoroutine(inst.RunWindDash(origin, fwd, elemColor, radius * 1.4f));
                    break;
                case SkillVisualStyle.ElementalBeam:
                    inst.StartCoroutine(inst.RunElementalBeam(origin + Vector3.up * 1.15f, fwd, elemColor, radius));
                    break;
                case SkillVisualStyle.LightCirclePillar:
                    inst.StartCoroutine(inst.RunLightCirclePillar(origin, elemColor, radius));
                    break;
                case SkillVisualStyle.GravityVortex:
                    inst.StartCoroutine(inst.RunGravityVortex(origin + fwd * 4.5f + Vector3.up * 1.25f, elemColor, radius));
                    break;
                case SkillVisualStyle.WaterHealDome:
                    inst.StartCoroutine(inst.RunWaterHealDome(origin, elemColor, radius));
                    break;
            }
        }

        private IEnumerator AnimateSlashArc(Vector3 pos, Quaternion rot, Color color, float scale)
        {
            Texture2D arcTex = Db != null ? Db.VfxSlashArcTex : null;
            var mat = CreateAdditiveVfxMat(color, 3.0f, arcTex);
            var mesh = StylizedMeshFactory.GetCrescentArcMesh();

            var arc = SpawnMeshVfx("CrescentSlash", mesh, pos, rot, Vector3.one * scale, mat);
            var glowMat = CreateAdditiveVfxMat(Color.white, 3.6f, arcTex);
            var innerArc = SpawnMeshVfx("CrescentCore", mesh, pos, rot * Quaternion.Euler(0, -18f, 0), Vector3.one * (scale * 0.85f), glowMat);

            float t = 0f;
            float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float alpha = Mathf.Sin((1f - p) * Mathf.PI * 0.5f);
                if (mat.HasProperty("_AlphaMult")) mat.SetFloat("_AlphaMult", alpha * 1.4f);
                if (glowMat.HasProperty("_AlphaMult")) glowMat.SetFloat("_AlphaMult", alpha * 1.1f);
                arc.transform.Rotate(0f, 340f * Time.deltaTime, 0f, Space.Self);
                innerArc.transform.Rotate(0f, 420f * Time.deltaTime, 0f, Space.Self);
                arc.transform.localScale = Vector3.one * (scale * (0.85f + p * 0.35f));
                yield return null;
            }

            Destroy(arc);
            Destroy(innerArc);
        }

        private IEnumerator RunWindDash(Vector3 origin, Vector3 forward, Color color, float scale)
        {
            Texture2D ribbonTex = Db != null ? Db.VfxWindRibbonTex : null;
            Texture2D slashTex = Db != null ? Db.VfxSlashArcTex : null;
            Quaternion look = Quaternion.LookRotation(forward);

            // Swirling crescent wind wake on ground + 2 flowing wind ribbons behind character
            var wakeMat = CreateAdditiveVfxMat(color, 2.8f, slashTex);
            var wake = SpawnMeshVfx("WindWake", StylizedMeshFactory.GetCrescentArcMesh(), origin + Vector3.up * 0.12f, look, Vector3.one * scale, wakeMat);

            var ribMat = CreateAdditiveVfxMat(Color.Lerp(color, Color.white, 0.25f), 2.4f, ribbonTex, new Vector4(-3.8f, 0f, 0f, 0f));
            var ribbonL = SpawnQuadVfx("WindRibbonL", origin + Vector3.up * 0.9f - forward * 0.8f, look * Quaternion.Euler(0f, 90f, 12f), new Vector3(2.8f, 0.85f, 1f), ribMat);
            var ribbonR = SpawnQuadVfx("WindRibbonR", origin + Vector3.up * 0.65f - forward * 0.6f, look * Quaternion.Euler(65f, 90f, -8f), new Vector3(2.4f, 0.75f, 1f), ribMat);

            SpawnHitSparks(origin + Vector3.up * 0.5f, color, 10);

            float t = 0f;
            float dur = 0.34f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = Mathf.Clamp01(t / dur);
                float a = (1f - p) * 1.3f;
                if (wakeMat.HasProperty("_AlphaMult")) wakeMat.SetFloat("_AlphaMult", a);
                if (ribMat.HasProperty("_AlphaMult")) ribMat.SetFloat("_AlphaMult", a);
                wake.transform.position += forward * (4.5f * Time.deltaTime);
                wake.transform.localScale = Vector3.one * (scale * (0.9f + p * 0.45f));
                yield return null;
            }

            Destroy(wake);
            Destroy(ribbonL);
            Destroy(ribbonR);
        }

        private IEnumerator RunSlashFlurry(Vector3 origin, Vector3 forward, Color color)
        {
            Texture2D slashTex = Db != null ? Db.VfxSlashArcTex : null;
            var ringMat = CreateAdditiveVfxMat(color, 2.2f, slashTex);
            var groundSweep = SpawnMeshVfx("GroundSweep", StylizedMeshFactory.GetCrescentArcMesh(), origin + Vector3.up * 0.08f, Quaternion.LookRotation(forward), new Vector3(2.5f, 1f, 2.5f), ringMat);

            for (int i = 0; i < 3; i++)
            {
                float tilt = i == 0 ? 32f : (i == 1 ? -34f : 6f);
                StartCoroutine(AnimateSlashArc(origin + Vector3.up * 1.0f + forward * 0.45f, Quaternion.LookRotation(forward) * Quaternion.Euler(0f, 0f, tilt), color, 2.1f));
                SpawnHitSparks(origin + Vector3.up * 1.1f + forward * 1.4f, color, 12);
                yield return new WaitForSeconds(0.08f);
            }

            yield return new WaitForSeconds(0.18f);
            Destroy(groundSweep);
        }

        private IEnumerator RunElementalBeam(Vector3 origin, Vector3 forward, Color color, float radius)
        {
            Texture2D ribbonTex = Db != null ? Db.VfxWindRibbonTex : null;
            Texture2D crackTex = Db != null ? Db.VfxImpactCrackTex : null;

            // 1. Muzzle charge sphere
            var chargeMat = CreateAdditiveVfxMat(new Color(1f, 0.86f, 0.42f), 4.0f);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(orb.GetComponent<Collider>());
            orb.transform.position = origin + forward * 0.85f;
            orb.GetComponent<Renderer>().sharedMaterial = chargeMat;

            float chargeTime = 0.12f;
            float t = 0f;
            while (t < chargeTime)
            {
                t += Time.deltaTime;
                orb.transform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.62f, t / chargeTime);
                yield return null;
            }

            // 2. Twin scrolling fiery beam cylinders (no solid wall occlusion) + molten cracked ground impact
            float beamLen = 9.5f;
            Quaternion beamRot = Quaternion.LookRotation(forward) * Quaternion.Euler(90f, 0f, 0f);
            Vector3 beamMid = origin + forward * (beamLen * 0.5f + 0.65f);

            var coreMat = CreateAdditiveVfxMat(new Color(1f, 0.94f, 0.65f), 4.2f, ribbonTex, new Vector4(0f, -5.5f, 0f, 0f));
            var outerMat = CreateAdditiveVfxMat(color, 3.0f, ribbonTex, new Vector4(0.6f, -4.0f, 0f, 0f));

            var beamCore = SpawnMeshVfx("BeamCore", StylizedMeshFactory.GetOpenCylinderMesh(), origin + forward * 0.65f, beamRot, new Vector3(0.28f, beamLen, 0.28f), coreMat);
            var beamOuter = SpawnMeshVfx("BeamOuter", StylizedMeshFactory.GetOpenCylinderMesh(), origin + forward * 0.65f, beamRot, new Vector3(radius * 0.46f, beamLen, radius * 0.46f), outerMat);

            Vector3 impactPos = new Vector3(origin.x, 0.06f, origin.z) + forward * 6.2f;
            var crackMat = CreateAdditiveVfxMat(color, 3.2f, crackTex);
            var groundCrack = SpawnQuadVfx("ImpactCrack", impactPos, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (radius * 2.1f), crackMat);

            SpawnHitSparks(origin + forward * 5.2f, color, 26);
            CombatFeelManager.EnsureInstance().TriggerCameraShake(0.22f, 0.25f);

            float dur = 0.44f;
            t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = t / dur;
                float fade = 1f - p;
                beamCore.transform.localScale = new Vector3(0.30f * fade, beamLen, 0.30f * fade);
                beamOuter.transform.localScale = new Vector3(radius * 0.52f * fade, beamLen, radius * 0.52f * fade);
                if (outerMat.HasProperty("_AlphaMult")) outerMat.SetFloat("_AlphaMult", fade * 1.4f);
                if (crackMat.HasProperty("_AlphaMult")) crackMat.SetFloat("_AlphaMult", fade * 1.4f);
                orb.transform.localScale = Vector3.one * (0.62f * fade);
                yield return null;
            }

            Destroy(orb);
            Destroy(beamCore);
            Destroy(beamOuter);
            Destroy(groundCrack);
        }

        private IEnumerator RunLightCirclePillar(Vector3 origin, Color color, float radius)
        {
            Texture2D runeTex = Db != null ? Db.VfxRuneCircleTex : null;
            Texture2D ribbonTex = Db != null ? Db.VfxWindRibbonTex : null;

            // Rotating ornate magic rune circle on ground + translucent scrolling vertical light curtain
            var runeMat = CreateAdditiveVfxMat(color, 3.2f, runeTex, new Vector4(0f, 0f, 0.7f, 0f));
            var runeQuad = SpawnQuadVfx("MagicRuneCircle", origin + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (radius * 2.15f), runeMat);

            var pillarMat = CreateAdditiveVfxMat(new Color(color.r, color.g, color.b, 0.48f), 2.3f, ribbonTex, new Vector4(0f, -2.4f, 0f, 0f));
            var pillar = SpawnMeshVfx("LightPillarCurtain", StylizedMeshFactory.GetOpenCylinderMesh(), origin + Vector3.up * 0.04f, Quaternion.identity, new Vector3(radius * 0.72f, 8.5f, radius * 0.72f), pillarMat);

            SpawnHitSparks(origin + Vector3.up * 0.6f, color, 22);
            CombatFeelManager.EnsureInstance().TriggerCameraShake(0.18f, 0.2f);

            float t = 0f;
            float dur = 0.72f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = t / dur;
                float fade = 1f - Mathf.Pow(p, 1.5f);
                runeQuad.transform.Rotate(0f, 0f, 55f * Time.deltaTime, Space.Self);
                pillar.transform.localScale = new Vector3(radius * 0.72f * (1f - p * 0.45f), 8.5f, radius * 0.72f * (1f - p * 0.45f));
                if (pillarMat.HasProperty("_AlphaMult")) pillarMat.SetFloat("_AlphaMult", fade * 1.15f);
                if (runeMat.HasProperty("_AlphaMult")) runeMat.SetFloat("_AlphaMult", fade * 1.35f);
                yield return null;
            }

            Destroy(runeQuad);
            Destroy(pillar);
        }

        private IEnumerator RunGravityVortex(Vector3 center, Color color, float radius)
        {
            Texture2D spiralTex = Db != null ? Db.VfxVortexSpiralTex : null;
            Texture2D runeTex = Db != null ? Db.VfxRuneCircleTex : null;

            // Ground portal ring + Dark Void Event Horizon Sphere + Scrolling Violet Spiral Swirl + Orbiting Debris Rocks
            var groundMat = CreateAdditiveVfxMat(color, 2.8f, runeTex, new Vector4(0f, 0f, 1.4f, 0f));
            var groundRing = SpawnQuadVfx("VortexGroundRing", new Vector3(center.x, 0.07f, center.z), Quaternion.Euler(90f, 0f, 0f), Vector3.one * (radius * 1.95f), groundMat);

            var coreMat = StickmanVisualRig.CreateToonMaterial(new Color(0.04f, 0.01f, 0.08f), color * 0.35f, 0.015f, 0.6f);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.position = center;
            core.GetComponent<Renderer>().sharedMaterial = coreMat;

            var spiralMat = CreateAdditiveVfxMat(color, 3.2f, spiralTex, new Vector4(0f, 0f, -4.5f, 0f));
            Camera mainCam = Camera.main;
            Quaternion billRot = mainCam != null ? Quaternion.LookRotation(center - mainCam.transform.position) : Quaternion.identity;
            var spiralQuad = SpawnQuadVfx("VortexSpiral", center, billRot, Vector3.one * (radius * 1.6f), spiralMat);

            // Orbiting dark rocks
            const int rockCount = 8;
            var rocks = new GameObject[rockCount];
            var rockMat = StickmanVisualRig.CreateToonMaterial(new Color(0.18f, 0.16f, 0.24f), color * 0.25f, 0.012f, 0.3f);
            for (int i = 0; i < rockCount; i++)
            {
                rocks[i] = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(rocks[i].GetComponent<Collider>());
                rocks[i].transform.localScale = Vector3.one * Random.Range(0.14f, 0.24f);
                rocks[i].GetComponent<Renderer>().sharedMaterial = rockMat;
            }

            float t = 0f;
            float dur = 0.65f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = t / dur;
                float env = Mathf.Sin(p * Mathf.PI);
                core.transform.localScale = Vector3.one * (env * radius * 0.42f);
                spiralQuad.transform.localScale = Vector3.one * (env * radius * 1.75f);
                if (Camera.main != null)
                    spiralQuad.transform.rotation = Quaternion.LookRotation(center - Camera.main.transform.position);

                for (int i = 0; i < rockCount; i++)
                {
                    float ang = (i * (Mathf.PI * 2f / rockCount)) + p * 9.5f;
                    float r = radius * 0.88f * (1f - p * 0.65f);
                    float y = Mathf.Sin(ang * 2f + p * 6f) * 0.55f;
                    rocks[i].transform.position = center + new Vector3(Mathf.Cos(ang) * r, y, Mathf.Sin(ang) * r);
                    rocks[i].transform.Rotate(180f * Time.deltaTime, 220f * Time.deltaTime, 0f);
                }
                yield return null;
            }

            SpawnHitSparks(center, color, 26);
            CombatFeelManager.EnsureInstance().TriggerCameraShake(0.24f, 0.25f);
            Destroy(core);
            Destroy(spiralQuad);
            Destroy(groundRing);
            for (int i = 0; i < rockCount; i++) Destroy(rocks[i]);
        }

        private IEnumerator RunWaterHealDome(Vector3 origin, Color color, float radius)
        {
            Texture2D crackTex = Db != null ? Db.VfxImpactCrackTex : null;

            // Translucent Fresnel Glass Dome + Foam Splash Ring + Floating Glowing 3D Water Droplet Crown
            var splashMat = CreateAdditiveVfxMat(new Color(0.55f, 0.92f, 1f, 0.85f), 2.4f, crackTex);
            var splashRing = SpawnQuadVfx("WaterSplashBase", origin + Vector3.up * 0.06f, Quaternion.Euler(90f, 0f, 0f), Vector3.one * (radius * 1.65f), splashMat);

            var domeMat = CreateWaterDomeMat(color);
            var dome = SpawnMeshVfx("WaterHealDome", StylizedMeshFactory.GetHemisphereDomeMesh(), origin + Vector3.up * 0.03f, Quaternion.identity, new Vector3(radius * 0.72f, radius * 0.68f, radius * 0.72f), domeMat);

            var dropMat = CreateWaterDomeMat(new Color(0.55f, 0.94f, 1.0f, 1f));
            var droplet = SpawnMeshVfx("WaterDropletCrown", StylizedMeshFactory.GetWaterDropletMesh(), origin + Vector3.up * (radius * 0.86f), Quaternion.identity, Vector3.one * 1.15f, dropMat);

            SpawnHitSparks(origin + Vector3.up * 0.4f, color, 16);

            float t = 0f;
            float dur = 0.92f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float p = t / dur;
                float env = p < 0.2f ? (p / 0.2f) : (p > 0.75f ? 1f - ((p - 0.75f) / 0.25f) : 1f);
                float pulse = 1f + Mathf.Sin(p * Mathf.PI * 3f) * 0.04f;
                dome.transform.localScale = new Vector3(radius * 0.72f * pulse, radius * 0.68f * pulse, radius * 0.72f * pulse);
                if (domeMat.HasProperty("_AlphaMult")) domeMat.SetFloat("_AlphaMult", env * 1.1f);
                if (dropMat.HasProperty("_AlphaMult")) dropMat.SetFloat("_AlphaMult", env * 1.3f);
                if (splashMat.HasProperty("_AlphaMult")) splashMat.SetFloat("_AlphaMult", (1f - p) * 1.25f);

                droplet.transform.position = origin + Vector3.up * (radius * 0.86f + Mathf.Sin(p * Mathf.PI * 4f) * 0.12f);
                droplet.transform.Rotate(0f, 120f * Time.deltaTime, 0f);
                yield return null;
            }

            Destroy(dome);
            Destroy(droplet);
            Destroy(splashRing);
        }
    }
}

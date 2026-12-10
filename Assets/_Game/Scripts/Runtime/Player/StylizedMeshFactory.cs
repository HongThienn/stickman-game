using System.Collections.Generic;
using UnityEngine;

namespace StickmanRPG.Runtime
{
    /// <summary>
    /// Tạo và cache các Mesh 3D điêu khắc thủ tục cho Stickman (visor, băng đầu, giáp vai/ngực),
    /// 7 loại vũ khí (Kiếm, Kiếm lửa, Thương, Trượng, Búa) và hình khối VFX (Lưỡi liềm, Vòm nước, Trụ sáng, Giọt nước).
    /// </summary>
    public static class StylizedMeshFactory
    {
        private static Mesh _visorMesh;
        private static Mesh _headbandRingMesh;
        private static Mesh _ribbonTailMesh;
        private static Mesh _chestplateMesh;
        private static Mesh _pauldronMesh;
        private static Mesh _swordBladeMesh;
        private static Mesh _flameBladeMesh;
        private static Mesh _crossguardMesh;
        private static Mesh _wingedGuardMesh;
        private static Mesh _spearHeadMesh;
        private static Mesh _hammerHeadMesh;
        private static Mesh _crescentArcMesh;
        private static Mesh _waterDropletMesh;
        private static Mesh _hemisphereDomeMesh;
        private static Mesh _openCylinderMesh;

        public static Mesh GetCurvedVisorMesh()
        {
            if (_visorMesh != null) return _visorMesh;
            // Curved visor wrapping front (+Z) of the r=0.16 head sphere
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int segU = 12;
            float r = 0.164f;
            float halfAngle = 40f * Mathf.Deg2Rad;
            for (int i = 0; i <= segU; i++)
            {
                float fu = (float)i / segU;
                float a = Mathf.Lerp(-halfAngle, halfAngle, fu);
                float hHalf = Mathf.Lerp(0.010f, 0.024f, Mathf.Sin(fu * Mathf.PI));
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));

                verts.Add(new Vector3(dir.x * r, -hHalf, dir.z * r));
                verts.Add(new Vector3(dir.x * r, hHalf, dir.z * r));
                uvs.Add(new Vector2(fu, 0f));
                uvs.Add(new Vector2(fu, 1f));
            }
            for (int i = 0; i < segU; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }
            _visorMesh = FinalizeMesh("CurvedVisor", verts, uvs, tris);
            return _visorMesh;
        }

        public static Mesh GetHeadbandRingMesh()
        {
            if (_headbandRingMesh != null) return _headbandRingMesh;
            // Thin ring band hugging the brow of r=0.16 head sphere
            _headbandRingMesh = BuildCylinderBand("HeadbandRing", 24, 0.163f, 0.166f, 0.055f);
            return _headbandRingMesh;
        }

        public static Mesh GetRibbonTailMesh()
        {
            if (_ribbonTailMesh != null) return _ribbonTailMesh;
            // Tapered 3D ribbon strip extending along -Z with gentle S-curve and real thickness
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int segs = 8;
            float length = 0.42f;
            float thick = 0.008f;
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float z = -t * length;
                float y = -t * 0.08f + Mathf.Sin(t * Mathf.PI * 1.6f) * 0.025f;
                float hw = Mathf.Lerp(0.022f, 0.036f, Mathf.Sin(t * Mathf.PI * 0.85f)) * (1f - t * 0.45f);
                if (i == segs) hw = 0.004f;

                // 4 verts per cross-section for solid double-sided cloth strip
                verts.Add(new Vector3(-hw, y + thick, z)); // 0 TL
                verts.Add(new Vector3(hw, y + thick, z));  // 1 TR
                verts.Add(new Vector3(hw, y - thick, z));  // 2 BR
                verts.Add(new Vector3(-hw, y - thick, z)); // 3 BL
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(k * 0.25f, t));
            }
            AddRingQuads(tris, segs, 4);
            _ribbonTailMesh = FinalizeMesh("RibbonTail", verts, uvs, tris);
            return _ribbonTailMesh;
        }

        public static Mesh GetChestplateMesh()
        {
            if (_chestplateMesh != null) return _chestplateMesh;
            // Contoured beveled fantasy breastplate: wide shoulders tapering to waist with front ridge
            var profile = new[]
            {
                new Vector4(0.08f, 0.07f, 0.00f, 0.01f), // waist bottom (rx, rz, y, ridge)
                new Vector4(0.11f, 0.09f, 0.14f, 0.02f),
                new Vector4(0.16f, 0.11f, 0.30f, 0.035f), // chest widest
                new Vector4(0.14f, 0.09f, 0.40f, 0.02f)  // collar top
            };
            _chestplateMesh = BuildContouredOctagon("Chestplate", profile);
            return _chestplateMesh;
        }

        public static Mesh GetPauldronMesh()
        {
            if (_pauldronMesh != null) return _pauldronMesh;
            // Domed beveled shoulder guard
            var profile = new[]
            {
                new Vector4(0.11f, 0.11f, -0.05f, 0.01f),
                new Vector4(0.12f, 0.12f, 0.02f, 0.02f),
                new Vector4(0.08f, 0.08f, 0.07f, 0.01f),
                new Vector4(0.01f, 0.01f, 0.09f, 0.00f)
            };
            _pauldronMesh = BuildContouredOctagon("Pauldron", profile);
            return _pauldronMesh;
        }

        public static Mesh GetSwordBladeMesh(bool jaggedFlame)
        {
            if (!jaggedFlame && _swordBladeMesh != null) return _swordBladeMesh;
            if (jaggedFlame && _flameBladeMesh != null) return _flameBladeMesh;

            // Diamond cross-section sword blade extending +Y from 0 to 1.02
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int slices = jaggedFlame ? 14 : 8;
            for (int i = 0; i <= slices; i++)
            {
                float t = (float)i / slices;
                float y = t * 1.04f;
                float halfW;
                if (t < 0.78f)
                {
                    float u = t / 0.78f;
                    halfW = jaggedFlame
                        ? 0.072f * (1f - u * 0.22f) + Mathf.Sin(u * Mathf.PI * 5f) * 0.016f
                        : Mathf.Lerp(0.068f, 0.050f, u);
                }
                else
                {
                    float tipU = (t - 0.78f) / 0.22f;
                    halfW = Mathf.Lerp(jaggedFlame ? 0.058f : 0.050f, 0.002f, tipU * tipU);
                }
                float halfT = Mathf.Lerp(0.024f, 0.004f, t);

                verts.Add(new Vector3(-halfW, y, 0f));   // Left edge
                verts.Add(new Vector3(0f, y, halfT));    // Front spine
                verts.Add(new Vector3(halfW, y, 0f));    // Right edge
                verts.Add(new Vector3(0f, y, -halfT));   // Back spine
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(k * 0.25f, t));
            }
            AddRingQuads(tris, slices, 4);

            var m = FinalizeMesh(jaggedFlame ? "FlameSwordBlade" : "SwordBlade", verts, uvs, tris);
            if (jaggedFlame) _flameBladeMesh = m;
            else _swordBladeMesh = m;
            return m;
        }

        public static Mesh GetCrossguardMesh(bool winged)
        {
            if (!winged && _crossguardMesh != null) return _crossguardMesh;
            if (winged && _wingedGuardMesh != null) return _wingedGuardMesh;

            // Horizontal swept crossguard along X (-0.18..+0.18)
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int segs = 8;
            float span = winged ? 0.21f : 0.16f;
            for (int i = 0; i <= segs; i++)
            {
                float t = (float)i / segs;
                float u = t * 2f - 1f; // -1 .. +1
                float x = u * span;
                float absU = Mathf.Abs(u);
                float lift = winged ? Mathf.Pow(absU, 1.4f) * 0.075f : absU * absU * 0.028f;
                float hh = Mathf.Lerp(0.036f, 0.014f, absU);
                float hz = Mathf.Lerp(0.042f, 0.020f, absU);

                verts.Add(new Vector3(x, lift + hh, -hz));
                verts.Add(new Vector3(x, lift + hh, hz));
                verts.Add(new Vector3(x, lift - hh, hz));
                verts.Add(new Vector3(x, lift - hh, -hz));
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(t, k * 0.25f));
            }
            AddRingQuads(tris, segs, 4);
            // Cap ends
            tris.Add(0); tris.Add(3); tris.Add(2); tris.Add(0); tris.Add(2); tris.Add(1);
            int last = segs * 4;
            tris.Add(last); tris.Add(last + 1); tris.Add(last + 2); tris.Add(last); tris.Add(last + 2); tris.Add(last + 3);

            var m = FinalizeMesh(winged ? "WingedGuard" : "Crossguard", verts, uvs, tris);
            if (winged) _wingedGuardMesh = m;
            else _crossguardMesh = m;
            return m;
        }

        public static Mesh GetSpearHeadMesh()
        {
            if (_spearHeadMesh != null) return _spearHeadMesh;
            // Barbed leaf spearhead (y = 0..0.44)
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float[] ys = { 0f, 0.06f, 0.12f, 0.17f, 0.30f, 0.44f };
            float[] ws = { 0.026f, 0.090f, 0.048f, 0.078f, 0.044f, 0.002f };
            float[] ts = { 0.026f, 0.030f, 0.025f, 0.022f, 0.012f, 0.002f };

            for (int i = 0; i < ys.Length; i++)
            {
                verts.Add(new Vector3(-ws[i], ys[i], 0f));
                verts.Add(new Vector3(0f, ys[i], ts[i]));
                verts.Add(new Vector3(ws[i], ys[i], 0f));
                verts.Add(new Vector3(0f, ys[i], -ts[i]));
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(k * 0.25f, ys[i] / 0.44f));
            }
            AddRingQuads(tris, ys.Length - 1, 4);
            _spearHeadMesh = FinalizeMesh("SpearHead", verts, uvs, tris);
            return _spearHeadMesh;
        }

        public static Mesh GetBeveledHammerMesh()
        {
            if (_hammerHeadMesh != null) return _hammerHeadMesh;
            // Chamfered octagonal hammer head oriented along Z (-0.32 .. +0.32)
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[] zs = { -0.34f, -0.28f, -0.10f, 0.10f, 0.28f, 0.34f };
            float[] scales = { 0.72f, 1.0f, 0.94f, 0.94f, 1.0f, 0.72f };
            int sides = 8;
            for (int i = 0; i < zs.Length; i++)
            {
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + 0.5f) * (Mathf.PI * 2f / sides);
                    float px = Mathf.Cos(a) * 0.24f * scales[i];
                    float py = Mathf.Sin(a) * 0.20f * scales[i];
                    verts.Add(new Vector3(px, py, zs[i]));
                    uvs.Add(new Vector2((float)s / sides, (float)i / (zs.Length - 1)));
                }
            }
            AddRingQuads(tris, zs.Length - 1, sides, wrapRing: true);
            CapEnds(verts, tris, zs.Length, sides, new Vector3(0, 0, -0.34f), new Vector3(0, 0, 0.34f), uvs);
            _hammerHeadMesh = FinalizeMesh("BeveledHammer", verts, uvs, tris);
            return _hammerHeadMesh;
        }

        public static Mesh GetCrescentArcMesh()
        {
            if (_crescentArcMesh != null) return _crescentArcMesh;
            // Flat 3D swept crescent arc on XZ plane centered at origin (~165 deg sweep, radius 0.52..1.05)
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int segs = 28;
            float sweep = 165f * Mathf.Deg2Rad;
            for (int i = 0; i <= segs; i++)
            {
                float u = (float)i / segs;
                float ang = Mathf.Lerp(-sweep * 0.5f, sweep * 0.5f, u);
                float tip = Mathf.Sin(u * Mathf.PI);
                float rInner = Mathf.Lerp(0.95f, 0.48f, Mathf.Pow(tip, 0.75f));
                float rOuter = 1.05f;
                Vector3 dir = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));

                verts.Add(dir * rInner);
                verts.Add(dir * rOuter);
                uvs.Add(new Vector2(u, 0f));
                uvs.Add(new Vector2(u, 1f));
            }
            for (int i = 0; i < segs; i++)
            {
                int b = i * 2;
                tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
                tris.Add(b + 1); tris.Add(b + 3); tris.Add(b + 2);
            }
            _crescentArcMesh = FinalizeMesh("CrescentArc", verts, uvs, tris);
            return _crescentArcMesh;
        }

        public static Mesh GetWaterDropletMesh()
        {
            if (_waterDropletMesh != null) return _waterDropletMesh;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stacks = 12;
            int slices = 16;
            for (int y = 0; y <= stacks; y++)
            {
                float t = (float)y / stacks; // 0 bottom round, 1 pointed tip
                float py = Mathf.Lerp(-0.18f, 0.30f, t);
                float r = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t * 0.55f, 1.35f) * 0.24f;
                if (y == 0 || y == stacks) r = 0.001f;

                for (int x = 0; x <= slices; x++)
                {
                    float u = (float)x / slices;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, py, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2(u, t));
                }
            }
            AddGridQuads(tris, stacks, slices);
            _waterDropletMesh = FinalizeMesh("WaterDroplet", verts, uvs, tris);
            return _waterDropletMesh;
        }

        public static Mesh GetHemisphereDomeMesh()
        {
            if (_hemisphereDomeMesh != null) return _hemisphereDomeMesh;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int stacks = 14;
            int slices = 28;
            for (int y = 0; y <= stacks; y++)
            {
                float v = (float)y / stacks; // 0 base -> 1 pole
                float phi = v * Mathf.PI * 0.5f;
                float r = Mathf.Cos(phi);
                float py = Mathf.Sin(phi);
                for (int x = 0; x <= slices; x++)
                {
                    float u = (float)x / slices;
                    float theta = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(theta) * r, py, Mathf.Sin(theta) * r));
                    uvs.Add(new Vector2(u, v));
                }
            }
            AddGridQuads(tris, stacks, slices);
            _hemisphereDomeMesh = FinalizeMesh("HemisphereDome", verts, uvs, tris);
            return _hemisphereDomeMesh;
        }

        public static Mesh GetOpenCylinderMesh()
        {
            if (_openCylinderMesh != null) return _openCylinderMesh;
            _openCylinderMesh = BuildCylinderBand("OpenCylinder", 28, 1.0f, 1.0f, 1.0f, centerY: false);
            return _openCylinderMesh;
        }

        private static Mesh BuildCylinderBand(string meshName, int slices, float rBot, float rTop, float height, bool centerY = true)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float y0 = centerY ? -height * 0.5f : 0f;
            float y1 = centerY ? height * 0.5f : height;

            for (int y = 0; y <= 1; y++)
            {
                float r = y == 0 ? rBot : rTop;
                float py = y == 0 ? y0 : y1;
                for (int x = 0; x <= slices; x++)
                {
                    float u = (float)x / slices;
                    float a = u * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * r, py, Mathf.Sin(a) * r));
                    uvs.Add(new Vector2(u, y));
                }
            }
            AddGridQuads(tris, 1, slices);
            return FinalizeMesh(meshName, verts, uvs, tris);
        }

        private static Mesh BuildContouredOctagon(string meshName, Vector4[] profile)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            int sides = 8;

            for (int r = 0; r < profile.Length; r++)
            {
                float rx = profile[r].x;
                float rz = profile[r].y;
                float y = profile[r].z;
                float ridge = profile[r].w;

                for (int s = 0; s < sides; s++)
                {
                    float a = s * (Mathf.PI * 2f / sides);
                    float px = Mathf.Sin(a) * rx;
                    float pz = Mathf.Cos(a) * rz;
                    if (s == 0) pz += ridge; // Front beveled sternum highlight
                    verts.Add(new Vector3(px, y, pz));
                    uvs.Add(new Vector2((float)s / sides, (float)r / (profile.Length - 1)));
                }
            }
            AddRingQuads(tris, profile.Length - 1, sides, wrapRing: true);
            CapEnds(verts, tris, profile.Length, sides, new Vector3(0, profile[0].z, 0), new Vector3(0, profile[profile.Length - 1].z, 0), uvs);
            return FinalizeMesh(meshName, verts, uvs, tris);
        }

        private static void AddRingQuads(List<int> tris, int rings, int vertsPerRing, bool wrapRing = true)
        {
            for (int r = 0; r < rings; r++)
            {
                int rowA = r * vertsPerRing;
                int rowB = (r + 1) * vertsPerRing;
                int count = wrapRing ? vertsPerRing : vertsPerRing - 1;
                for (int s = 0; s < count; s++)
                {
                    int next = (s + 1) % vertsPerRing;
                    tris.Add(rowA + s); tris.Add(rowB + s); tris.Add(rowA + next);
                    tris.Add(rowA + next); tris.Add(rowB + s); tris.Add(rowB + next);
                }
            }
        }

        private static void AddGridQuads(List<int> tris, int stacks, int slices)
        {
            int stride = slices + 1;
            for (int y = 0; y < stacks; y++)
            {
                for (int x = 0; x < slices; x++)
                {
                    int i0 = y * stride + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + stride;
                    int i3 = i2 + 1;
                    tris.Add(i0); tris.Add(i2); tris.Add(i1);
                    tris.Add(i1); tris.Add(i2); tris.Add(i3);
                }
            }
        }

        private static void CapEnds(List<Vector3> verts, List<int> tris, int rings, int sides, Vector3 botCenter, Vector3 topCenter, List<Vector2> uvs)
        {
            int botIdx = verts.Count;
            verts.Add(botCenter); uvs.Add(new Vector2(0.5f, 0f));
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(botIdx); tris.Add(s); tris.Add(next);
            }

            int topIdx = verts.Count;
            verts.Add(topCenter); uvs.Add(new Vector2(0.5f, 1f));
            int topRow = (rings - 1) * sides;
            for (int s = 0; s < sides; s++)
            {
                int next = (s + 1) % sides;
                tris.Add(topIdx); tris.Add(topRow + next); tris.Add(topRow + s);
            }
        }

        private static Mesh FinalizeMesh(string meshName, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            var m = new Mesh { name = meshName };
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetTriangles(tris, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}

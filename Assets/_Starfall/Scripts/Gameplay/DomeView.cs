using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Visual representation of the AEGIS dome. Reads the segment state from <see cref="ShieldGrid"/> every frame
    /// and never changes it (gameplay state and presentation are separate).
    ///
    /// Every segment is its own curved mesh (rim + glass fill) so the dome visibly loses the exact section that
    /// was destroyed:
    ///   intact    – teal rim and glass
    ///   damaged   – amber rim, thinner glass
    ///   critical  – red, unstable rim (jitter + flicker), almost no glass
    ///   breached  – section gone, only torn glowing edges remain
    ///   rebooting – the rim regrows from both edges towards the centre while the reboot charges
    /// Impacts light up locally at the hit point.
    /// </summary>
    public class DomeView : MonoBehaviour
    {
        const int Cols = 12;
        const float RimUp = 0.05f, RimDown = 0.11f, GlassDepth = 1.5f;

        ShieldGrid grid;
        readonly Mesh[] meshes = new Mesh[ShieldGrid.Segments];
        readonly MeshRenderer[] renderers = new MeshRenderer[ShieldGrid.Segments];
        readonly Vector3[][] baseVerts = new Vector3[ShieldGrid.Segments][];
        readonly Vector3[][] verts = new Vector3[ShieldGrid.Segments][];
        readonly Color[][] colors = new Color[ShieldGrid.Segments][];
        readonly float[][] xs = new float[ShieldGrid.Segments][];
        readonly float[] jitterSeed = new float[ShieldGrid.Segments];
        MaterialPropertyBlock mpb;

        public void Init(ShieldGrid owner, GameDatabase db)
        {
            grid = owner;
            mpb = new MaterialPropertyBlock();
            mpb.SetTexture("_MainTex", Texture2D.whiteTexture);
            for (int i = 0; i < ShieldGrid.Segments; i++)
            {
                var go = new GameObject("DomeSegment" + i);
                go.transform.SetParent(transform, false);
                var mf = go.AddComponent<MeshFilter>();
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = db.spriteAdditive;
                mr.sortingOrder = 6;
                mr.SetPropertyBlock(mpb);
                meshes[i] = new Mesh { name = "Dome" + i };
                meshes[i].MarkDynamic();
                mf.sharedMesh = meshes[i];
                renderers[i] = mr;
                jitterSeed[i] = Random.Range(0f, 100f);
            }
            Rebuild();
        }

        /// <summary>Rebuilds the curved geometry (camera fit / aspect ratio changed).</summary>
        public void Rebuild()
        {
            for (int i = 0; i < ShieldGrid.Segments; i++)
            {
                grid.SegmentRange(i, out float x0, out float x1);
                var v = new Vector3[(Cols + 1) * 4];
                var c = new Color[v.Length];
                var x = new float[Cols + 1];
                var tris = new int[Cols * 12];
                for (int k = 0; k <= Cols; k++)
                {
                    float px = Mathf.Lerp(x0, x1, k / (float)Cols);
                    float y = grid.DomeY(px);
                    x[k] = px;
                    v[k * 4 + 0] = new Vector3(px, y + RimUp, 0f);        // rim top
                    v[k * 4 + 1] = new Vector3(px, y - RimDown, 0f);      // rim bottom / glass top
                    v[k * 4 + 2] = new Vector3(px, y - RimDown, 0f);      // glass top (separate colour)
                    v[k * 4 + 3] = new Vector3(px, y - GlassDepth, 0f);   // glass bottom (faded out)
                }
                int t = 0;
                for (int k = 0; k < Cols; k++)
                {
                    int a = k * 4, b = (k + 1) * 4;
                    // rim quad
                    tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                    tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
                    // glass quad
                    tris[t++] = a + 2; tris[t++] = b + 2; tris[t++] = a + 3;
                    tris[t++] = a + 3; tris[t++] = b + 2; tris[t++] = b + 3;
                }
                var m = meshes[i];
                m.Clear();
                m.vertices = v;
                m.colors = c;
                m.triangles = tris;
                m.RecalculateBounds();
                baseVerts[i] = v;
                verts[i] = (Vector3[])v.Clone();
                colors[i] = c;
                xs[i] = x;
            }
        }

        static Color StateColor(float k) => k > 0.67f ? Theme.Accent : k > 0.34f ? Theme.Accent2 : Theme.Danger;

        void LateUpdate()
        {
            if (grid == null || baseVerts[0] == null) return;
            float t = Time.time;
            float ready = grid.SurgeReady ? 0.25f + 0.25f * Mathf.Sin(t * 6f) : 0f;
            float idle = grid.Running ? 1f : 0.75f;

            for (int i = 0; i < ShieldGrid.Segments; i++)
            {
                var s = grid.GetSegmentState(i);
                var bv = baseVerts[i];
                var v = verts[i];
                var col = colors[i];
                bool broken = s.hp01 <= 0f;
                Color baseC = StateColor(s.hp01);

                float rimA, glassA, jitter = 0f;
                if (!broken)
                {
                    if (s.hp01 > 0.67f) { rimA = 0.85f; glassA = 0.2f; }
                    else if (s.hp01 > 0.34f) { rimA = 0.75f; glassA = 0.12f; }
                    else
                    {
                        // critical: unstable rim
                        float fl = Mathf.PerlinNoise(t * 9f, jitterSeed[i]);
                        rimA = 0.35f + 0.5f * fl;
                        glassA = 0.05f + 0.04f * fl;
                        jitter = 0.05f;
                    }
                }
                else
                {
                    rimA = 0f;
                    glassA = 0f;
                }

                for (int k = 0; k <= Cols; k++)
                {
                    float u = k / (float)Cols;
                    float px = xs[i][k];
                    // local impact highlight
                    float impact = 0f;
                    if (s.impactAge < 0.6f)
                    {
                        float d = Mathf.Abs(px - s.impactX);
                        impact = Mathf.Exp(-d * d * 3f) * Mathf.Exp(-s.impactAge * 6f);
                    }

                    float a = rimA, g = glassA;
                    Color c = baseC;
                    if (broken)
                    {
                        // torn, glowing edges where the neighbours still stand
                        float edge = Mathf.Min(u, 1f - u) * Cols;
                        float stub = Mathf.Clamp01(1.4f - edge) * (0.45f + 0.35f * Mathf.PerlinNoise(t * 12f, jitterSeed[i] + k));
                        a = stub;
                        c = Theme.Danger;
                        if (s.regen01 > 0f)
                        {
                            // rebuild grows from both edges to the centre
                            float grown = Mathf.Abs(u - 0.5f) * 2f >= 1f - s.regen01 ? 1f : 0f;
                            a = Mathf.Max(a, grown * (0.35f + 0.25f * Mathf.Sin(t * 10f + k)));
                            g = grown * 0.05f;
                            if (grown > 0f) c = Theme.Accent;
                        }
                        // collapse flash right after the breach
                        if (s.breachAge < 0.4f)
                        {
                            float f = 1f - s.breachAge / 0.4f;
                            a = Mathf.Max(a, f);
                            c = Color.Lerp(Theme.Danger, Color.white, f * 0.5f);
                        }
                    }
                    else if (s.regen01 > 0f && s.hp01 < 1f)
                    {
                        // topping up a damaged section: a soft travelling shimmer
                        a += 0.15f * Mathf.Max(0f, Mathf.Sin(u * 9f - t * 7f));
                    }

                    a = Mathf.Clamp01((a + impact * 0.9f + (broken ? 0f : ready)) * idle);
                    g = Mathf.Clamp01((g + impact * 0.25f) * idle);
                    Color rim = Color.Lerp(c, Color.white, Mathf.Clamp01(impact * 0.7f + s.flash * 0.4f));

                    float jy = jitter > 0f ? (Mathf.PerlinNoise(px * 3f, t * 6f + jitterSeed[i]) - 0.5f) * 2f * jitter : 0f;
                    v[k * 4 + 0] = bv[k * 4 + 0] + new Vector3(0f, jy, 0f);
                    v[k * 4 + 1] = bv[k * 4 + 1] + new Vector3(0f, jy, 0f);
                    v[k * 4 + 2] = bv[k * 4 + 2];
                    v[k * 4 + 3] = bv[k * 4 + 3];
                    col[k * 4 + 0] = new Color(rim.r, rim.g, rim.b, a);
                    col[k * 4 + 1] = new Color(rim.r, rim.g, rim.b, a * 0.55f);
                    col[k * 4 + 2] = new Color(c.r, c.g, c.b, g);
                    col[k * 4 + 3] = new Color(c.r, c.g, c.b, 0f);
                }
                meshes[i].vertices = v;
                meshes[i].colors = col;
            }
        }
    }
}

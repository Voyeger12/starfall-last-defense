using UnityEngine;

namespace Starfall
{
    /// <summary>
    /// Multi-layer parallax space: nebula, three star layers, drifting planets and small space events
    /// (comets, nebula lightning). Speed reacts to wave transitions and the combo multiplier.
    /// </summary>
    public class BackgroundController : MonoBehaviour
    {
        class Layer
        {
            public MeshRenderer mr;
            public Material mat;
            public float speed;       // uv per second
            public float parallax;    // horizontal parallax factor
            public float tileWorld;   // world units per texture tile
            public Vector2 offset;
            public Color baseTint;
        }

        Layer[] layers;
        Layer wisps;
        Camera cam;
        GameDatabase db;
        SpriteRenderer planetA, planetB, comet;
        Vector2 cometVel;
        float cometTimer = 12f;
        float lightningTimer = 9f, lightning;
        float warpTimer, warpMult = 1f, speedMult = 1f;
        float intensity, intensityTarget;

        class Planet
        {
            public SpriteRenderer sr;
            public float baseX, y, speed, parallax, minSpeed, maxSpeed, minScale, maxScale;
            public bool themed;      // keeps the theme colour when it drifts round again
            public Color tint;
            public Sprite defaultSprite;
            public float defMinScale, defMaxScale;
            public bool anchored;    // stays where it is (the mothership over the battle)
        }

        /// <summary>Look of a campaign location (0 = default space over Vesta).</summary>
        public enum SpaceTheme { Default, Belt, Ceres, Siege, Mothership, EarthOrbit, Hangars }

        public SpaceTheme Theme { get; private set; }

        /// <summary>
        /// Recolours the nebula and wisps and swaps the large planet for the location's landmark (Ceres, the burning
        /// Earth, the mothership). Tints blend over a couple of seconds so a change mid-act reads as travel.
        /// </summary>
        public void SetTheme(SpaceTheme t, bool instant = false)
        {
            Theme = t;
            Color nebula = new Color(0.85f, 0.88f, 0.95f, 1f), wisp = new Color(0.12f, 0.14f, 0.2f, 1f), far = new Color(0.7f, 0.75f, 0.85f, 1f);
            Sprite landmark = null;
            float size = 0f;
            Color landTint = Color.white;
            switch (t)
            {
                case SpaceTheme.Belt:
                    nebula = new Color(0.95f, 0.84f, 0.74f, 1f); wisp = new Color(0.2f, 0.13f, 0.08f, 1f); far = new Color(0.8f, 0.72f, 0.62f, 1f);
                    break;
                case SpaceTheme.Ceres:
                    nebula = new Color(0.68f, 0.88f, 1.05f, 1f); wisp = new Color(0.07f, 0.16f, 0.24f, 1f); far = new Color(0.7f, 0.85f, 1f, 1f);
                    landmark = db.planetMoon; size = 7.5f; landTint = new Color(0.78f, 0.9f, 1f);
                    break;
                case SpaceTheme.Siege:
                    nebula = new Color(1.05f, 0.68f, 0.62f, 1f); wisp = new Color(0.26f, 0.08f, 0.06f, 1f); far = new Color(0.9f, 0.7f, 0.65f, 1f);
                    landmark = MenuKit.S("story_earth_burning"); size = 6.5f; landTint = new Color(1f, 0.85f, 0.8f, 0.9f);
                    break;
                case SpaceTheme.EarthOrbit:
                    nebula = new Color(1f, 0.72f, 0.6f, 1f); wisp = new Color(0.22f, 0.1f, 0.05f, 1f); far = new Color(0.9f, 0.75f, 0.65f, 1f);
                    landmark = MenuKit.S("story_earth_burning"); size = 16f; landTint = Color.white;
                    break;
                case SpaceTheme.Mothership:
                    nebula = new Color(0.62f, 0.5f, 0.78f, 1f); wisp = new Color(0.2f, 0.05f, 0.26f, 1f); far = new Color(0.65f, 0.55f, 0.8f, 1f);
                    landmark = MenuKit.S("story_mothership"); size = 15f; landTint = new Color(0.55f, 0.5f, 0.65f, 0.85f);
                    break;
                case SpaceTheme.Hangars:
                    nebula = new Color(0.45f, 0.32f, 0.55f, 1f); wisp = new Color(0.3f, 0.06f, 0.24f, 1f); far = new Color(0.5f, 0.4f, 0.6f, 1f);
                    landmark = MenuKit.S("story_mothership"); size = 26f; landTint = new Color(0.4f, 0.34f, 0.48f, 0.9f);
                    break;
            }
            themeNebula = nebula;
            themeWisp = wisp;
            themeFar = far;
            if (instant) themeBlend = 1f; else themeBlend = 0f;
            fromNebula = instant ? nebula : layers[0].baseTint;
            fromWisp = instant ? wisp : wisps.baseTint;
            fromFar = instant ? far : layers[1].baseTint;

            // the landmark replaces the gas giant; default space brings the gas giant back
            gas.themed = landmark != null;
            gas.anchored = false;
            gas.sr.sprite = landmark != null ? landmark : gas.defaultSprite;
            if (landmark != null)
            {
                float s = size / Mathf.Max(0.01f, landmark.bounds.size.x);
                gas.minScale = gas.maxScale = s;
                gas.tint = landTint;
                gas.sr.color = landTint;
                gas.sr.transform.localScale = Vector3.one * s;
                gas.sr.transform.rotation = Quaternion.identity;
                // bring it into view from the top instead of waiting for the next drift cycle
                gas.y = Arena.Top + size * 0.25f;
                gas.baseX = Random.Range(-Arena.ViewHalfWidth * 0.4f, Arena.ViewHalfWidth * 0.4f);
                gas.speed = gas.minSpeed = gas.maxSpeed = 0.05f;
                // the mothership does not drift past – it hangs over the battle, filling the top of the sky
                gas.anchored = t == SpaceTheme.Mothership || t == SpaceTheme.Hangars;
                if (gas.anchored) gas.y = Arena.Top + size * (t == SpaceTheme.Hangars ? 0.05f : 0.12f);
            }
            else
            {
                gas.minScale = gas.defMinScale;
                gas.maxScale = gas.defMaxScale;
                gas.minSpeed = 0.045f;
                gas.maxSpeed = 0.08f;
            }
        }

        Color themeNebula, themeWisp, themeFar, fromNebula, fromWisp, fromFar;
        float themeBlend = 1f;

        Planet gas, moon;

        public void Init(GameDatabase database, Camera camera)
        {
            db = database;
            cam = camera;
            layers = new[]
            {
                MakeLayer("Nebula", db.nebulaBase, db.scrollOpaque, -100, 0.0025f, 0.004f, 34f, new Color(0.85f, 0.88f, 0.95f, 1f)),
                MakeLayer("StarsFar", db.starsFar, db.scrollAdditive, -95, 0.004f, 0.008f, 16f, new Color(0.7f, 0.75f, 0.85f, 1f)),
                MakeLayer("Wisps", db.nebulaWisps, db.scrollAdditive, -92, 0.006f, 0.012f, 30f, new Color(0.12f, 0.14f, 0.2f, 1f)),
                MakeLayer("StarsMid", db.starsMid, db.scrollAdditive, -90, 0.012f, 0.02f, 18f, new Color(0.85f, 0.88f, 0.95f, 1f)),
                MakeLayer("StarsNear", db.starsNear, db.scrollAdditive, -70, 0.035f, 0.04f, 22f, new Color(1f, 1f, 1.05f, 1f)),
            };
            wisps = layers[2];

            planetA = MakeSprite("PlanetGas", db.planetGas, -80, db.spriteAlpha);
            planetA.transform.localScale = Vector3.one * 1.9f;
            planetA.color = new Color(0.82f, 0.84f, 0.88f);
            gas = new Planet { sr = planetA, baseX = 4.5f, y = 4.2f, speed = 0.06f, parallax = 0.05f, minSpeed = 0.045f, maxSpeed = 0.08f, minScale = 1.5f, maxScale = 2.3f,
                defaultSprite = db.planetGas, defMinScale = 1.5f, defMaxScale = 2.3f };
            planetB = MakeSprite("PlanetMoon", db.planetMoon, -79, db.spriteAlpha);
            planetB.transform.localScale = Vector3.one * 1.5f;
            planetB.color = new Color(0.82f, 0.82f, 0.84f);
            moon = new Planet { sr = planetB, baseX = 10.5f, y = 12f, speed = 0.15f, parallax = 0.1f, minSpeed = 0.12f, maxSpeed = 0.2f, minScale = 0.8f, maxScale = 1.4f };

            comet = MakeSprite("Comet", db.glow, -85, db.spriteAdditive);
            comet.gameObject.SetActive(false);
            themeNebula = layers[0].baseTint;
            themeWisp = wisps.baseTint;
            themeFar = layers[1].baseTint;

            Refit();
        }

        Layer MakeLayer(string n, Texture2D tex, Material baseMat, int order, float speed, float parallax, float tile, Color tint)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = n;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            var mr = go.GetComponent<MeshRenderer>();
            var mat = new Material(baseMat);
            mat.mainTexture = tex;
            mat.SetColor("_Tint", tint);
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return new Layer { mr = mr, mat = mat, speed = speed, parallax = parallax, tileWorld = tile, baseTint = tint, offset = new Vector2(Random.value, Random.value) };
        }

        SpriteRenderer MakeSprite(string n, Sprite s, int order, Material m)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.sharedMaterial = m;
            return sr;
        }

        /// <summary>Resizes the layer quads to cover the view (called on resolution changes).</summary>
        public void Refit()
        {
            float h = Arena.Top * 2f + 3f;
            float w = Arena.ViewHalfWidth * 2f + 3f;
            foreach (var l in layers)
            {
                l.mr.transform.localScale = new Vector3(w, h, 1f);
                l.mr.transform.localPosition = new Vector3(0f, 0f, 5f);
                l.mat.SetVector("_Tiling", new Vector4(w / l.tileWorld, h / l.tileWorld, 0f, 0f));
            }
        }

        /// <summary>Hyperspace-like speed burst, used between waves.</summary>
        public void Warp(float seconds, float multiplier)
        {
            warpTimer = seconds;
            warpMult = multiplier;
        }

        public void SetIntensity(int multiplierLevel)
        {
            intensityTarget = Mathf.Clamp01(multiplierLevel / 6f);
        }

        public void FlashNebula(float amount)
        {
            lightning = Mathf.Max(lightning, amount);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var gm = GameManager.I;
            if (gm != null && gm.State == GameState.Playing && gm.Score != null) intensityTarget = Mathf.Clamp01(gm.Score.MultiplierLevel / 6f);
            else if (gm != null && gm.State == GameState.Menu) intensityTarget = 0f;
            intensity = Mathf.MoveTowards(intensity, intensityTarget, dt * 0.5f);

            if (warpTimer > 0f) warpTimer -= dt;
            float targetSpeed = (warpTimer > 0f ? warpMult : 1f) * (1f + intensity * 1.5f);
            speedMult = Mathf.Lerp(speedMult, targetSpeed, 1f - Mathf.Exp(-dt * (warpTimer > 0f ? 3f : 1.5f)));

            float px = 0f;
            if (gm != null && gm.Player != null && gm.Player.isActiveAndEnabled) px = gm.Player.transform.position.x;

            lightningTimer -= dt;
            if (lightningTimer <= 0f)
            {
                lightningTimer = Random.Range(10f, 22f);
                lightning = Random.Range(0.5f, 1f);
            }
            lightning = Mathf.MoveTowards(lightning, 0f, dt * 2.5f);
            float flicker = lightning > 0f ? lightning * (0.6f + 0.4f * Mathf.Sin(Time.time * 60f)) : 0f;

            if (themeBlend < 1f)
            {
                themeBlend = Mathf.MoveTowards(themeBlend, 1f, dt * 0.5f);
                layers[0].baseTint = Color.Lerp(fromNebula, themeNebula, themeBlend);
                layers[1].baseTint = Color.Lerp(fromFar, themeFar, themeBlend);
                wisps.baseTint = Color.Lerp(fromWisp, themeWisp, themeBlend);
                layers[0].mat.SetColor("_Tint", layers[0].baseTint);
                layers[1].mat.SetColor("_Tint", layers[1].baseTint);
            }
            foreach (var l in layers)
            {
                l.offset.y += l.speed * speedMult * dt;
                l.offset.y %= 1000f;
                Vector2 o = l.offset + new Vector2(px * l.parallax / l.tileWorld * 4f, 0f);
                l.mat.SetVector("_Offset", o);
            }
            Color wt = wisps.baseTint * (1f + intensity * 0.5f + flicker * 0.8f);
            wt.a = 1f;
            wisps.mat.SetColor("_Tint", wt);

            DriftPlanet(gas, dt, px);
            DriftPlanet(moon, dt, px);
            UpdateComet(dt);
        }

        void DriftPlanet(Planet p, float dt, float px)
        {
            var t = p.sr.transform;
            if (p.anchored)
            {
                // a slow sway instead of a drift
                t.position = new Vector3(p.baseX - px * p.parallax + Mathf.Sin(Time.time * 0.05f) * 0.6f, p.y + Mathf.Sin(Time.time * 0.08f) * 0.3f, 0f);
                return;
            }
            p.y -= p.speed * speedMult * dt;
            // real half-height of the sprite (landmarks are much larger than the stock planets)
            float radius = p.sr.sprite != null ? p.sr.sprite.bounds.extents.y * t.localScale.y : t.localScale.x * 1.6f;
            if (p.y < Arena.Bottom - radius)
            {
                float s = Random.Range(p.minScale, p.maxScale);
                t.localScale = Vector3.one * s;
                p.speed = Random.Range(p.minSpeed, p.maxSpeed);
                p.y = Arena.Top + (p.sr.sprite != null ? p.sr.sprite.bounds.extents.y * s : s * 1.7f);
                p.baseX = Random.Range(-Arena.ViewHalfWidth + 2f, Arena.ViewHalfWidth - 2f);
                p.sr.color = p.themed ? p.tint : Color.HSVToRGB(Random.value, Random.Range(0f, 0.08f), 0.95f);
                t.rotation = p.themed ? Quaternion.identity : Quaternion.Euler(0f, 0f, Random.Range(-30f, 30f));
            }
            t.position = new Vector3(p.baseX - px * p.parallax, p.y, 0f);
        }

        void UpdateComet(float dt)
        {
            if (!comet.gameObject.activeSelf)
            {
                cometTimer -= dt;
                if (cometTimer > 0f) return;
                cometTimer = Random.Range(18f, 40f);
                bool left = Random.value < 0.5f;
                comet.transform.position = new Vector3(left ? -Arena.ViewHalfWidth - 2f : Arena.ViewHalfWidth + 2f, Random.Range(2f, Arena.Top), 0f);
                cometVel = new Vector2(left ? 1f : -1f, -Random.Range(0.25f, 0.6f)).normalized * Random.Range(9f, 14f);
                comet.transform.localScale = new Vector3(0.35f, 4.5f, 1f);
                comet.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(cometVel.y, cometVel.x) * Mathf.Rad2Deg - 90f);
                comet.color = new Color(0.6f, 0.9f, 1f, 0.9f);
                comet.gameObject.SetActive(true);
                return;
            }
            Vector3 p = comet.transform.position + (Vector3)(cometVel * dt);
            comet.transform.position = p;
            if (Mathf.Abs(p.x) > Arena.ViewHalfWidth + 3f || p.y < Arena.Bottom - 3f) comet.gameObject.SetActive(false);
        }
    }
}

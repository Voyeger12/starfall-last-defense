using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V2 = UnityEngine.Vector2;

namespace Starfall.EditorTools
{
    /// <summary>
    /// Reproducible project setup: import settings, materials, data assets, prefabs, the start scene,
    /// player settings and the Windows build. Run from the "Starfall" menu or in batch mode:
    ///   Unity -batchmode -projectPath . -executeMethod Starfall.EditorTools.StarfallBuilder.SetupAndBuild -quit
    /// </summary>
    public static class StarfallBuilder
    {
        const string Root = "Assets/_Starfall";
        const string ScenePath = Root + "/Scenes/Starfall.unity";
        public const string BuildPath = "Builds/Windows/StarfallLastDefense.exe";

        [MenuItem("Starfall/1. Setup Project (assets, prefabs, scene)")]
        public static void Setup()
        {
            ConfigureTextures();
            ConfigureAudio();
            var db = BuildData();
            BuildScene(db);
            ConfigurePlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("[Starfall] Setup complete.");
        }

        [MenuItem("Starfall/2. Build Windows (x64)")]
        public static void BuildWindows()
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = BuildPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[Starfall] Build {s.result}: {s.totalSize / (1024 * 1024)} MB, {s.totalErrors} errors, {s.totalWarnings} warnings, {s.totalTime.TotalSeconds:F0}s → {BuildPath}");
            if (Application.isBatchMode) EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static void SetupAndBuild()
        {
            Setup();
            BuildWindows();
        }

        public static void SetupOnly()
        {
            Setup();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        // ------------------------------------------------------------------ import settings
        static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                string folder = Path.GetFileName(Path.GetDirectoryName(path));
                string name = Path.GetFileNameWithoutExtension(path);
                if (folder == "Cinematic")
                {
                    StarfallCinematicBuilder.ConfigureTexture(imp, name);
                    imp.SaveAndReimport();
                    continue;
                }
                bool tiled = folder == "Background" && !name.StartsWith("planet") && name != "colony";

                imp.textureType = tiled ? TextureImporterType.Default : TextureImporterType.Sprite;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = tiled || folder == "Particles";
                imp.wrapMode = tiled || name == "scanline" || name == "hex_tile" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.filterMode = FilterMode.Bilinear;
                imp.textureCompression = folder == "Background" || name.EndsWith("_bg") ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
                imp.maxTextureSize = 2048;
                imp.sRGBTexture = true;

                if (!tiled)
                {
                    imp.spriteImportMode = SpriteImportMode.Single;
                    var st = new TextureImporterSettings();
                    imp.ReadTextureSettings(st);
                    st.spriteMeshType = SpriteMeshType.FullRect;
                    st.spriteAlignment = name == "flame" ? (int)SpriteAlignment.TopCenter : (int)SpriteAlignment.Center;
                    float ppu = 160f;
                    if (folder == "Particles") ppu = TextureWidth(path);
                    else if (name.StartsWith("beam_")) ppu = 64f;
                    else if (folder == "UI" || folder == "Menu") ppu = 100f;
                    else if (name == "colony") ppu = 100f;
                    st.spritePixelsPerUnit = ppu;
                    imp.SetTextureSettings(st);
                    imp.spriteBorder = name == "panel" || name == "button" ? new Vector4(24, 24, 24, 24) : MenuBorder(name);
                }
                imp.SaveAndReimport();
            }
        }

        /// <summary>9-slice borders (left, bottom, right, top) of the Fleet Ops UI kit.</summary>
        static Vector4 MenuBorder(string name)
        {
            switch (name)
            {
                case "frame_panel": return new Vector4(40, 40, 40, 40);
                case "frame_card":
                case "frame_card_line": return new Vector4(34, 34, 34, 34);
                case "frame_solid": return new Vector4(30, 30, 30, 30);
                case "button_slant":
                case "button_slant_outline": return new Vector4(36, 0, 36, 0);
                case "tab": return new Vector4(24, 0, 24, 0);
                case "keycap": return new Vector4(14, 14, 14, 14);
                default: return Vector4.zero;
            }
        }

        static float TextureWidth(string path)
        {
            var bytes = File.ReadAllBytes(path);
            // PNG IHDR width (big endian) at byte 16
            return (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
        }

        static void ConfigureAudio()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Root + "/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as AudioImporter;
                if (imp == null) continue;
                bool music = path.Contains("/Music/");
                var s = imp.defaultSampleSettings;
                s.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
                s.quality = music ? 0.7f : 1f;
                imp.defaultSampleSettings = s;
                imp.loadInBackground = music;
                imp.forceToMono = !music;
                imp.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------ data
        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
        static Sprite S(string name) => Load<Sprite>($"{Root}/Art/Sprites/{name}.png");
        static Sprite P(string name) => Load<Sprite>($"{Root}/Art/Particles/{name}.png");
        static Texture2D PT(string name) => Load<Texture2D>($"{Root}/Art/Particles/{name}.png");
        static Texture2D BG(string name) => Load<Texture2D>($"{Root}/Art/Background/{name}.png");
        static Sprite BGS(string name) => Load<Sprite>($"{Root}/Art/Background/{name}.png");
        static Sprite UI(string name) => Load<Sprite>($"{Root}/Art/UI/{name}.png");

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = Load<T>(path);
            if (a != null) return a;
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        static Material Mat(string name, string shader, float src, float dst, float intensity)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var sh = Shader.Find(shader);
            var m = Load<Material>(path);
            if (m == null)
            {
                m = new Material(sh);
                AssetDatabase.CreateAsset(m, path);
            }
            else m.shader = sh;
            m.SetFloat("_SrcBlend", src);
            m.SetFloat("_DstBlend", dst);
            if (m.HasProperty("_Intensity")) m.SetFloat("_Intensity", intensity);
            EditorUtility.SetDirty(m);
            return m;
        }

        static EnemyDefinition Enemy(string id, EnemyKind kind, string display, Sprite sprite, float scale, float hp, int score, float radius,
            Color glow, Color expl, ExplosionSize size, float bulletSpeed, float drop, Vector2 cooldown, float telegraph = 0.35f, bool armored = false)
        {
            var e = Asset<EnemyDefinition>($"{Root}/Data/Enemy_{id}.asset");
            e.kind = kind;
            e.displayName = display;
            e.sprite = sprite;
            e.scale = scale;
            e.maxHealth = hp;
            e.score = score;
            e.hitRadius = radius;
            e.glowColor = glow;
            e.explosionColor = expl;
            e.explosion = size;
            e.bulletSpeed = bulletSpeed;
            e.dropChance = drop;
            e.attackCooldown = cooldown;
            e.telegraphTime = telegraph;
            e.armored = armored;
            EditorUtility.SetDirty(e);
            return e;
        }

        static UpgradeDefinition Up(UpgradeId id, UpgradeCategory cat, string en, string de, string descEn, string descDe, int max, float weight, int rarity, string icon, Color color)
        {
            return new UpgradeDefinition { id = id, category = cat, nameEn = en, nameDe = de, descEn = descEn, descDe = descDe, maxLevel = max, weight = weight, rarity = rarity, icon = S(icon), color = color };
        }

        /// <summary>Makes a card exclusive to one hull and uses the hull as its icon.</summary>
        static UpgradeDefinition Ship(int index, UpgradeDefinition u, GameDatabase db)
        {
            u.shipOnly = index;
            if (db.ships != null && index < db.ships.Count && db.ships[index].sprite != null) u.icon = db.ships[index].sprite;
            return u;
        }

        /// <summary>Combat role, defences and alternative looks of an enemy archetype.</summary>
        static void Traits(EnemyDefinition e, EnemyRole role, float armor, float shield, bool evasive, Sprite veteran, params Sprite[] variants)
        {
            e.role = role;
            e.armor = armor;
            e.shield = shield;
            e.evasive = evasive;
            e.veteranSprite = veteran;
            e.variants = variants;
            EditorUtility.SetDirty(e);
        }

        static FormationRow Row(EnemyDefinition e, int count, float spacing = 1f) => new FormationRow { enemy = e, count = count, spacing = spacing };

        static WaveDefinition Wave(string title, string sub, float speed, float fire, float kami, float strafe, int elites, WaveEvent ev, params FormationRow[] rows)
        {
            return new WaveDefinition
            {
                title = title, subtitle = sub, formationSpeed = speed, fireRate = fire, kamikazeInterval = kami,
                strafeInterval = strafe, eliteCount = elites, waveEvent = ev, rows = rows.ToList()
            };
        }

        static GameDatabase BuildData()
        {
            var db = Asset<GameDatabase>($"{Root}/Data/GameDatabase.asset");

            // materials
            db.spriteAlpha = Mat("SpriteAlpha", "Starfall/Sprite", 5, 10, 1f);
            db.spriteAdditive = Mat("SpriteAdditive", "Starfall/Sprite", 5, 1, 1.15f);
            db.particleAdditive = Mat("ParticleAdditive", "Starfall/Sprite", 5, 1, 1.2f);
            db.particleAlpha = Mat("ParticleAlpha", "Starfall/Sprite", 5, 10, 1f);
            db.scrollOpaque = Mat("ScrollOpaque", "Starfall/ScrollLayer", 1, 0, 1f);
            db.scrollAdditive = Mat("ScrollAdditive", "Starfall/ScrollLayer", 5, 1, 1f);

            // sprites
            db.boltPlayer = S("bolt_player");
            db.boltSpread = S("bolt_spread");
            db.boltEnemy = S("bolt_enemy");
            db.orbOrange = S("orb_orange");
            db.orbMagenta = S("orb_magenta");
            db.orbViolet = S("orb_violet");
            db.orbGold = S("orb_gold");
            db.beamPlayer = S("beam_player");
            db.beamBoss = S("beam_boss");
            db.boltNeedle = S("bolt_needle");
            db.boltRail = S("bolt_rail");
            db.boltCannon = S("bolt_cannon");
            db.shellHeavy = S("shell_heavy");
            db.boltBroadside = S("bolt_broadside");
            db.flame = S("flame");
            db.shield = S("shield");
            db.glow = P("glow");
            db.soft = P("soft");
            db.ring = P("ring");
            db.line = P("line");
            db.texSoft = PT("soft");
            db.texGlow = PT("glow");
            db.texSpark = PT("spark");
            db.texRing = PT("ring");
            db.texFlare = PT("flare");
            db.texSmoke = PT("smoke");
            db.texShard = PT("shard");
            db.nebulaBase = BG("nebula_base");
            db.nebulaWisps = BG("nebula_wisps");
            db.starsFar = BG("stars_far");
            db.starsMid = BG("stars_mid");
            db.starsNear = BG("stars_near");
            db.planetGas = BGS("planet_gas");
            db.planetMoon = BGS("planet_moon");
            db.uiPanel = UI("panel");
            db.uiButton = UI("button");
            db.uiSolid = UI("solid");
            db.uiFade = UI("fade");
            db.uiPip = UI("pip");
            db.uiBar = UI("bar");
            db.uiScanline = UI("scanline");
            db.lifeIcon = S("player");
            db.bossPhase1 = S("boss_phase1");
            db.bossPhase2 = S("boss_phase2");
            db.asteroidSprites = new[] { S("asteroid_a"), S("asteroid_b") };
            db.city = BGS("colony");
            db.fontRegular = Load<Font>($"{Root}/Fonts/SairaSemiCondensed-Regular.ttf");
            db.fontSemiBold = Load<Font>($"{Root}/Fonts/SairaSemiCondensed-SemiBold.ttf");
            db.fontBold = Load<Font>($"{Root}/Fonts/SairaSemiCondensed-Bold.ttf");
            if (db.fontBold == null) Debug.LogError("[Starfall] Fonts missing");
            db.menuSprites = AssetDatabase.FindAssets("t:Sprite", new[] { Root + "/Art/Menu" })
                .Select(g => Load<Sprite>(AssetDatabase.GUIDToAssetPath(g))).Where(sp => sp != null).ToList();
            db.gridSegment = S("grid_segment");
            db.dome = S("dome");
            db.orbContrast = S("orb_contrast");
            db.missile = S("missile");

            V2[] E(params float[] xy) { var r = new V2[xy.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = new V2(xy[i * 2], xy[i * 2 + 1]); return r; }
            db.ships = new System.Collections.Generic.List<ShipDefinition>
            {
                // fighters
                new ShipDefinition { name = "AEGIS-7", shipClass = ShipClass.Fighter, role = "INTERCEPTOR", sprite = S("player"), description = "Balanced interceptor. The pride of the fleet.",
                    cost = 0, speed = 13f, hull = 3, dashCooldown = 1.1f, hitRadius = 0.28f, weapon = ShipWeapon.TwinPulse, engines = E(0.5f, 0.915f, 0.355f, 0.915f, 0.645f, 0.915f) },
                new ShipDefinition { name = "VALKYRIE", shipClass = ShipClass.Fighter, role = "STRIKE FIGHTER", sprite = S("ship_valkyrie"), description = "Fast and fragile. A storm of needle rounds.",
                    cost = 1500, speed = 15.5f, hull = 2, dashCooldown = 0.75f, hitRadius = 0.25f, weapon = ShipWeapon.Needle, engines = E(0.5f, 0.92f) },
                new ShipDefinition { name = "WRAITH", shipClass = ShipClass.Fighter, role = "STEALTH INTERCEPTOR", sprite = S("ship_wraith"), description = "Phase dash every 0.6 s. The railgun pierces two targets.",
                    cost = 2400, speed = 14f, hull = 3, dashCooldown = 0.6f, hitRadius = 0.27f, weapon = ShipWeapon.Rail, engines = E(0.58f, 0.86f, 0.42f, 0.86f) },
                // freighters
                new ShipDefinition { name = "BASTION", shipClass = ShipClass.Freighter, role = "ARMORED TRANSPORT", sprite = S("ship_bastion"), description = "Heavy armour, starts with a shield. Slow but deadly.",
                    cost = 2800, speed = 11.5f, hull = 4, dashCooldown = 1.3f, fireRate = 0.9f, damage = 1.25f, startShield = true, hitRadius = 0.33f, magnetBonus = 1.3f, powerDuration = 1.2f,
                    weapon = ShipWeapon.TwinPulse, engines = E(0.79f, 0.81f, 0.21f, 0.81f, 0.56f, 0.94f, 0.44f, 0.94f) },
                new ShipDefinition { name = "KODIAK", shipClass = ShipClass.Freighter, role = "CARGO HAULER", sprite = S("ship_kodiak"), description = "Huge cargo bay: bigger pickup radius, power-ups last 40% longer.",
                    cost = 3800, speed = 11f, hull = 5, dashCooldown = 1.4f, hitRadius = 0.34f, magnetBonus = 1.8f, powerDuration = 1.4f, weapon = ShipWeapon.TriCannon, engines = E(0.535f, 0.93f, 0.465f, 0.93f) },
                // battleships
                new ShipDefinition { name = "TITAN", shipClass = ShipClass.Battleship, role = "BATTLESHIP", sprite = S("ship_titan"), visualScale = 1.1f, description = "Heavy shells detonate on impact and damage everything nearby.",
                    cost = 5200, speed = 10f, hull = 5, dashCooldown = 1.6f, hitRadius = 0.38f, weapon = ShipWeapon.HeavyShell, engines = E(0.5f, 0.96f, 0.58f, 0.9f, 0.42f, 0.9f) },
                new ShipDefinition { name = "LEVIATHAN", shipClass = ShipClass.Battleship, role = "DREADNOUGHT", sprite = S("ship_leviathan"), visualScale = 1.12f, description = "Broadside cannons and built-in seeker missiles. The last word.",
                    cost = 7500, speed = 9f, hull = 6, dashCooldown = 1.8f, hitRadius = 0.42f, weapon = ShipWeapon.Broadside, innateMissiles = true, engines = E(0.62f, 0.93f, 0.54f, 0.95f, 0.46f, 0.95f, 0.38f, 0.93f) },
            };

            db.upgrades = new System.Collections.Generic.List<UpgradeDefinition>
            {
                // weapon – change how your shots behave
                Up(UpgradeId.Pierce, UpgradeCategory.Weapon, "PHASE ROUNDS", "PHASENGESCHOSSE", "Shots pierce +1 enemy, but deal 10% less damage.", "Schüsse durchschlagen +1 Gegner, verursachen aber 10% weniger Schaden.", 2, 0.9f, 0, "up_pierce", new Color(0.45f, 0.8f, 1f)),
                Up(UpgradeId.Ricochet, UpgradeCategory.Weapon, "RICOCHET", "QUERSCHLÄGER", "Killing shots bounce to the nearest enemy with 70% damage. +1 bounce per level.", "Tödliche Schüsse prallen mit 70% Schaden zum nächsten Gegner ab. +1 Abpraller pro Stufe.", 2, 0.9f, 1, "up_ricochet", new Color(0.5f, 0.85f, 1f)),
                Up(UpgradeId.ArcEmitter, UpgradeCategory.Weapon, "ARC EMITTER", "LICHTBOGEN-EMITTER", "Every 6th hit releases an arc that jumps to 3 more enemies. +1 jump per level.", "Jeder 6. Treffer löst einen Lichtbogen aus, der auf 3 weitere Gegner überspringt. +1 Sprung pro Stufe.", 2, 0.85f, 1, "up_arc", new Color(0.7f, 0.95f, 1f)),
                Up(UpgradeId.Concussive, UpgradeCategory.Weapon, "CONCUSSIVE ROUNDS", "WUCHTGESCHOSSE", "Ignore armour (+25% against armoured targets) and break shields twice as fast.", "Ignoriert Panzerung (+25% gegen gepanzerte Ziele) und bricht Schilde doppelt so schnell.", 1, 0.8f, 1, "up_concussive", new Color(1f, 0.8f, 0.5f)),
                Up(UpgradeId.Missiles, UpgradeCategory.Weapon, "SEEKER MISSILES", "SUCHRAKETEN", "Automatically launches homing missiles. More missiles per level.", "Feuert automatisch zielsuchende Raketen. Mehr Raketen pro Stufe.", 3, 0.9f, 0, "up_missile", new Color(1f, 0.6f, 0.25f)),
                Up(UpgradeId.Drone, UpgradeCategory.Weapon, "WINGMAN DRONE", "FLÜGELDROHNE", "An orbiting drone fights at your side.", "Eine kreisende Drohne kämpft an deiner Seite.", 2, 0.8f, 2, "up_drone", new Color(0.35f, 1f, 0.9f)),
                Up(UpgradeId.Damage, UpgradeCategory.Weapon, "HEAVY ROUNDS", "SCHWERE MUNITION", "+12% weapon damage.", "+12% Waffenschaden.", 3, 0.6f, 0, "up_damage", new Color(1f, 0.4f, 0.35f)),
                // combat – movement, timing and chains
                Up(UpgradeId.DashNova, UpgradeCategory.Combat, "DASH NOVA", "DASH-NOVA", "Dashing releases a shockwave that erases nearby bullets and damages enemies.", "Dashen löst eine Schockwelle aus, die nahe Geschosse löscht und Gegner trifft.", 2, 0.8f, 0, "up_nova", new Color(0.45f, 0.95f, 1f)),
                Up(UpgradeId.QuickDash, UpgradeCategory.Combat, "AFTERBURNER", "NACHBRENNER", "A perfect dodge refunds your dash and grants 3 s of Plasma Overdrive.", "Ein perfektes Ausweichen lädt den Dash sofort auf und gibt 3 s Plasma-Overdrive.", 1, 0.9f, 0, "up_dash", new Color(0.4f, 0.85f, 1f)),
                Up(UpgradeId.Momentum, UpgradeCategory.Combat, "MOMENTUM", "MOMENTUM", "Every kill adds +3% damage, up to +30%. Lost when you are hit.", "Jeder Abschuss gibt +3% Schaden, bis zu +30%. Geht bei einem Treffer verloren.", 1, 0.9f, 1, "up_momentum", new Color(1f, 0.7f, 0.3f)),
                Up(UpgradeId.ComboKeeper, UpgradeCategory.Combat, "CHAIN AMPLIFIER", "KETTENVERSTÄRKER", "Combo chains last 0.7 s longer.", "Kombo-Ketten halten 0,7 s länger.", 2, 0.8f, 0, "up_combo", new Color(1f, 0.85f, 0.3f)),
                Up(UpgradeId.Executioner, UpgradeCategory.Combat, "EXECUTIONER", "VOLLSTRECKER", "Enemies below 30% health take 80% more damage (bosses +30%).", "Gegner unter 30% Gesundheit erleiden 80% mehr Schaden (Bosse +30%).", 1, 0.85f, 1, "up_execute", new Color(1f, 0.45f, 0.4f)),
                // risk – strong trades with a real downside
                Up(UpgradeId.GlassCannon, UpgradeCategory.Risk, "GLASS CANNON", "GLASKANONE", "+40% damage, but -1 maximum hull.", "+40% Schaden, aber -1 maximale Hülle.", 1, 0.8f, 2, "up_glass", new Color(1f, 0.5f, 0.5f)),
                Up(UpgradeId.Bounty, UpgradeCategory.Risk, "BOUNTY CONTRACT", "KOPFGELDVERTRAG", "Enemies have +25% health and fire 10% more. You earn +50% score and +35% credits.", "Gegner haben +25% Gesundheit und feuern 10% mehr. Du erhältst +50% Punkte und +35% Credits.", 1, 0.8f, 1, "up_bounty", new Color(1f, 0.8f, 0.35f)),
                Up(UpgradeId.LastStand, UpgradeCategory.Risk, "LAST STAND", "LETZTES GEFECHT", "At 1 hull: +50% damage and fire rate.", "Bei 1 Hülle: +50% Schaden und Feuerrate.", 1, 0.8f, 1, "up_laststand", new Color(1f, 0.4f, 0.4f)),
                Up(UpgradeId.Overclock, UpgradeCategory.Risk, "OVERCLOCK", "ÜBERTAKTUNG", "Start every wave with 6 s of Plasma Overdrive, but power-ups last 25% shorter.", "Starte jede Welle mit 6 s Plasma-Overdrive, aber Power-ups halten 25% kürzer.", 1, 0.7f, 2, "pu_overdrive", new Color(1f, 0.6f, 0.2f)),
                // defence – the dome and your hull (city development itself lives in the colony)
                Up(UpgradeId.GridCapacitor, UpgradeCategory.Defence, "SURGE LINK", "SURGE-KOPPLUNG", "The AEGIS surge charges 20% faster and grants you 5 s of Plasma Overdrive.", "Der AEGIS-Surge lädt 20% schneller und gibt dir 5 s Plasma-Overdrive.", 1, 0.9f, 1, "up_grid", new Color(0.35f, 0.95f, 1f)),
                Up(UpgradeId.GridReflect, UpgradeCategory.Defence, "MIRROR LATTICE", "SPIEGELGITTER", "20% chance per level that the dome reflects absorbed shots back at the enemy.", "Pro Stufe 20% Chance, dass die Kuppel absorbierte Schüsse zurückwirft.", 3, 0.7f, 2, "up_mirror", new Color(0.75f, 0.6f, 1f)),
                Up(UpgradeId.Hull, UpgradeCategory.Defence, "ARMOR PLATING", "PANZERPLATTEN", "+1 maximum hull, repaired at once. -6% top speed.", "+1 maximale Hülle, sofort repariert. -6% Höchstgeschwindigkeit.", 2, 0.8f, 0, "up_hull", new Color(1f, 0.4f, 0.6f)),
                // ship-exclusive cards (only offered while flying that hull)
                Ship(0, Up(UpgradeId.TwinLink, UpgradeCategory.Ship, "TWIN LINK", "ZWILLINGSKOPPLUNG", "Both pulse cannons fire every volley, each with 75% damage.", "Beide Pulskanonen feuern jede Salve, jeweils mit 75% Schaden.", 1, 1f, 1, "up_rate", Color.white), db),
                Ship(1, Up(UpgradeId.NeedleStorm, UpgradeCategory.Ship, "NEEDLE STORM", "NADELSTURM", "Every 20th needle releases a fan of 5 needles.", "Jede 20. Nadel löst einen Fächer aus 5 Nadeln aus.", 1, 1f, 1, "up_rate", Color.white), db),
                Ship(2, Up(UpgradeId.PhaseRail, UpgradeCategory.Ship, "PHASE RAIL", "PHASENSCHIENE", "Railgun shots pierce +2 enemies and deal 25% more damage.", "Railgun-Schüsse durchschlagen +2 Gegner und machen 25% mehr Schaden.", 1, 1f, 1, "up_pierce", Color.white), db),
                Ship(3, Up(UpgradeId.BulwarkField, UpgradeCategory.Ship, "BULWARK FIELD", "BOLLWERKFELD", "Every wave starts with a 1-hit shield; shield power-ups absorb +2 hits.", "Jede Welle beginnt mit einem 1-Treffer-Schild; Schild-Power-ups halten +2 Treffer.", 1, 1f, 1, "up_hull", Color.white), db),
                Ship(4, Up(UpgradeId.ScatterShells, UpgradeCategory.Ship, "SCATTER SHELLS", "STREUGRANATEN", "The tri-cannon adds two outward shells (85% damage each).", "Die Tri-Kanone feuert zwei zusätzliche Granaten nach außen (je 85% Schaden).", 1, 1f, 1, "up_damage", Color.white), db),
                Ship(5, Up(UpgradeId.ClusterShells, UpgradeCategory.Ship, "CLUSTER SHELLS", "SPLITTERGRANATEN", "Heavy shells explode 50% wider and burst into 4 shrapnel bolts.", "Schwere Granaten explodieren 50% weiter und zerspringen in 4 Splitter.", 1, 1f, 1, "up_damage", Color.white), db),
                Ship(6, Up(UpgradeId.BroadsideBarrage, UpgradeCategory.Ship, "BROADSIDE BARRAGE", "BREITSEITENSALVE", "Every 3.5 s a 7-gun broadside fires; +1 seeker missile.", "Alle 3,5 s feuert eine 7-Rohr-Breitseite; +1 Suchrakete.", 1, 1f, 1, "up_missile", Color.white), db),
                // second wave – mechanics that change how a run plays, built to combo with each other
                Up(UpgradeId.GravityWell, UpgradeCategory.Weapon, "GRAVITY WELL", "GRAVITATIONSSENKE", "Kills can tear open a well that drags enemy bullets in, then implodes for heavy area damage.", "Abschüsse können eine Senke öffnen, die feindliche Geschosse einsaugt und dann mit hohem Flächenschaden implodiert.", 1, 0.7f, 2, "up_gravity", new Color(0.7f, 0.6f, 1f)),
                Up(UpgradeId.Splitter, UpgradeCategory.Weapon, "SPLITTER", "SPLITTER", "Every hit throws two fragments sideways for 35% damage. +35% per level.", "Jeder Treffer schleudert zwei Splitter seitlich weg (35% Schaden). +35% pro Stufe.", 2, 0.85f, 1, "up_splitter", new Color(0.55f, 0.9f, 1f)),
                Up(UpgradeId.ChainDetonation, UpgradeCategory.Weapon, "CHAIN DETONATION", "KETTENDETONATION", "Destroyed enemies explode for 50% of their maximum hull – packed formations go up in chains.", "Zerstörte Gegner explodieren mit 50% ihrer maximalen Hülle – dichte Formationen gehen in Ketten hoch.", 1, 0.7f, 2, "up_chaindet", new Color(1f, 0.6f, 0.3f)),
                Up(UpgradeId.HeavySlug, UpgradeCategory.Weapon, "HEAVY SLUG", "SCHWERES PROJEKTIL", "Every 5th volley adds a slow slug: 3x damage, pierces 3 enemies. +50% per level.", "Jede 5. Salve feuert ein langsames Projektil: 3-facher Schaden, durchschlägt 3 Gegner. +50% pro Stufe.", 2, 0.9f, 0, "up_slug", new Color(1f, 0.75f, 0.4f)),
                Up(UpgradeId.HeatSeekers, UpgradeCategory.Weapon, "HEAT SEEKERS", "WÄRMESUCHER", "Your primary shots curve gently towards enemies ahead of them.", "Deine Primärschüsse biegen sanft zu Gegnern vor ihnen ab.", 1, 0.9f, 0, "up_seekers", new Color(1f, 0.55f, 0.35f)),
                Up(UpgradeId.CryoRounds, UpgradeCategory.Weapon, "CRYO ROUNDS", "KRYO-GESCHOSSE", "Hits chill enemies for 2 s: they move, aim and fire 40% slower and take 15% more damage.", "Treffer kühlen Gegner 2 s lang: Sie bewegen sich, zielen und feuern 40% langsamer und nehmen 15% mehr Schaden.", 1, 0.8f, 1, "up_cryo", new Color(0.55f, 0.85f, 1f)),
                Up(UpgradeId.OrbitalBlades, UpgradeCategory.Combat, "ORBITAL BLADES", "ORBITALKLINGEN", "Two energy blades circle your ship, cutting enemies and slicing bullets apart. +2 blades per level.", "Zwei Energieklingen kreisen um dein Schiff, schneiden Gegner und zerteilen Geschosse. +2 Klingen pro Stufe.", 2, 0.8f, 1, "up_blades", new Color(0.75f, 0.55f, 1f)),
                Up(UpgradeId.TimeDilation, UpgradeCategory.Combat, "TIME DILATION", "ZEITDEHNUNG", "A perfect dodge slows all enemy bullets to 40% speed for 2.5 s.", "Ein perfektes Ausweichen verlangsamt alle feindlichen Geschosse 2,5 s lang auf 40%.", 1, 0.8f, 1, "up_timedil", new Color(0.6f, 0.9f, 1f)),
                Up(UpgradeId.Vengeance, UpgradeCategory.Combat, "VENGEANCE", "VERGELTUNG", "Losing hull unleashes a blast that erases nearby bullets and deals heavy damage.", "Verlorene Hülle entfesselt eine Explosion, die Geschosse in der Nähe löscht und hohen Schaden verursacht.", 1, 0.8f, 1, "up_vengeance", new Color(1f, 0.4f, 0.4f)),
                Up(UpgradeId.ComboNova, UpgradeCategory.Combat, "COMBO NOVA", "COMBO-NOVA", "Every multiplier step fires a shockwave around your ship – the higher the multiplier, the bigger the blast.", "Jede Multiplikator-Stufe löst eine Schockwelle um dein Schiff aus – je höher der Multiplikator, desto größer.", 1, 0.8f, 1, "up_combonova", new Color(0.9f, 0.75f, 0.4f)),
                Up(UpgradeId.PhantomDash, UpgradeCategory.Combat, "PHANTOM DASH", "PHANTOMSPRUNG", "Dashing leaves a decoy for 2 s that attracts aimed fire, then detonates.", "Ein Dash hinterlässt 2 s lang einen Köder, der gezieltes Feuer anlockt und dann explodiert.", 1, 0.8f, 1, "up_phantom", new Color(0.6f, 0.95f, 1f)),
                Up(UpgradeId.KineticDash, UpgradeCategory.Combat, "KINETIC DASH", "KINETISCHER DASH", "Dash 30% further and ram through enemies for heavy damage.", "Dashe 30% weiter und ramme dich mit hohem Schaden durch Gegner.", 1, 0.9f, 0, "up_kinetic", new Color(0.5f, 0.9f, 1f)),
                Up(UpgradeId.BerserkCore, UpgradeCategory.Risk, "BERSERK CORE", "BERSERKER-KERN", "Up to +60% damage – the more the city burns, the harder you hit.", "Bis zu +60% Schaden – je mehr die Stadt brennt, desto härter triffst du.", 1, 0.7f, 2, "up_berserk", new Color(1f, 0.35f, 0.3f)),
                Up(UpgradeId.DeathWish, UpgradeCategory.Risk, "DEATH WISH", "TODESSEHNSUCHT", "Enemy bullets fly 15% faster. Skimming past them without dashing grants +4% damage (up to +40%) and surge charge.", "Feindliche Geschosse fliegen 15% schneller. Knapp an ihnen vorbeifliegen (ohne Dash) gibt +4% Schaden (bis +40%) und Surge-Ladung.", 1, 0.75f, 1, "up_deathwish", new Color(1f, 0.5f, 0.6f)),
                Up(UpgradeId.BloodPact, UpgradeCategory.Risk, "BLOOD PACT", "BLUTPAKT", "Every wave start costs 8% city integrity – in return +35% damage and +20% fire rate for that wave.", "Jeder Wellenstart kostet 8% Stadtintegrität – dafür +35% Schaden und +20% Feuerrate in dieser Welle.", 1, 0.7f, 2, "up_pact", new Color(0.9f, 0.25f, 0.35f)),
                Up(UpgradeId.OverloadReactor, UpgradeCategory.Risk, "OVERLOAD REACTOR", "ÜBERLASTREAKTOR", "The surge charges 2.5x faster, but every discharge drains 6% city integrity.", "Der Surge lädt 2,5-mal schneller, aber jede Entladung kostet 6% Stadtintegrität.", 1, 0.75f, 1, "up_reactor", new Color(1f, 0.6f, 0.25f)),
                Up(UpgradeId.DomeBatteries, UpgradeCategory.Defence, "DOME BATTERIES", "KUPPELBATTERIEN", "Every 12 bullets the dome absorbs give you 3 s of Plasma Overdrive.", "Alle 12 von der Kuppel absorbierten Geschosse geben dir 3 s Plasma-Overdrive.", 1, 0.8f, 1, "up_battery", new Color(0.45f, 1f, 1f)),
                Up(UpgradeId.SentryPod, UpgradeCategory.Defence, "SENTRY POD", "WACHGESCHÜTZ", "Each wave a turret deploys above the dome and fires for 25 s. +1 turret per level.", "Jede Welle setzt ein Geschütz über der Kuppel ab, das 25 s lang feuert. +1 Geschütz pro Stufe.", 2, 0.8f, 1, "up_sentry", new Color(0.45f, 0.9f, 1f)),
                Up(UpgradeId.PhaseShield, UpgradeCategory.Defence, "PHASE SHIELD", "PHASENSCHILD", "A one-hit shield forms around your ship every 14 s.", "Alle 14 s bildet sich ein Schild um dein Schiff, der einen Treffer abfängt.", 1, 0.8f, 1, "up_phaseshield", new Color(0.6f, 1f, 0.9f)),
                Up(UpgradeId.TractorLink, UpgradeCategory.Defence, "TRACTOR LINK", "TRAKTORVERBINDUNG", "Pull power-ups from across the field; every pickup charges the surge by 15%.", "Ziehe Power-ups über das ganze Feld an; jede Aufnahme lädt den Surge um 15%.", 1, 0.85f, 0, "up_tractor", new Color(0.5f, 1f, 0.8f)),
                Up(UpgradeId.CityRepair, UpgradeCategory.Defence, "EMERGENCY CREWS", "NOTFALLTEAMS", "Repairs 25% city integrity and every dome segment by +1.", "Repariert 25% der Stadt und jedes Kuppelsegment um +1.", 9, 0.6f, 0, "up_city", new Color(0.5f, 1f, 0.6f)),
            };

            db.powerUps = new System.Collections.Generic.List<PowerUpVisual>
            {
                new PowerUpVisual { type = PowerUpType.Spread, icon = S("pu_spread"), color = new Color(0.75f, 0.45f, 1f), label = "SPREAD SHOT" },
                new PowerUpVisual { type = PowerUpType.Laser, icon = S("pu_laser"), color = new Color(0.2f, 0.85f, 1f), label = "LASER BEAM" },
                new PowerUpVisual { type = PowerUpType.Overdrive, icon = S("pu_overdrive"), color = new Color(1f, 0.6f, 0.15f), label = "PLASMA OVERDRIVE" },
                new PowerUpVisual { type = PowerUpType.Shield, icon = S("pu_shield"), color = new Color(0.3f, 1f, 0.7f), label = "ENERGY SHIELD" },
                new PowerUpVisual { type = PowerUpType.Repair, icon = S("pu_repair"), color = new Color(1f, 0.35f, 0.55f), label = "HULL REPAIR" },
                new PowerUpVisual { type = PowerUpType.Nova, icon = S("pu_nova"), color = new Color(1f, 0.95f, 0.45f), label = "NOVA BOMB" },
                new PowerUpVisual { type = PowerUpType.GridCell, icon = S("pu_gridcell"), color = new Color(0.35f, 0.95f, 1f), label = "GRID CELL" },
            };

            // enemies
            db.scout = Enemy("Scout", EnemyKind.Scout, "Scout Drone", S("enemy_scout"), 1.35f, 3, 100, 0.36f,
                new Color(1f, 0.3f, 0.85f), new Color(1f, 0.4f, 0.9f), ExplosionSize.Small, 6.5f, 0.035f, new Vector2(3, 6));
            db.assault = Enemy("Assault", EnemyKind.Assault, "Assault Fighter", S("enemy_assault"), 1.3f, 7, 250, 0.42f,
                new Color(1f, 0.55f, 0.15f), new Color(1f, 0.55f, 0.2f), ExplosionSize.Medium, 9f, 0.06f, new Vector2(3, 6), 0.32f);
            db.destroyer = Enemy("Destroyer", EnemyKind.Destroyer, "Armored Destroyer", S("enemy_destroyer"), 1.3f, 18, 700, 0.6f,
                new Color(0.6f, 0.4f, 1f), new Color(0.7f, 0.45f, 1f), ExplosionSize.Large, 5.5f, 0.2f, new Vector2(5, 8), 0.3f, true);
            db.kamikaze = Enemy("Kamikaze", EnemyKind.Kamikaze, "Kamikaze Drone", S("enemy_kamikaze"), 1.3f, 3, 300, 0.32f,
                new Color(1f, 0.25f, 0.15f), new Color(1f, 0.45f, 0.15f), ExplosionSize.Medium, 0f, 0.05f, new Vector2(3, 6), 0.75f);
            db.elite = Enemy("Elite", EnemyKind.Elite, "Elite Interceptor", S("enemy_elite"), 1.45f, 45, 3000, 0.58f,
                new Color(1f, 0.85f, 0.35f), new Color(1f, 0.8f, 0.35f), ExplosionSize.Large, 8.5f, 1f, new Vector2(1.5f, 2f), 0.45f, true);
            db.asteroid = Enemy("Asteroid", EnemyKind.Asteroid, "Asteroid", S("asteroid_a"), 1.5f, 6, 50, 0.42f,
                new Color(0.45f, 0.3f, 0.2f), new Color(0.9f, 0.6f, 0.4f), ExplosionSize.Small, 0f, 0.03f, new Vector2(9, 9));
            db.drone = Enemy("Drone", EnemyKind.Drone, "Harbinger Drone", S("enemy_scout_b"), 1.1f, 3, 120, 0.32f,
                new Color(0.85f, 0.4f, 1f), new Color(0.9f, 0.45f, 1f), ExplosionSize.Small, 0f, 0.03f, new Vector2(9, 9), 0.5f);

            db.warden = Enemy("Warden", EnemyKind.Warden, "Warden", S("enemy_warden"), 1.15f, 10, 600, 0.5f,
                new Color(1f, 0.45f, 0.85f), new Color(1f, 0.5f, 0.9f), ExplosionSize.Medium, 0f, 0.12f, new Vector2(6, 8), 0.7f);
            db.generator = Enemy("Generator", EnemyKind.Generator, "Shield Generator", S("boss_pod"), 0.95f, 22, 800, 0.55f,
                new Color(1f, 0.4f, 0.9f), new Color(1f, 0.5f, 0.9f), ExplosionSize.Medium, 0f, 0.25f, new Vector2(9, 9));
            db.mine = Enemy("Mine", EnemyKind.Mine, "Brood Mine", S("enemy_mine"), 1f, 2, 60, 0.3f,
                new Color(1f, 0.35f, 0.6f), new Color(1f, 0.4f, 0.7f), ExplosionSize.Small, 0f, 0.02f, new Vector2(9, 9));
            db.bomb = Enemy("Bomb", EnemyKind.Bomb, "Siege Bomb", S("boss_bomb"), 1.05f, 3, 150, 0.36f,
                new Color(1f, 0.55f, 0.2f), new Color(1f, 0.6f, 0.25f), ExplosionSize.Medium, 0f, 0.04f, new Vector2(9, 9));
            db.sac = Enemy("Sac", EnemyKind.Sac, "Brood Sac", S("boss_sac"), 1.0f, 20, 900, 0.5f,
                new Color(0.75f, 1f, 0.45f), new Color(0.75f, 1f, 0.5f), ExplosionSize.Medium, 0f, 0.3f, new Vector2(9, 9));
            // campaign act enemies (Tools/generate_act_enemies.py)
            db.minelayer = Enemy("Minelayer", EnemyKind.Minelayer, "Minelayer", S("enemy_minelayer"), 1.25f, 9, 400, 0.5f,
                new Color(0.3f, 1f, 0.8f), new Color(0.4f, 1f, 0.8f), ExplosionSize.Medium, 6f, 0.08f, new Vector2(5, 8), 0.5f);
            db.sniper = Enemy("Sniper", EnemyKind.Sniper, "Kryth Sniper", S("enemy_sniper"), 1.25f, 6, 450, 0.4f,
                new Color(1f, 0.25f, 0.3f), new Color(1f, 0.4f, 0.4f), ExplosionSize.Small, 19f, 0.07f, new Vector2(4.5f, 7f), 1.1f);
            db.carrier = Enemy("Carrier", EnemyKind.Carrier, "Drone Carrier", S("enemy_carrier"), 1.35f, 26, 900, 0.7f,
                new Color(0.7f, 0.45f, 1f), new Color(0.8f, 0.5f, 1f), ExplosionSize.Large, 0f, 0.2f, new Vector2(6, 9), 0.6f, true);
            db.breaker = Enemy("Breaker", EnemyKind.Breaker, "Dome Breaker", S("enemy_breaker"), 1.2f, 10, 500, 0.45f,
                new Color(1f, 0.6f, 0.2f), new Color(1f, 0.65f, 0.25f), ExplosionSize.Medium, 0f, 0.08f, new Vector2(5, 9), 0.9f, true);
            db.hangarGate = Enemy("HangarGate", EnemyKind.Sac, "Hangar Gate", S("boss_gate"), 1.15f, 28, 1500, 0.55f,
                new Color(1f, 0.45f, 0.85f), new Color(1f, 0.55f, 0.85f), ExplosionSize.Large, 0f, 0.3f, new Vector2(9, 9));
            db.bossMothership = new[] { S("boss_mothership_p1"), S("boss_mothership_p2") };
            // roles, defences and looks (see CombatTuning for how they scale)
            Traits(db.scout, EnemyRole.Light, 0f, 0f, true, S("enemy_scout_vet"), S("enemy_scout_b"), S("enemy_scout_c"));
            Traits(db.kamikaze, EnemyRole.Light, 0f, 0f, false, S("enemy_kamikaze_vet"), S("enemy_kamikaze_b"), S("enemy_kamikaze_c"));
            Traits(db.assault, EnemyRole.Standard, 0f, 0f, false, S("enemy_assault_vet"), S("enemy_assault_b"), S("enemy_assault_c"));
            Traits(db.destroyer, EnemyRole.Armored, 0.35f, 0f, false, S("enemy_destroyer_vet"), S("enemy_destroyer_b"), S("enemy_destroyer_c"));
            Traits(db.warden, EnemyRole.Support, 0.15f, 3f, false, S("enemy_warden_vet"), S("enemy_warden_b"), S("enemy_warden_c"));
            Traits(db.elite, EnemyRole.Elite, 0.2f, 8f, false, null, S("enemy_elite_b"));
            Traits(db.asteroid, EnemyRole.Hazard, 0f, 0f, false, null);
            Traits(db.minelayer, EnemyRole.Standard, 0f, 0f, false, null);
            Traits(db.sniper, EnemyRole.Standard, 0f, 0f, false, null);   // not evasive: a dodging sniper could stall the last seconds of a wave
            Traits(db.carrier, EnemyRole.Armored, 0.3f, 0f, false, null);
            Traits(db.breaker, EnemyRole.Armored, 0.2f, 0f, false, null);
            Traits(db.drone, EnemyRole.Light, 0f, 0f, false, null);
            Traits(db.generator, EnemyRole.BossPart, 0f, 0f, false, null);
            Traits(db.mine, EnemyRole.Hazard, 0f, 0f, false, null);
            Traits(db.bomb, EnemyRole.Hazard, 0f, 0f, false, null);
            Traits(db.sac, EnemyRole.BossPart, 0f, 0f, false, null);
            db.colonySprites = new[]
            {
                S("col_flak"), S("col_pylon"), S("col_bastion"), S("col_coil"), S("col_silo"),
                S("col_dronebay"), S("col_drone"), S("col_launcher"), S("col_trade"), S("col_emitter"),
            };

            // central balance values; the builder resets the asset to the defaults in CombatTuning.cs
            var tuning = Asset<CombatTuning>($"{Root}/Data/CombatTuning.asset");
            var defaults = ScriptableObject.CreateInstance<CombatTuning>();
            EditorUtility.CopySerialized(defaults, tuning);
            Object.DestroyImmediate(defaults);
            EditorUtility.SetDirty(tuning);
            db.tuning = tuning;

            // boss hulls: Harbinger, Matriarch, Executor × MK I/II × phase 1/2
            db.bossSprites = new[]
            {
                S("boss_phase1"), S("boss_phase2"), S("boss_harbinger_t2_p1"), S("boss_harbinger_t2_p2"),
                S("boss_matriarch_t1_p1"), S("boss_matriarch_t1_p2"), S("boss_matriarch_t2_p1"), S("boss_matriarch_t2_p2"),
                S("boss_executor_t1_p1"), S("boss_executor_t1_p2"), S("boss_executor_t2_p1"), S("boss_executor_t2_p2"),
                S("boss_siegebreaker_t1_p1"), S("boss_siegebreaker_t1_p2"), S("boss_siegebreaker_t2_p1"), S("boss_siegebreaker_t2_p2"),
                S("boss_hive_t1_p1"), S("boss_hive_t1_p2"), S("boss_hive_t2_p1"), S("boss_hive_t2_p2"),
            };

            // waves
            var ws = Asset<WaveSet>($"{Root}/Data/WaveSet.asset");
            var sc = db.scout; var a = db.assault; var d = db.destroyer; var k = db.kamikaze; var wd = db.warden;
            ws.waves = new System.Collections.Generic.List<WaveDefinition>
            {
                Wave("FIRST CONTACT", "SCOUT DRONES INBOUND", 1.1f, 0.45f, 0, 0, 0, WaveEvent.None, Row(sc, 8), Row(sc, 8), Row(sc, 8)),
                Wave("THE SWARM", "THEY ARE LEARNING", 1.3f, 0.7f, 0, 0, 0, WaveEvent.None, Row(sc, 9), Row(sc, 9), Row(sc, 9), Row(sc, 9)),
                Wave("ASSAULT GROUP", "NEW THREAT : ASSAULT FIGHTERS", 1.3f, 0.85f, 0, 7f, 0, WaveEvent.None, Row(a, 7), Row(sc, 9), Row(sc, 9)),
                Wave("DIVE BOMBERS", "NEW THREAT : KAMIKAZE DRONES", 1.45f, 0.95f, 3.6f, 8f, 0, WaveEvent.None, Row(k, 8), Row(a, 7), Row(sc, 9), Row(sc, 9)),
                new WaveDefinition { title = "HARBINGER", subtitle = "", boss = true, bossLevel = 1 },
                Wave("IRON WALL", "NEW THREAT : ARMORED DESTROYERS", 1.4f, 1.0f, 4f, 6f, 0, WaveEvent.None, Row(d, 5, 1.75f), Row(a, 8), Row(sc, 9)),
                Wave("METEOR STORM", "HOLD THE LINE", 1.5f, 1.05f, 3.2f, 0, 0, WaveEvent.MeteorShower, Row(k, 8), Row(sc, 9), Row(sc, 9), Row(a, 8)),
                Wave("SHIELD BEARERS", "NEW THREAT : WARDENS", 1.6f, 1.15f, 3f, 5f, 1, WaveEvent.None, Row(wd, 3, 2.6f), Row(a, 8), Row(k, 8), Row(sc, 9)),
                Wave("ELITE HUNT", "THEIR BEST PILOTS", 1.7f, 1.25f, 2.6f, 4.5f, 2, WaveEvent.None, Row(d, 5, 1.75f), Row(wd, 2, 3.2f), Row(a, 8), Row(k, 8), Row(sc, 9)),
                new WaveDefinition { title = "MATRIARCH", subtitle = "", boss = true, bossLevel = 2 },
            };
            EditorUtility.SetDirty(ws);
            db.waveSet = ws;

            // audio
            db.sfx = new System.Collections.Generic.List<SfxEntry>();
            foreach (SfxId id in System.Enum.GetValues(typeof(SfxId)))
            {
                string file = Regex.Replace(id.ToString(), "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
                if (id == SfxId.PowerUp) file = "powerup";
                var clip = Load<AudioClip>($"{Root}/Audio/SFX/{file}.wav");
                if (clip == null) Debug.LogWarning("[Starfall] Missing sound " + file);
                db.sfx.Add(new SfxEntry { id = id, clip = clip, volume = SfxVolume(id), pitchJitter = id.ToString().StartsWith("Ui") ? 0f : 0.05f, minInterval = SfxInterval(id) });
            }
            db.musicMenu = Load<AudioClip>($"{Root}/Audio/Music/music_menu.wav");
            db.musicCombat = Load<AudioClip>($"{Root}/Audio/Music/music_combat.wav");
            db.musicBoss = Load<AudioClip>($"{Root}/Audio/Music/music_boss.wav");
            db.musicEnding = Load<AudioClip>($"{Root}/Audio/Music/music_ending.wav");
            StarfallCinematicBuilder.Build(db);

            // prefabs
            db.projectilePrefab = BuildProjectilePrefab(db);
            db.enemyPrefab = BuildEnemyPrefab(db);
            db.powerUpPrefab = BuildPowerUpPrefab(db);
            db.playerPrefab = BuildPlayerPrefab(db);
            db.bossPrefab = BuildBossPrefab(db);

            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            return db;
        }

        static float SfxVolume(SfxId id)
        {
            switch (id)
            {
                case SfxId.ShootPulse: return 0.5f;
                case SfxId.ShootSpread: return 0.55f;
                case SfxId.LaserLoop: return 0.45f;
                case SfxId.HitEnemy: return 0.6f;
                case SfxId.HitArmor: return 0.6f;
                case SfxId.EnemyShoot: return 0.55f;
                case SfxId.UiMove: return 0.6f;
                case SfxId.Combo: return 0.6f;
                case SfxId.ExplodeBoss: return 1.1f;
                case SfxId.BossWarning: return 0.9f;
                default: return 0.85f;
            }
        }

        static float SfxInterval(SfxId id)
        {
            switch (id)
            {
                case SfxId.ShootPulse: return 0.045f;
                case SfxId.HitEnemy: return 0.035f;
                case SfxId.HitArmor: return 0.06f;
                case SfxId.EnemyShoot: return 0.05f;
                case SfxId.ExplodeSmall: return 0.04f;
                case SfxId.ExplodeMedium: return 0.05f;
                default: return 0.02f;
            }
        }

        // ------------------------------------------------------------------ prefabs
        static SpriteRenderer SR(Transform parent, string name, Sprite s, Material m, int order, Vector3 pos, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sharedMaterial = m;
            sr.sortingOrder = order;
            return sr;
        }

        static T SavePrefab<T>(GameObject go, string name) where T : Component
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return Load<GameObject>(path).GetComponent<T>();
        }

        static Projectile BuildProjectilePrefab(GameDatabase db)
        {
            var go = new GameObject("Projectile");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = db.boltPlayer;
            sr.sharedMaterial = db.spriteAdditive;
            sr.sortingOrder = CombatSystem.SortPlayerShots;
            var p = go.AddComponent<Projectile>();
            p.sr = sr;
            return SavePrefab<Projectile>(go, "Projectile");
        }

        static Enemy BuildEnemyPrefab(GameDatabase db)
        {
            var go = new GameObject("Enemy");
            var e = go.AddComponent<Enemy>();
            e.glow = SR(go.transform, "Glow", db.glow, db.spriteAdditive, -1, Vector3.zero, 2.2f);
            e.body = SR(go.transform, "Body", db.scout.sprite, db.spriteAlpha, 0, Vector3.zero);
            return SavePrefab<Enemy>(go, "Enemy");
        }

        static PowerUp BuildPowerUpPrefab(GameDatabase db)
        {
            var go = new GameObject("PowerUp");
            var p = go.AddComponent<PowerUp>();
            p.glow = SR(go.transform, "Glow", db.glow, db.spriteAdditive, 4, Vector3.zero, 1.7f);
            p.icon = SR(go.transform, "Icon", db.powerUps[0].icon, db.spriteAlpha, 5, Vector3.zero, 1f);
            return SavePrefab<PowerUp>(go, "PowerUp");
        }

        static PlayerShip BuildPlayerPrefab(GameDatabase db)
        {
            var go = new GameObject("PlayerShip");
            var ship = go.AddComponent<PlayerShip>();
            var weapons = go.GetComponent<PlayerWeapons>();
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            ship.visualRoot = visual;
            ship.flames = new[]
            {
                SR(visual, "FlameMain", db.flame, db.spriteAdditive, 9, new Vector3(0f, -0.66f, 0f), 1f),
                SR(visual, "FlameL", db.flame, db.spriteAdditive, 9, new Vector3(-0.232f, -0.66f, 0f), 0.7f),
                SR(visual, "FlameR", db.flame, db.spriteAdditive, 9, new Vector3(0.232f, -0.66f, 0f), 0.7f),
            };
            ship.engineGlow = SR(visual, "EngineGlow", db.glow, db.spriteAdditive, 8, new Vector3(0f, -0.7f, 0f), 1.1f);
            ship.body = SR(visual, "Body", S("player"), db.spriteAlpha, 10, Vector3.zero);
            ship.shieldBubble = SR(go.transform, "Shield", db.shield, db.spriteAdditive, 11, Vector3.zero, 1.55f);
            ship.shieldBubble.enabled = false;
            weapons.beam = SR(go.transform, "Beam", db.beamPlayer, db.spriteAdditive, 14, Vector3.zero);
            weapons.beam.enabled = false;
            weapons.beamMuzzle = SR(go.transform, "BeamMuzzle", db.glow, db.spriteAdditive, 16, Vector3.zero, 1.3f);
            weapons.beamMuzzle.color = new Color(0.5f, 0.9f, 1f, 0.9f);
            weapons.beamMuzzle.enabled = false;
            return SavePrefab<PlayerShip>(go, "PlayerShip");
        }

        static Boss BuildBossPrefab(GameDatabase db)
        {
            var go = new GameObject("Boss");
            var b = go.AddComponent<Boss>();
            b.hull = SR(go.transform, "Hull", db.bossPhase1, db.spriteAlpha, -5, Vector3.zero);
            b.coreGlow = SR(go.transform, "CoreGlow", db.glow, db.spriteAdditive, -4, new Vector3(0f, 0.22f, 0f), 1f);
            b.muzzleGlow = SR(go.transform, "MuzzleGlow", db.glow, db.spriteAdditive, -3, new Vector3(0f, -1.6f, 0f), 1f);
            b.turretGlows = new[]
            {
                SR(go.transform, "TurretGlowL", db.glow, db.spriteAdditive, -3, new Vector3(-2.14f, -1.05f, 0f), 1f),
                SR(go.transform, "TurretGlowR", db.glow, db.spriteAdditive, -3, new Vector3(2.14f, -1.05f, 0f), 1f),
            };
            b.beams = new[]
            {
                SR(go.transform, "BeamL", db.beamBoss, db.spriteAdditive, 19, Vector3.zero),
                SR(go.transform, "BeamR", db.beamBoss, db.spriteAdditive, 19, Vector3.zero),
            };
            foreach (var beam in b.beams) beam.enabled = false;
            return SavePrefab<Boss>(go, "Boss");
        }

        // ------------------------------------------------------------------ scene
        static void BuildScene(GameDatabase db)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // opening a new scene can unload the in-memory asset object, so reload it by path
            db = Load<GameDatabase>($"{Root}/Data/GameDatabase.asset");

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.allowHDR = true;
            camGo.AddComponent<AudioListener>();
            var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var volGo = new GameObject("Global Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = BuildVolumeProfile();

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            var so = new SerializedObject(gm);
            so.FindProperty("database").objectReferenceValue = db;
            so.FindProperty("mainCamera").objectReferenceValue = cam;
            so.FindProperty("postVolume").objectReferenceValue = vol;
            so.ApplyModifiedPropertiesWithoutUndo();
            if (db == null) Debug.LogError("[Starfall] GameDatabase missing - scene reference not set");

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            if (AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.DeleteAsset("Assets/Scenes");
        }

        static VolumeProfile BuildVolumeProfile()
        {
            string path = $"{Root}/Data/PostProcessProfile.asset";
            if (Load<VolumeProfile>(path) != null) AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.55f);
            bloom.highQualityFiltering.Override(true);

            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.26f);
            vig.smoothness.Override(0.45f);
            vig.color.Override(Color.black);

            var ca = profile.Add<ChromaticAberration>(true);
            ca.intensity.Override(0f);

            var colors = profile.Add<ColorAdjustments>(true);
            colors.saturation.Override(-6f);
            colors.contrast.Override(10f);

            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);

            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.Override(0.04f);

            foreach (var c in profile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // ------------------------------------------------------------------ player settings
        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Starfall Team";
            PlayerSettings.productName = "Starfall - Last Defense";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            try
            {
                // Unity's own "Made with Unity" splash opens the boot sequence; the game's intro follows
                PlayerSettings.SplashScreen.show = true;
                PlayerSettings.SplashScreen.showUnityLogo = true;
                PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
                PlayerSettings.SplashScreen.backgroundColor = new Color(0.012f, 0.018f, 0.035f, 1f);
                PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
                PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
                PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[0];
                PlayerSettings.SplashScreen.overlayOpacity = 0f;
            }
            catch (System.Exception e) { Debug.LogWarning(e.Message); }
            var icon = Load<Texture2D>($"{Root}/Art/Sprites/player.png");
            if (icon != null)
            {
                try { PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); }
                catch (System.Exception e) { Debug.LogWarning("[Starfall] Icon: " + e.Message); }
            }
        }
    }
}

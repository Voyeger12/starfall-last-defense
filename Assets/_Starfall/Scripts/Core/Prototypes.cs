using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum ProtoId
    {
        SecondChance, SalvageContract, BlackBox, LuckyCharm, EscortWing, PredatorAI, BountyBoard, OverchargedSurge,
        PhoenixProtocol, ChronoCore, MagneticHull, WarProfiteer, MysteryCrate, WeaponKit, Scavenger, Minefield,
        OrbitalStrike, ComboBank, Heirloom, NaniteHull
    }

    public class ProtoDef
    {
        public ProtoId id;
        public int rarity;
        public string icon, nameEn, nameDe, descEn, descDe;
        public string Name => Loc.Current == Language.German ? nameDe : nameEn;
        public string Description => Loc.Current == Language.German ? descDe : descEn;
        public int Price => Prototypes.PriceFor(rarity);
    }

    /// <summary>
    /// Prototypes – experimental one-run modules bought in the Fleet Ops market before a run.
    /// The hangar perks (Versorgung) are the permanent backbone; prototypes are the roguelite spice:
    /// four rotating offers, one reservable slot, a credit reroll, and everything bought is consumed by the next run.
    /// </summary>
    public static class Prototypes
    {
        public const int Offers = 4;
        public const int Slots = 3;

        static readonly bool[] active = new bool[System.Enum.GetValues(typeof(ProtoId)).Length];
        public static bool AnyActive { get; private set; }

        public static readonly ProtoDef[] All =
        {
            D(ProtoId.SecondChance, 1, "proto_beacon", "Second Chance", "Zweite Chance",
                "The first time the city would fall, emergency crews restore it to 30%.",
                "Fällt die Stadt zum ersten Mal, stellen Notfallteams sie auf 30% wieder her."),
            D(ProtoId.SalvageContract, 1, "proto_contract", "Salvage Contract", "Bergungsvertrag",
                "Every card offer shows a fourth card.",
                "Jedes Kartenangebot zeigt eine vierte Karte."),
            D(ProtoId.BlackBox, 0, "proto_blackbox", "Black Box", "Black Box",
                "Start the run with a random rare or epic card.",
                "Starte den Run mit einer zufälligen seltenen oder epischen Karte."),
            D(ProtoId.LuckyCharm, 0, "proto_lucky", "Lucky Charm", "Glücksbringer",
                "Rare and epic cards show up far more often.",
                "Seltene und epische Karten erscheinen deutlich häufiger."),
            D(ProtoId.EscortWing, 0, "proto_escort", "Escort Wing", "Eskortflügel",
                "Launch with a combat drone already flying with you.",
                "Starte mit einer Kampfdrohne an deiner Seite."),
            D(ProtoId.PredatorAI, 2, "proto_predator", "Predator AI", "Jäger-KI",
                "One more elite per wave. Every elite you kill grants an extra card choice after the wave.",
                "Ein Elite mehr pro Welle. Jeder getötete Elite bringt nach der Welle eine zusätzliche Kartenwahl."),
            D(ProtoId.BountyBoard, 0, "proto_bounty", "Bounty Board", "Kopfgeldtafel",
                "One enemy per wave is marked. Killing it pays +120 credits.",
                "Ein Gegner pro Welle ist markiert. Sein Abschuss bringt +120 Credits."),
            D(ProtoId.OverchargedSurge, 1, "proto_overcharge", "Overcharged Surge", "Überladener Surge",
                "Every wave starts with the surge at least half charged; it charges 15% faster.",
                "Jede Welle startet mit mindestens halb geladenem Surge, er lädt 15% schneller."),
            D(ProtoId.PhoenixProtocol, 2, "proto_phoenix", "Phoenix Protocol", "Phönix-Protokoll",
                "Once per run, losing your last ship revives you in a firestorm that clears the screen.",
                "Einmal pro Run belebt dich der Verlust deines letzten Schiffs in einem Feuersturm wieder, der den Bildschirm leert."),
            D(ProtoId.ChronoCore, 1, "proto_chrono", "Chrono Core", "Chrono-Kern",
                "Bosses entering a new phase trigger 4 s of bullet time.",
                "Wechselt ein Boss die Phase, laufen feindliche Geschosse 4 s in Zeitlupe."),
            D(ProtoId.MagneticHull, 0, "proto_magnet", "Magnetic Hull", "Magnetrumpf",
                "Power-ups are pulled in from far away and last 30% longer.",
                "Power-ups werden von weit her angezogen und halten 30% länger."),
            D(ProtoId.WarProfiteer, 1, "proto_profiteer", "War Profiteer", "Kriegsgewinnler",
                "+50% credits from this run, but enemies have 10% more hull.",
                "+50% Credits aus diesem Run, aber Gegner haben 10% mehr Hülle."),
            D(ProtoId.MysteryCrate, 1, "proto_crate", "Mystery Crate", "Mysteriöse Kiste",
                "Every defeated boss drops a free random card.",
                "Jeder besiegte Boss lässt eine zufällige Gratiskarte fallen."),
            D(ProtoId.WeaponKit, 0, "proto_weaponkit", "Weapon Kit", "Waffenkit",
                "Every wave starts with a random weapon power-up.",
                "Jede Welle startet mit einem zufälligen Waffen-Power-up."),
            D(ProtoId.Scavenger, 0, "proto_scavenger", "Scavenger", "Plünderer",
                "Stray asteroids drift through every wave and drop power-ups half the time.",
                "In jeder Welle treiben Asteroiden durchs Feld und lassen in der Hälfte der Fälle Power-ups fallen."),
            D(ProtoId.Minefield, 1, "proto_minefield", "Dome Minefield", "Kuppel-Minenfeld",
                "Three proximity mines hover above the dome every wave.",
                "Drei Annäherungsminen schweben jede Welle über der Kuppel."),
            D(ProtoId.OrbitalStrike, 2, "proto_orbital", "Orbital Strike", "Orbitalschlag",
                "Every 24 s a satellite lance hits the densest enemy column.",
                "Alle 24 s trifft eine Satellitenlanze die dichteste Gegnerspalte."),
            D(ProtoId.ComboBank, 1, "proto_combobank", "Combo Bank", "Combo-Bank",
                "Taking a hit only drops your multiplier by two steps instead of resetting it.",
                "Ein Treffer senkt den Multiplikator nur um zwei Stufen, statt ihn zurückzusetzen."),
            D(ProtoId.Heirloom, 2, "proto_heirloom", "Heirloom", "Erbstück",
                "Your first card offer contains only epic cards.",
                "Dein erstes Kartenangebot enthält nur epische Karten."),
            D(ProtoId.NaniteHull, 1, "proto_nanite", "Nanite Hull", "Naniten-Rumpf",
                "Every third wave repairs one hull point; at full hull it adds plating instead (max +2).",
                "Jede dritte Welle repariert einen Hüllenpunkt; bei voller Hülle gibt es Panzerung (max. +2)."),
        };

        static ProtoDef D(ProtoId id, int rarity, string icon, string en, string de, string descEn, string descDe)
            => new ProtoDef { id = id, rarity = rarity, icon = icon, nameEn = en, nameDe = de, descEn = descEn, descDe = descDe };

        public static ProtoDef Get(ProtoId id) => All[(int)id];

        public static int PriceFor(int rarity) => rarity == 0 ? 300 : rarity == 1 ? 550 : 850;
        public static int RerollCost => 60 + 40 * SaveSystem.Meta.marketRerolls;

        /// <summary>True while a run with this prototype is in progress.</summary>
        public static bool Equipped(ProtoId id) => active[(int)id];

        // ------------------------------------------------------------------ run
        /// <summary>Moves the bought modules into the run (they are consumed) and rotates the market.</summary>
        public static void BeginRun()
        {
            for (int i = 0; i < active.Length; i++) active[i] = false;
            AnyActive = false;
            var m = SaveSystem.Meta;
            if (DailyChallenge.Active)
            {
                // the daily stays comparable: own loadout is kept for the next normal run; a Prototype Trial installs the day's modules
                foreach (var id in DailyChallenge.TrialPrototypes) { active[(int)id] = true; AnyActive = true; }
                return;
            }
            Validate();
            foreach (int id in m.protoLoadout)
            {
                if (id < 0 || id >= active.Length) continue;
                active[id] = true;
                AnyActive = true;
            }
            m.protoLoadout.Clear();
            Rotate();
            SaveSystem.SaveMeta();
        }

        public static void EndRun()
        {
            for (int i = 0; i < active.Length; i++) active[i] = false;
            AnyActive = false;
        }

        public static IEnumerable<ProtoId> ActiveList()
        {
            for (int i = 0; i < active.Length; i++) if (active[i]) yield return (ProtoId)i;
        }

        // ------------------------------------------------------------------ market
        public static void Validate()
        {
            var m = SaveSystem.Meta;
            if (m.protoLoadout == null) m.protoLoadout = new List<int>();
            m.protoLoadout.RemoveAll(x => x < 0 || x >= All.Length);
            if (m.marketStock == null || m.marketStock.Length != Offers)
            {
                m.marketStock = new int[Offers];
                for (int i = 0; i < Offers; i++) m.marketStock[i] = -1;
                m.marketLocked = -1;
                FillEmpty(true);
            }
            if (m.marketLocked < -1 || m.marketLocked >= Offers) m.marketLocked = -1;
        }

        /// <summary>New offers for every slot except the reserved one (after a run, or a paid reroll).</summary>
        static void Rotate()
        {
            var m = SaveSystem.Meta;
            for (int i = 0; i < Offers; i++) if (i != m.marketLocked || m.marketStock[i] < 0) m.marketStock[i] = -1;
            if (m.marketLocked >= 0 && m.marketStock[m.marketLocked] < 0) m.marketLocked = -1;
            m.marketRerolls = 0;
            FillEmpty(true);
        }

        /// <summary>Fills empty slots with distinct prototypes that are neither offered nor already bought.</summary>
        static void FillEmpty(bool all)
        {
            var m = SaveSystem.Meta;
            var pool = new List<int>();
            for (int i = 0; i < All.Length; i++)
            {
                if (m.protoLoadout.Contains(i)) continue;
                bool shown = false;
                for (int k = 0; k < Offers; k++) if (m.marketStock[k] == i) shown = true;
                if (!shown) pool.Add(i);
            }
            for (int k = 0; k < Offers; k++)
            {
                if (m.marketStock[k] >= 0 || pool.Count == 0) continue;
                // weighted by rarity: epic modules are the exciting, rarer finds
                float total = 0f;
                foreach (int p in pool) total += RarityWeight(All[p].rarity);
                float r = Random.value * total;
                int pick = pool[pool.Count - 1];
                foreach (int p in pool)
                {
                    r -= RarityWeight(All[p].rarity);
                    if (r <= 0f) { pick = p; break; }
                }
                m.marketStock[k] = pick;
                pool.Remove(pick);
            }
        }

        static float RarityWeight(int r) => r == 0 ? 1f : r == 1 ? 0.75f : 0.45f;

        public static ProtoDef Offer(int slot)
        {
            var m = SaveSystem.Meta;
            return slot >= 0 && slot < Offers && m.marketStock[slot] >= 0 ? All[m.marketStock[slot]] : null;
        }

        public static bool LoadoutFull => SaveSystem.Meta.protoLoadout.Count >= Slots;

        public static bool CanBuy(int slot)
        {
            var o = Offer(slot);
            return o != null && !LoadoutFull && SaveSystem.Meta.credits >= o.Price;
        }

        public static bool Buy(int slot)
        {
            if (!CanBuy(slot)) return false;
            var m = SaveSystem.Meta;
            var o = Offer(slot);
            m.credits -= o.Price;
            m.protoLoadout.Add((int)o.id);
            m.marketStock[slot] = -1;           // sold out until the next rotation
            if (m.marketLocked == slot) m.marketLocked = -1;
            SaveSystem.SaveMeta();
            return true;
        }

        /// <summary>Returns a bought module before the run for a full refund; it goes back on the shelf if there is room.</summary>
        public static void Refund(int loadoutIndex)
        {
            var m = SaveSystem.Meta;
            if (loadoutIndex < 0 || loadoutIndex >= m.protoLoadout.Count) return;
            int id = m.protoLoadout[loadoutIndex];
            m.protoLoadout.RemoveAt(loadoutIndex);
            m.credits += All[id].Price;
            for (int k = 0; k < Offers; k++)
                if (m.marketStock[k] < 0) { m.marketStock[k] = id; break; }
            SaveSystem.SaveMeta();
        }

        public static void ToggleLock(int slot)
        {
            var m = SaveSystem.Meta;
            if (Offer(slot) == null) return;
            m.marketLocked = m.marketLocked == slot ? -1 : slot;
            SaveSystem.SaveMeta();
        }

        public static bool Reroll()
        {
            var m = SaveSystem.Meta;
            int cost = RerollCost;
            if (m.credits < cost) return false;
            m.credits -= cost;
            int rerolls = m.marketRerolls + 1;
            for (int i = 0; i < Offers; i++) if (i != m.marketLocked) m.marketStock[i] = -1;
            FillEmpty(true);
            m.marketRerolls = rerolls;
            SaveSystem.SaveMeta();
            return true;
        }

        // ------------------------------------------------------------------ modifiers
        public static float CreditMult => Equipped(ProtoId.WarProfiteer) ? 1.5f : 1f;
        public static float EnemyHpMult => Equipped(ProtoId.WarProfiteer) ? 1.1f : 1f;
        public static float MagnetMult => Equipped(ProtoId.MagneticHull) ? 2.5f : 1f;
        public static float PowerDurationMult => Equipped(ProtoId.MagneticHull) ? 1.3f : 1f;
        public static float SurgeChargeMult => Equipped(ProtoId.OverchargedSurge) ? 1.15f : 1f;
        public static int CardChoices => Equipped(ProtoId.SalvageContract) ? 4 : 3;
    }
}

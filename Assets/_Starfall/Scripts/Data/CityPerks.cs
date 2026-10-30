using UnityEngine;

namespace Starfall
{
    public enum CityBranch { Bulwark, Arsenal, Logistics }

    public enum CityPerkId
    {
        DomePlating, RapidRecharge, Phalanx, Flak, SurgeAmp, Retaliation, RepairDrones, SupplyDrop, TradePost,
        // second tree layer: a second base and advanced perk per branch plus a capstone
        HardenedShell, QuickReform, AegisBastion, PointDefense, Overcharge, OrbitalLance, SalvageCrews, FieldHospital, WingSupport,
    }

    public struct CityPerkDef
    {
        public CityPerkId id;
        public CityBranch branch;
        public int tier;          // 0 base, 1 advanced, 2 keystone, 3 capstone
        public int slot;          // left (0) or right (1) for the two-wide base and advanced tiers
        public int maxRank;
        public string name, description, effect, icon;
    }

    /// <summary>
    /// The colony perk tree: three specialisations, each with two base perks → two advanced perks → a keystone →
    /// a capstone. The colony levels up after every boss and supply run and earns perk points for the depot.
    /// Costs rise with the tier and with every rank already bought, so a run (or a campaign) builds a
    /// specialisation instead of maxing the whole tree.
    /// </summary>
    public static class CityPerks
    {
        public const int PointsPerLevel = 2;
        public const int KeystoneRequirement = 3;   // ranks bought in a branch before its keystone opens
        static readonly int[] TierCost = { 1, 2, 3, 4 };

        /// <summary>Price of the next rank: tier cost plus one per rank already owned.</summary>
        public static int Cost(CityPerkDef d, int ownedRank) => TierCost[Mathf.Clamp(d.tier, 0, TierCost.Length - 1)] + ownedRank;

        public static readonly CityPerkDef[] All =
        {
            new CityPerkDef { id = CityPerkId.DomePlating, branch = CityBranch.Bulwark, tier = 0, maxRank = 3, icon = "cp_dome",
                name = "DOME PLATING", effect = "SHIELD PER SEGMENT", description = "+1 shield per dome segment, applied immediately." },
            new CityPerkDef { id = CityPerkId.RapidRecharge, branch = CityBranch.Bulwark, tier = 1, maxRank = 2, icon = "cp_recharge",
                name = "RAPID RECHARGE", effect = "RECHARGE SPEED", description = "Dome segments recharge 40% faster per rank." },
            new CityPerkDef { id = CityPerkId.Phalanx, branch = CityBranch.Bulwark, tier = 2, maxRank = 1, icon = "cp_phalanx",
                name = "PHALANX", effect = "CITY DAMAGE", description = "Keystone: the city takes 30% less damage from every source." },

            new CityPerkDef { id = CityPerkId.Flak, branch = CityBranch.Arsenal, tier = 0, maxRank = 3, icon = "cp_flak",
                name = "FLAK BATTERIES", effect = "FLAK TURRETS", description = "Turrets in the colony fire at the closest enemies. More turrets per rank." },
            new CityPerkDef { id = CityPerkId.SurgeAmp, branch = CityBranch.Arsenal, tier = 1, maxRank = 2, icon = "cp_surge",
                name = "SURGE AMPLIFIER", effect = "SURGE DAMAGE", description = "AEGIS surge lances deal 50% more damage and are 25% wider per rank." },
            new CityPerkDef { id = CityPerkId.Retaliation, branch = CityBranch.Arsenal, tier = 2, maxRank = 1, icon = "cp_retaliation",
                name = "RETALIATION", effect = "SURGE MISSILES", description = "Keystone: every AEGIS surge also launches a volley of 12 seeker missiles." },

            new CityPerkDef { id = CityPerkId.RepairDrones, branch = CityBranch.Logistics, tier = 0, maxRank = 3, icon = "cp_drones",
                name = "REPAIR DRONES", effect = "CITY REPAIR / MIN", description = "Drones steadily repair the city during combat." },
            new CityPerkDef { id = CityPerkId.SupplyDrop, branch = CityBranch.Logistics, tier = 1, maxRank = 2, icon = "cp_supply",
                name = "SUPPLY DROP", effect = "POWER-UPS PER WAVE", description = "The colony launches power-ups to you at the start of every wave." },
            new CityPerkDef { id = CityPerkId.TradePost, branch = CityBranch.Logistics, tier = 2, maxRank = 1, icon = "cp_trade",
                name = "TRADE POST", effect = "CREDITS THIS RUN", description = "Keystone: +30% credits earned in this run." },

            new CityPerkDef { id = CityPerkId.HardenedShell, branch = CityBranch.Bulwark, tier = 0, slot = 1, maxRank = 2, icon = "cp_shell",
                name = "HARDENED SHELL", effect = "CITY INTEGRITY", description = "+25 maximum city integrity per rank, applied immediately." },
            new CityPerkDef { id = CityPerkId.QuickReform, branch = CityBranch.Bulwark, tier = 1, slot = 1, maxRank = 2, icon = "cp_reform",
                name = "QUICK REFORM", effect = "BROKEN SECTION REFORM", description = "Shattered dome sections re-form 60% faster per rank." },
            new CityPerkDef { id = CityPerkId.AegisBastion, branch = CityBranch.Bulwark, tier = 3, maxRank = 1, icon = "cp_bastion",
                name = "AEGIS BASTION", effect = "LAST STAND", description = "Capstone: once per run, when the city would fall it holds at 40% and the whole dome recharges." },
            new CityPerkDef { id = CityPerkId.PointDefense, branch = CityBranch.Arsenal, tier = 0, slot = 1, maxRank = 2, icon = "cp_pointdef",
                name = "POINT DEFENCE", effect = "SHOTS BURNED", description = "Lasers in the dome burn an enemy shot about to hit it – every 3 s, faster per rank." },
            new CityPerkDef { id = CityPerkId.Overcharge, branch = CityBranch.Arsenal, tier = 1, slot = 1, maxRank = 2, icon = "cp_overcharge",
                name = "OVERCHARGE", effect = "SURGE CHARGE", description = "The AEGIS surge charges 25% faster per rank." },
            new CityPerkDef { id = CityPerkId.OrbitalLance, branch = CityBranch.Arsenal, tier = 3, maxRank = 1, icon = "cp_lance",
                name = "ORBITAL LANCE", effect = "STRIKE EVERY", description = "Capstone: every 16 s a lance from orbit hits an enemy for heavy damage." },
            new CityPerkDef { id = CityPerkId.SalvageCrews, branch = CityBranch.Logistics, tier = 0, slot = 1, maxRank = 2, icon = "cp_salvage",
                name = "SALVAGE CREWS", effect = "POWER-UP DROPS", description = "+20% power-up drop chance per rank." },
            new CityPerkDef { id = CityPerkId.FieldHospital, branch = CityBranch.Logistics, tier = 1, slot = 1, maxRank = 2, icon = "cp_hospital",
                name = "FIELD HOSPITAL", effect = "HULL REPAIR", description = "Your ship regains a hull point after every second wave – after every wave at rank 2." },
            new CityPerkDef { id = CityPerkId.WingSupport, branch = CityBranch.Logistics, tier = 3, maxRank = 1, icon = "cp_wing",
                name = "WING SUPPORT", effect = "ESCORT DRONES", description = "Capstone: two escort drones join your ship for the rest of the run." },
        };

        public static CityPerkDef Get(CityPerkId id) => All[(int)id];

        public static string BranchName(CityBranch b) => b == CityBranch.Bulwark ? "BULWARK" : b == CityBranch.Arsenal ? "ARSENAL" : "LOGISTICS";
        public static string BranchTagline(CityBranch b) => b == CityBranch.Bulwark ? "DEFENCE" : b == CityBranch.Arsenal ? "COUNTERSTRIKE" : "SUPPORT";
        public static string BranchIcon(CityBranch b) => b == CityBranch.Bulwark ? "cp_phalanx" : b == CityBranch.Arsenal ? "cp_flak" : "cp_supply";

        public static Color BranchColor(CityBranch b) => b == CityBranch.Bulwark ? Theme.Accent : b == CityBranch.Arsenal ? Theme.Accent2 : Theme.Success;
    }
}

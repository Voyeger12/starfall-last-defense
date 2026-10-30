namespace Starfall
{
    public enum TutorialHint { Move, Dome, Dash, Surge, PowerUp, Cards, Boss, Breach, Warden, Veteran, Colony }

    /// <summary>
    /// Contextual first-time hints. Each hint is shown once (remembered in the save) and only while the
    /// "Tutorial hints" setting is on; switching the setting back on shows every hint again.
    /// </summary>
    public static class Tutorial
    {
        public static void Trigger(TutorialHint hint)
        {
            var gm = GameManager.I;
            if (gm == null || gm.UI == null || gm.InSimulation || !SaveSystem.Settings.tutorial || AutoTest.Requested && !AutoTest.HintsWanted) return;
            int bit = 1 << (int)hint;
            if ((SaveSystem.Meta.tutorialSeen & bit) != 0) return;
            SaveSystem.Meta.tutorialSeen |= bit;
            SaveSystem.SaveMeta();
            gm.UI.ShowHint(Title(hint), Text(hint));
        }

        public static void ResetSeen()
        {
            SaveSystem.Meta.tutorialSeen = 0;
            SaveSystem.SaveMeta();
        }

        static string K(Bind b) => GameInput.KeyName(b);

        static string Title(TutorialHint h)
        {
            switch (h)
            {
                case TutorialHint.Move: return Loc.T("FLIGHT CONTROL");
                case TutorialHint.Dome: return Loc.T("THE AEGIS DOME");
                case TutorialHint.Dash: return Loc.T("DASH");
                case TutorialHint.Surge: return Loc.T("AEGIS SURGE");
                case TutorialHint.PowerUp: return Loc.T("POWER-UPS");
                case TutorialHint.Cards: return Loc.T("UPGRADE CARDS");
                case TutorialHint.Boss: return Loc.T("BOSS");
                case TutorialHint.Breach: return Loc.T("DOME BREACH");
                case TutorialHint.Warden: return Loc.T("WARDENS");
                case TutorialHint.Veteran: return Loc.T("VETERANS");
                default: return Loc.T("COLONY");
            }
        }

        static string Text(TutorialHint h)
        {
            switch (h)
            {
                case TutorialHint.Move: return Loc.F("Fly with {0} {1} {2} {3}. Hold {4} to fire.", K(Bind.Left), K(Bind.Right), K(Bind.Up), K(Bind.Down), K(Bind.Fire));
                case TutorialHint.Dome: return Loc.T("Shots you let through hit the dome above the city. Every hit charges the AEGIS surge.");
                case TutorialHint.Dash: return Loc.F("{0} dashes – you are invulnerable while dashing. Dash through a shot at the last moment for a perfect dodge.", K(Bind.Dash));
                case TutorialHint.Surge: return Loc.F("Surge ready! {0} fires a lance from every intact dome section.", K(Bind.Surge));
                case TutorialHint.PowerUp: return Loc.T("Collect power-ups for new weapons, shields and repairs.");
                case TutorialHint.Cards: return Loc.T("Pick one card. Cards change how you fight for the rest of this run.");
                case TutorialHint.Boss: return Loc.T("Every boss has a weak point and three phases. Watch the warning lines.");
                case TutorialHint.Breach: return Loc.T("A dome section broke! It recharges once it is not hit for a moment – cover it with your ship.");
                case TutorialHint.Warden: return Loc.T("Wardens shield nearby allies. Take them out first.");
                case TutorialHint.Veteran: return Loc.T("Veterans are plated, shielded and attack faster.");
                default: return Loc.T("The colony levels up after every boss. Spend perk points in the KOLONIE tab – every perk adds a building to the city.");
            }
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Starfall
{
    public enum Speaker { Varga, Dash, Okafor, Kryth }

    /// <summary>Moments of a campaign act that can carry a radio scene.</summary>
    public enum RadioCue { ActStart, Wave, MidBoss, MidBossDown, ActBoss, ActEnd, CityCritical, LowHull, MissionStart, MissionEnd, EscortDamaged, Resupply, FinaleHangars, FinaleReactor }

    /// <summary>
    /// The story of the campaign, told over the radio while the player fights (no pause, see UIManager.Radio).
    /// A scene plays in full the first time a pilot reaches it; on later attempts only its <c>repeat</c> line
    /// (or nothing) plays, so retrying an act does not mean listening to the story again. Combat chatter
    /// (city critical, low hull) can play on every attempt, once each.
    /// </summary>
    public static class Radio
    {
        public struct Line
        {
            public Speaker who;
            public string text;
            public Line(Speaker w, string t) { who = w; text = t; }
        }

        class Scene
        {
            public string id;
            public int act;          // 0 = any act
            public RadioCue cue;
            public int wave;         // local wave for RadioCue.Wave
            public int repeat = -1;  // line replayed once the scene is known (-1 = silent on repeats)
            public bool chatter;     // plays on every attempt
            public Line[] lines;
        }

        static Line V(string t) => new Line(Speaker.Varga, t);
        static Line D(string t) => new Line(Speaker.Dash, t);
        static Line O(string t) => new Line(Speaker.Okafor, t);
        static Line K(string t) => new Line(Speaker.Kryth, t);

        static readonly Scene[] Scenes =
        {
            // ---------------------------------------------------------------- act 1: first contact
            new Scene { id = "a1_start", act = 1, cue = RadioCue.ActStart, repeat = 0, lines = new[] {
                V("Starfall, this is HAVEN control. Kryth scouts on approach. They found us."),
                D("Dash here, on your wing. Let's make them regret it."),
                V("Every shot you let through hits the dome. Keep them off the city.") } },
            new Scene { id = "a1_w3", act = 1, cue = RadioCue.Wave, wave = 3, lines = new[] {
                O("Okafor, science deck. Their pilots fly in patterns – they learn from every wave.") } },
            new Scene { id = "a1_w6", act = 1, cue = RadioCue.Wave, wave = 6, lines = new[] {
                V("Wreckage from the shipyard is raining onto Vesta. Shoot what you can.") } },
            new Scene { id = "a1_mid", act = 1, cue = RadioCue.MidBoss, repeat = 1, lines = new[] {
                K("Little city. Little lights. We will put them out."),
                V("Heavy contact – a Kryth command ship! All fire on it!") } },
            new Scene { id = "a1_middown", act = 1, cue = RadioCue.MidBossDown, lines = new[] {
                D("It's breaking up! Did you see that?"),
                V("Good work. The supply depot is open – the colony can grow now.") } },
            new Scene { id = "a1_mission", act = 1, cue = RadioCue.MissionStart, repeat = 1, lines = new[] {
                V("Distress beacon from the shipyard wreck. One ark made it out of the dock – barely."),
                D("Then we bring it home. Starfall, on me – we leave the dome behind."),
                V("Out there nothing catches what you miss. Keep the ark alive.") } },
            new Scene { id = "a1_mission_end", act = 1, cue = RadioCue.MissionEnd, lines = new[] {
                V("The ark is through the debris. Three thousand people, Starfall. Thank you."),
                D("Back to the dome. They will not wait for us.") } },
            new Scene { id = "a1_w13", act = 1, cue = RadioCue.Wave, wave = 13, lines = new[] {
                O("A second signal behind the scouts. Something big is relaying their orders.") } },
            new Scene { id = "a1_boss", act = 1, cue = RadioCue.ActBoss, repeat = 0, lines = new[] {
                V("Carrier signature! It is shielded – take out the generator pods first."),
                K("You run. You hide in rock. It is not enough.") } },
            new Scene { id = "a1_end", act = 1, cue = RadioCue.ActEnd, lines = new[] {
                V("The carrier is down. HAVEN holds – for now."),
                O("The relay signal comes from the asteroid belt. Cut it, and their fleet goes blind.") } },

            // ---------------------------------------------------------------- act 2: the belt
            new Scene { id = "a2_start", act = 2, cue = RadioCue.ActStart, repeat = 1, lines = new[] {
                V("Starfall, we take the fight to them. Into the belt."),
                D("Rocks the size of cities and a Kryth behind every one. Lovely."),
                O("Their relay is out there. Keep them busy while I triangulate.") } },
            new Scene { id = "a2_w4", act = 2, cue = RadioCue.Wave, wave = 4, lines = new[] {
                V("Meteor front ahead. The dome won't stop all of it – you will.") } },
            new Scene { id = "a2_w7", act = 2, cue = RadioCue.Wave, wave = 7, lines = new[] {
                O("Triangulation at sixty percent. Their signal gets louder with every wave.") } },
            new Scene { id = "a2_mid", act = 2, cue = RadioCue.MidBoss, repeat = 0, lines = new[] {
                K("The hive remembers your face, little pilot."),
                D("Then remember this!") } },
            new Scene { id = "a2_middown", act = 2, cue = RadioCue.MidBossDown, lines = new[] {
                V("Hive destroyed. Resupply and push on.") } },
            new Scene { id = "a2_w14", act = 2, cue = RadioCue.Wave, wave = 14, lines = new[] {
                O("Got it! The relay sits deep in the belt. Someone will have to go in alone."),
                D("Let me guess who.") } },
            new Scene { id = "a2_mission", act = 2, cue = RadioCue.MissionStart, repeat = 0, lines = new[] {
                O("There it is – the relay. It hides behind a shield fed by its escort."),
                V("Break the escort, and the shield drops. Then hit it with everything."),
                K("You come to us, little pilot. Good.") } },
            new Scene { id = "a2_mission_end", act = 2, cue = RadioCue.MissionEnd, lines = new[] {
                O("Relay destroyed! Their fleet is talking to itself now."),
                V("Well done. Get back here – something big is still coming.") } },
            new Scene { id = "a2_boss", act = 2, cue = RadioCue.ActBoss, repeat = 1, lines = new[] {
                V("Executor-class duelist. It wants you, not the city. Watch its lances."),
                K("One pilot. One blade. Come.") } },
            new Scene { id = "a2_end", act = 2, cue = RadioCue.ActEnd, lines = new[] {
                V("Executor down! Starfall, you are the reason HAVEN still stands."),
                O("And the relay is finally within reach.") } },

            // ---------------------------------------------------------------- acts 3–5
            new Scene { id = "a3_start", act = 3, cue = RadioCue.ActStart, repeat = 0, lines = new[] {
                V("With the relay down they are blind. Now we hit their forward base on Ceres."),
                D("An ice moon full of Kryth. Finally somewhere cold."),
                O("Careful – a new hull type. Long barrel, red optics. Snipers.") } },
            new Scene { id = "a3_w3", act = 3, cue = RadioCue.Wave, wave = 3, lines = new[] {
                O("Snipers show their shot with a red line. When you see it – move.") } },
            new Scene { id = "a3_w7", act = 3, cue = RadioCue.Wave, wave = 7, lines = new[] {
                V("Their base is putting everything it has into the air. Hold the line, Starfall.") } },
            new Scene { id = "a3_mid", act = 3, cue = RadioCue.MidBoss, repeat = 1, lines = new[] {
                K("You broke our eyes. Now we break your wings."),
                V("Carrier, Mark Two! Same trick – pods first, then the hull.") } },
            new Scene { id = "a3_middown", act = 3, cue = RadioCue.MidBossDown, lines = new[] {
                D("Another one down! They are running out of carriers.") } },
            new Scene { id = "a3_mission", act = 3, cue = RadioCue.MissionStart, repeat = 0, lines = new[] {
                V("Three shield pylons protect the base. Take them out and the station falls."),
                D("Behind enemy lines. Just how I like it.") } },
            new Scene { id = "a3_mission_end", act = 3, cue = RadioCue.MissionEnd, lines = new[] {
                V("Pylons down – the Ceres base is open. Our bombers take it from here."),
                O("I am pulling their archives. There is something in here about Earth.") } },
            new Scene { id = "a3_w15", act = 3, cue = RadioCue.Wave, wave = 15, lines = new[] {
                O("Earth's old defence grid recorded the mothership's reactor signature before it fell.") } },
            new Scene { id = "a3_boss", act = 3, cue = RadioCue.ActBoss, repeat = 0, lines = new[] {
                V("Siegebreaker on approach – it wants to crack the dome. Shoot down its bombs!"),
                K("Your shell is thin. We will open it.") } },
            new Scene { id = "a3_end", act = 3, cue = RadioCue.ActEnd, lines = new[] {
                V("Siegebreaker destroyed. The base on Ceres is ours."),
                O("And I know where their weakness is hidden: in Earth's orbit.") } },
            new Scene { id = "a4_start", act = 4, cue = RadioCue.ActStart, repeat = 0, lines = new[] {
                V("They are answering. The whole fleet is turning towards HAVEN."),
                D("Then we hold. Every wave, every shot."),
                O("New contact: carriers. They spit drones – kill the carrier, not just the drones.") } },
            new Scene { id = "a4_w4", act = 4, cue = RadioCue.Wave, wave = 4, lines = new[] {
                V("Fires in sector three. The dome holds – barely.") } },
            new Scene { id = "a4_w7", act = 4, cue = RadioCue.Wave, wave = 7, lines = new[] {
                D("I have stopped counting them. You?") } },
            new Scene { id = "a4_mid", act = 4, cue = RadioCue.MidBoss, repeat = 1, lines = new[] {
                K("We remember your blade, little pilot. Ours is sharper now."),
                V("Executor, Mark Two – faster lances. Do not let it pin you down.") } },
            new Scene { id = "a4_middown", act = 4, cue = RadioCue.MidBossDown, lines = new[] {
                V("Executor down! Repair crews to the dome, now.") } },
            new Scene { id = "a4_mission", act = 4, cue = RadioCue.MissionStart, repeat = 0, lines = new[] {
                O("Earth's defence grid is still up there – in pieces. Five data cores hold the signature."),
                V("Their couriers are hauling them away. Shoot the glowing ones and grab the cores."),
                D("Home. Or what is left of it.") } },
            new Scene { id = "a4_mission_end", act = 4, cue = RadioCue.MissionEnd, lines = new[] {
                O("All five cores! I am decoding the signature now."),
                V("Back to HAVEN, Starfall. Fast.") } },
            new Scene { id = "a4_w15", act = 4, cue = RadioCue.Wave, wave = 15, lines = new[] {
                O("Decoded. The reactor lies open when the mothership opens its hangars. That is our window.") } },
            new Scene { id = "a4_boss", act = 4, cue = RadioCue.ActBoss, repeat = 0, lines = new[] {
                V("The hive queen is back – bigger. Burn the brood sacs first!"),
                K("The brood is endless. You are not.") } },
            new Scene { id = "a4_end", act = 4, cue = RadioCue.ActEnd, lines = new[] {
                V("The siege is broken. HAVEN still stands."),
                O("And the mothership is coming itself. It has nothing left to send.") } },
            new Scene { id = "a5_start", act = 5, cue = RadioCue.ActStart, repeat = 0, lines = new[] {
                V("There it is. The mothership. It fills the whole sky."),
                K("Little city. You have run out of rock to hide behind."),
                D("Starfall, last flight. Let us make it count.") } },
            new Scene { id = "a5_w3", act = 5, cue = RadioCue.Wave, wave = 3, lines = new[] {
                O("New hull: dome breakers. They dive at the weakest section – the orange line shows where.") } },
            new Scene { id = "a5_w8", act = 5, cue = RadioCue.Wave, wave = 8, lines = new[] {
                V("Everything it has is coming at us. Hold until the hangars open.") } },
            new Scene { id = "a5_mid", act = 5, cue = RadioCue.MidBoss, repeat = 1, lines = new[] {
                K("Break. Burn. Fall."),
                V("Siegebreaker, Mark Two! Keep the bombs off the city!") } },
            new Scene { id = "a5_middown", act = 5, cue = RadioCue.MidBossDown, lines = new[] {
                D("Its escort is thinning out. Look – the hangars!") } },
            new Scene { id = "a5_mission", act = 5, cue = RadioCue.MissionStart, repeat = 0, lines = new[] {
                O("The hangars are opening – this is the window!"),
                V("Starfall, go in. Hold out against the defences until the core is in sight."),
                D("Right behind you. Always.") } },
            new Scene { id = "a5_mission_end", act = 5, cue = RadioCue.MissionEnd, lines = new[] {
                D("We are through! The core is right in front of us."),
                V("Fall back to the dome – the ship is turning its guns on HAVEN.") } },
            new Scene { id = "a5_boss", act = 5, cue = RadioCue.ActBoss, repeat = 0, lines = new[] {
                V("This is it – the mothership itself. Generators first, then the hangars, then the core!"),
                K("Little pilot. You will burn with your little city.") } },
            new Scene { id = "a5_hangars", act = 5, cue = RadioCue.FinaleHangars, repeat = 0, lines = new[] {
                O("Shield is down! The hangar gates are launching everything – close them!") } },
            new Scene { id = "a5_reactor", act = 5, cue = RadioCue.FinaleReactor, repeat = 0, lines = new[] {
                O("Uploading the signature from Earth… the reactor is venting! Hit it when it glows!"),
                D("Everything we have, Starfall. Now!") } },
            new Scene { id = "a5_end", act = 5, cue = RadioCue.ActEnd, lines = new[] {
                V("The mothership is breaking apart! Starfall – you did it!"),
                D("Ha! Did you see that? HAVEN, we are coming home!"),
                O("Their fleet is scattering. It's over. It's really over.") } },

            // ---------------------------------------------------------------- combat chatter (any act)
            new Scene { id = "city_critical", cue = RadioCue.CityCritical, chatter = true, lines = new[] {
                V("HAVEN is burning! Cover the dome!") } },
            new Scene { id = "low_hull", cue = RadioCue.LowHull, chatter = true, lines = new[] {
                D("You're trailing sparks – grab a repair!") } },
            new Scene { id = "resupply", cue = RadioCue.Resupply, lines = new[] {
                V("Supply run from HAVEN is through. Spend it well – the colony grows with every delivery.") } },
            new Scene { id = "escort_damaged", cue = RadioCue.EscortDamaged, chatter = true, lines = new[] {
                V("The ark is taking hits! Shoot down the divers!") } },
        };

        static readonly HashSet<string> playedThisAttempt = new HashSet<string>();

        public static string Name(Speaker s)
        {
            switch (s)
            {
                case Speaker.Varga: return "CMDR. VARGA  ·  HAVEN";
                case Speaker.Dash: return "DASH  ·  STARFALL 2";
                case Speaker.Okafor: return "DR. OKAFOR  ·  SCIENCE";
                default: return "KRYTH";
            }
        }

        public static string Portrait(Speaker s) => "radio_" + s.ToString().ToLowerInvariant();

        public static Color Tint(Speaker s)
        {
            switch (s)
            {
                case Speaker.Varga: return new Color(0.3f, 0.85f, 0.95f);
                case Speaker.Dash: return new Color(0.98f, 0.7f, 0.3f);
                case Speaker.Okafor: return new Color(0.45f, 0.95f, 0.6f);
                default: return new Color(0.95f, 0.3f, 0.78f);
            }
        }

        /// <summary>A new attempt at an act: chatter may play again.</summary>
        public static void BeginAttempt() => playedThisAttempt.Clear();

        /// <summary>Plays the scene for this moment of the current act, if there is one.</summary>
        public static void Cue(RadioCue cue, int localWave = 0)
        {
            var gm = GameManager.I;
            if (!Campaign.Active || gm == null || gm.UI == null) return;
            int act = Campaign.Current.number;
            foreach (var s in Scenes)
            {
                if (s.cue != cue || s.act != 0 && s.act != act || cue == RadioCue.Wave && s.wave != localWave) continue;
                if (playedThisAttempt.Contains(s.id)) continue;
                playedThisAttempt.Add(s.id);
                var seen = SaveSystem.Meta.radioSeen;
                bool known = seen.Contains(s.id);
                if (s.chatter || !known)
                {
                    foreach (var l in s.lines) gm.UI.RadioSay(l.who, Loc.T(l.text));
                }
                else if (s.repeat >= 0 && s.repeat < s.lines.Length)
                {
                    gm.UI.RadioSay(s.lines[s.repeat].who, Loc.T(s.lines[s.repeat].text));
                }
                if (!known && !s.chatter)
                {
                    seen.Add(s.id);
                    SaveSystem.SaveMeta();
                }
                if (AutoTest.Requested) Debug.Log("[AUTOTEST] radio " + s.id + (known && !s.chatter ? " (repeat)" : ""));
                return;
            }
        }
    }
}

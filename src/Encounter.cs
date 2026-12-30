using System;
using System.Collections.Generic;

namespace PaleBar
{
    // 1..42 retain the movie order. 43 is regular Nosk (Pantheon 2).
    // Real scene names select a row without consulting bindings or run order.
    internal static class Rooms
    {
        private static readonly string[] Scenes = {
            "", "Vengefly_V", "Gruz_Mother_V", "False_Knight", "Mega_Moss_Charger", "Hornet_1",
            "Ghost_Gorb_V", "Dung_Defender", "Mage_Knight_V", "Brooding_Mawlek_V", "Nailmasters",
            "Ghost_Xero_V", "Crystal_Guardian", "Soul_Master", "Oblobbles", "Mantis_Lords_V",
            "Ghost_Marmu_V", "Flukemarm", "Broken_Vessel", "Ghost_Galien", "Painter",
            "Hive_Knight", "Ghost_Hu", "Collector_V", "God_Tamer", "Grimm",
            "Watcher_Knights", "Uumuu_V", "Nosk_Hornet", "Sly", "Hornet_2",
            "Crystal_Guardian_2", "Lost_Kin", "Ghost_No_Eyes_V", "Traitor_Lord", "White_Defender",
            "Soul_Tyrant", "Ghost_Markoth_V", "Grey_Prince_Zote", "Failed_Champion",
            "Grimm_Nightmare", "Hollow_Knight", "Radiance", "Nosk"
        };
        private static readonly string[] Actors = {
            "", "Giant Buzzer Col", "Giant Fly", "False Knight New", "Mega Moss Charger", "Hornet Boss 1",
            "Ghost Warrior Slug", "Dung Defender", "Mage Knight", "Mawlek Body", "Oro",
            "Ghost Warrior Xero", "Mega Zombie Beam Miner", "Mage Lord", "Mega Fat Bee", "Mantis Lord",
            "Ghost Warrior Marmu", "Fluke Mother", "Infected Knight", "Ghost Warrior Galien", "Sheo Boss",
            "Hive Knight", "Ghost Warrior Hu", "Jar Collector", "Lobster", "Grimm Boss",
            "Black Knight", "Mega Jellyfish GG", "Hornet Nosk", "Sly Boss", "Hornet Boss 2",
            "Zombie Beam Miner Rematch", "Lost Kin", "Ghost Warrior No Eyes", "Mantis Traitor Lord",
            "White Defender", "Dream Mage Lord", "Ghost Warrior Markoth", "Grey Prince",
            "False Knight Dream", "Nightmare Grimm Boss", "HK Prime", "Absolute Radiance", "Mimic Spider"
        };
        internal static int Count => Scenes.Length - 1;
        internal static int Identify(string scene)
        {
            if (string.IsNullOrEmpty(scene) || !scene.StartsWith("GG_", StringComparison.Ordinal)) return 0;
            if (scene == "GG_Nosk_V") return 43;
            string key = scene.Substring(3);
            for (int i = 1; i < Scenes.Length; i++)
                if (Scenes[i] == key || Scenes[i] == key + "_V") return i;
            return 0;
        }

        internal static int Role(int id, string raw)
        {
            if (id <= 0 || id >= Actors.Length || string.IsNullOrEmpty(raw)) return 0;
            string name = raw.Replace("(Clone)", "").Trim();
            int suffix = name.LastIndexOf(" (", StringComparison.Ordinal);
            if (suffix > 0 && name.EndsWith(")", StringComparison.Ordinal)
                && int.TryParse(name.Substring(suffix + 2, name.Length - suffix - 3), out _))
                name = name.Substring(0, suffix);
            if (name == Actors[id]) return id == 15 ? 10 : 1;
            switch (id)
            {
                case 3: case 39: return name == "Head" ? 2 : 0;
                case 10: return name == "Mato" ? 2 : 0;
                case 13: case 36: return name == Actors[id] + " Phase2" ? 11 : 0;
                case 15:
                    if (name == "Mantis Lord S1") return 11;
                    if (name == "Mantis Lord S2") return 12;
                    if (name == "Mantis Lord S3") return 13;
                    return 0;
                case 26: return name.StartsWith("Black Knight ", StringComparison.Ordinal) ? 1 : 0;
                case 27: return name == "Mega Jellyfish" ? 1 : 0;
            }
            return 0;
        }
    }

    // Some versions attach an additional, inert HP copy to the same fighter.
    // Remember the initially lower copy and follow the changing value, even
    // when the values cross or the two components swap enumeration order.
    internal struct Pair
    {
        public int Count, Low, High;
        public void Add(int value)
        {
            if (Count++ == 0) { Low = High = value; return; }
            Low = Math.Min(Low, value);
            High = Math.Max(High, value);
        }
        public int Hp(ref int? staticCopy)
        {
            if (Count < 2) return High;
            if (!staticCopy.HasValue) staticCopy = Low;
            return staticCopy == High ? Low : High;
        }
    }

    internal struct Frame
    {
        public int Main, Side, Count, SideCount, Largest, Capacity;
        public Pair Solo, A, B, C;
        public string State, Secondary;
        public bool Finisher;
        public void Add(int role, int hp, string state, bool finalHit = false, int reportedMax = 0)
        {
            if (role == 0) return;
            if (role >= 10)
            {
                if (role == 10) Solo.Add(hp);
                else
                {
                    Secondary = state ?? Secondary;
                    if (role == 11) A.Add(hp);
                    if (role == 12) B.Add(hp);
                    if (role == 13) C.Add(hp);
                }
                return;
            }
            if (role == 1)
            {
                State = state ?? State;
                Finisher |= finalHit;
                if (hp <= 0) return;
                Main += hp;
                Count++;
                int full = Math.Max(hp, reportedMax);
                Capacity += full;
                Largest = Math.Max(Largest, full);
            }
            else
            {
                Secondary = state ?? Secondary;
                if (hp <= 0) return;
                Side += hp;
                SideCount++;
            }
        }
    }

    internal struct Reading
    {
        public int Hp, Max;
        public string Caption;
        public bool Finished;
        public Reading(int hp, int max, string caption, bool finished)
        {
            Hp = hp;
            Max = max;
            Caption = caption ?? "";
            Finished = finished;
        }
    }

    // One encounter per scene instance. The state machine only describes the
    // display, never sends events to PlayMaker and never writes to a game field.
    internal sealed class Encounter
    {
        private readonly int room;
        private int top, last, cycle = 1, maxCount, singleTop;
        private bool phase2, between, armorBroken, opened, done;
        private int? soloCopy, aCopy, bCopy, cCopy;
        private Reading end;
        private static readonly string[] Armor = { "", "护甲 1/3", "护甲 2/3", "护甲 3/3" };
        private static readonly string[] Head = { "", "露头 1/3", "露头 2/3", "露头 3/3" };

        public Encounter(int room) { this.room = room; }

        private Reading Show(int hp, string caption, bool finish = false, int capacity = 0)
        {
            top = Math.Max(top, Math.Max(hp, capacity));
            last = hp;
            var result = new Reading(hp, top, caption, finish && top > 0);
            if (result.Finished) { done = true; end = result; }
            return result;
        }

        public Reading Read(Frame f)
        {
            if (done) return end;
            int hp = f.Main;
            switch (room)
            {
                case 3: case 39:
                    return Knight(f);
                case 10:
                    // Mato already exists during Oro's solo. Count him only
                    // on entering the duo; either brother can die first.
                    if (!phase2)
                    {
                        if (top > 0 && hp == 0) between = true;
                        if (between && hp > 0)
                        { phase2 = true; top = 0; }
                    }
                    if (!phase2) return Show(hp, "奥罗", false, f.Capacity);
                    return Show(hp + f.Side, "双人合计", hp + f.Side == 0);
                case 13: case 36:
                    f.Side = f.A.Hp(ref aCopy);
                    if (!phase2 && f.Side > 0 && !string.IsNullOrEmpty(f.Secondary) && f.Secondary != "Init")
                    { phase2 = true; top = 0; }
                    return phase2 ? Show(f.Side, "二阶段", f.Side == 0) : Show(hp, "一阶段", false, f.Capacity);
                case 15:
                    hp = f.Solo.Hp(ref soloCopy);
                    int a = f.A.Hp(ref aCopy), b = f.B.Hp(ref bCopy), c = f.C.Hp(ref cCopy);
                    f.Side = a + b + c;
                    f.SideCount = (a > 0 ? 1 : 0) + (b > 0 ? 1 : 0) + (c > 0 ? 1 : 0);
                    if (!phase2 && f.SideCount > 0) { phase2 = true; top = 0; }
                    if (!phase2) return Show(hp, "单人");
                    maxCount = Math.Max(maxCount, f.SideCount);
                    return Show(f.Side, maxCount >= 3 ? "三人合计" : "双人合计", f.Side == 0);
                case 29:
                    if (!phase2 && top > 0 && hp == 0) between = true;
                    if (!phase2 && hp > 0 && (between || (last > 0 && hp > last && hp < top)))
                    { phase2 = true; top = 0; }
                    return Show(hp, phase2 ? "二阶段" : "一阶段", phase2 && hp == 0, phase2 ? 0 : f.Capacity);
                case 14:
                    maxCount = Math.Max(maxCount, f.Count);
                    singleTop = Math.Max(singleTop, f.Largest);
                    if (!phase2 && maxCount > 1 && f.Count == 1) { phase2 = true; top = singleTop; }
                    return Show(hp, phase2 ? "狂暴回血" : "双体合计", hp == 0, phase2 ? 0 : f.Capacity);
                case 42:
                    // The last hit is a native transition, not a death at 0 HP.
                    if (f.Finisher && top > 0) return Show(hp > 0 ? hp : last, "触发终结", true);
                    return Show(hp, f.State == "Death Ready" ? "骨钉收尾" : "", false, f.Capacity);
                case 1:
                    maxCount = Math.Max(maxCount, f.Count);
                    return Show(hp, maxCount > 1 ? "双王合计" : "", hp == 0, f.Capacity);
                case 24: return Show(hp, "坐骑", hp == 0, f.Capacity);
                case 26:
                    maxCount = Math.Max(maxCount, f.Count);
                    return Show(hp, maxCount == 6 ? "六骑合计" : "骑士合计", hp == 0, f.Capacity);
                default: return Show(hp, "", hp == 0, f.Capacity);
            }
        }

        private Reading Knight(Frame f)
        {
            string s = f.State ?? "";
            if (s.StartsWith("Stun", StringComparison.Ordinal) ||
                (!opened && last > 0 && last < top && f.Main >= top)) armorBroken = true;
            bool exposed = s == "Opened" || s == "Opened 2" || s == "Hit" || s == "Hit 2";
            if (exposed && !opened && f.Side > 0) { opened = true; top = 0; }
            if (opened)
            {
                if (s.StartsWith("Death", StringComparison.Ordinal) || s == "Blow")
                    return Show(0, Head[cycle], true);
                if (s == "Idle Pause" || (s == "Idle" && f.Main > 0))
                {
                    cycle = Math.Min(3, cycle + 1);
                    opened = armorBroken = false;
                    top = 0;
                }
                else return Show(exposed ? f.Side : 0, Head[cycle]);
            }
            return Show(armorBroken ? 0 : f.Main, Armor[cycle], false, f.Capacity);
        }
    }
}

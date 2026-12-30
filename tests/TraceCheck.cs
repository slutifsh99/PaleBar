using System;
using System.IO;
using PaleBar;

internal static class TraceCheck
{
    static int Main(string[] args)
    {
        Checks.Run();
        Checks.CheckArenas(args[0]);
        if (args.Length == 1) return 0;
        var tested = new bool[43];
        int last = 0, total = 0, different = 0, waiting = 0, labelDiff = 0;
        Encounter battle = null;
        bool hadActor = false;
        foreach (string line in File.ReadLines(args[1]))
        {
            var row = line.Split('\t');
            int id = int.Parse(row[2]), hp = int.Parse(row[3]), max = int.Parse(row[4]);
            if (id != last)
            {
                if (Rooms.Identify(row[1]) != id) throw new Exception("Unknown arena " + row[1]);
                last = id;
                battle = new Encounter(id);
                hadActor = false;
            }
            Frame frame = default;
            for (int j = 6; j < row.Length; j++)
            {
                string[] a = row[j].Split(';');
                frame.Add(Rooms.Role(id, a[0]), int.Parse(a[1]), a[2], a[3] == "1");
            }
            var r = battle.Read(frame);
            hadActor |= row.Length > 6;
            if (hp < 0) continue;
            // Post-production can show full HP before the first enemy exists.
            // A live mod must keep the HUD hidden in this case.
            if (!hadActor && hp == max && max > 0 && r.Max == 0) { waiting++; continue; }
            total++;
            tested[id] = true;
            if (r.Hp != hp || r.Max != max)
            {
                different++;
                if (different < 12) Console.WriteLine($"R{id} f{row[0]} expected {hp}/{max}, observed {r.Hp}/{r.Max}");
            }
            if (r.Caption != row[5] && !(id == 42 && r.Caption == "骨钉收尾" && row[5] == "")) labelDiff++;
        }
        int rooms = Array.FindAll(tested, v => v).Length;
        Console.WriteLine($"rooms={rooms} observed={total} pre_spawn_hidden={waiting} hp_errors={different} label_errors={labelDiff}");
        return rooms == 42 && different == 0 && labelDiff == 0 ? 0 : 1;
    }
}

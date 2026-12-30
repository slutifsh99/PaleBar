using System;
using System.IO;
using System.Collections.Generic;
using PaleBar;

internal static class Checks
{
    private static int checks;
    private static void Verify(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
        ++checks;
    }

    internal static void Run()
    {
        Verify(Rooms.Identify("GG_Workshop") == 0 && Rooms.Identify("Crossroads_04") == 0, "no HUD outside the arena");
        var flies = new Encounter(Rooms.Identify("GG_Vengefly_V"));
        Verify(flies.Read(default).Max == 0, "pre-spawn HUD hidden");
        Frame f = default;
        f.Add(Rooms.Role(1,"Giant Buzzer Col (1)"),450,null);
        f.Add(Rooms.Role(1,"Giant Buzzer Col"),190,null);
        Verify(flies.Read(f).Max == 640, "both kings");
        f = default;
        f.Add(1,429,null);
        f.Add(1,190,null);
        for (int i = 0; i < 6; ++i) f.Add(Rooms.Role(1,"Buzzer(Clone)"),8,null);
        var r = flies.Read(f);
        Verify(r.Hp == 619 && r.Max == 640, "ignore summons");
        Verify(flies.Read(default).Finished, "both kings down");
        var siblings = new Encounter(15);
        f = default;
        f.Add(10,500,null);
        siblings.Read(f);
        f = default;
        f.Add(11,750,null); f.Add(11,560,null);
        f.Add(12,560,null); f.Add(12,750,null);
        f.Add(13,750,null); f.Add(13,560,null);
        Verify(siblings.Read(f).Hp == 2250, "inert sibling managers");
        f = default;
        f.Add(11,560,null); f.Add(11,350,null);
        r = siblings.Read(f);
        Verify(r.Hp == 350 && r.Max == 2250, "HP crosses the inert copy");
        var god = new Encounter(42);
        f = default; f.Add(1,3000,"Init"); god.Read(f);
        f = default; f.Add(1,711,"Death Ready");
        r = god.Read(f);
        Verify(!r.Finished && r.Caption == "骨钉收尾", "final strike pending");
        f = default; f.Add(1,698,"Knight Break Antic",true);
        r = god.Read(f);
        Verify(r.Finished && r.Hp == 698 && r.Max == 3000 && r.Caption=="触发终结", "native ending");
        Verify(god.Read(default).Hp == 698, "retain the last real value");
        var one = new Encounter(Rooms.Identify("GG_Vengefly"));
        f=default; f.Add(1,392,null,false,450);
        r=one.Read(f);
        Verify(r.Max==450 && r.Hp==392 && r.Caption=="", "one king, adjusted HP");
        foreach (int amount in new[]{ 680, 750, 980, 1234 }) {
            var nosk = new Encounter(Rooms.Identify("GG_Nosk"));
            int role = Rooms.Role(43, "Mimic Spider");
            f=default; f.Add(role,amount,null);
            r=nosk.Read(f);
            Verify(r.Max==amount && r.Hp==amount, "Nosk actual HP");
            f=default; f.Add(role,amount-13,null);
            r=nosk.Read(f);
            Verify(r.Max==amount && r.Hp==amount-13, "Nosk damage");
        }
        Verify(Rooms.Identify("GG_Nosk_V")==43 && Rooms.Identify("GG_Nosk_Hornet")==28, "distinct Nosk scenes");
        var lords = new Encounter(Rooms.Identify("GG_Mantis_Lords"));
        f=default; f.Add(10,210,null); f.Add(10,400,null);
        r=lords.Read(f);
        Verify(r.Hp==400 && r.Max==400 && r.Caption=="单人","P2 solo");
        f=default; f.Add(11,350,null); f.Add(11,160,null); f.Add(12,350,null); f.Add(12,160,null);
        r=lords.Read(f);
        Verify(r.Hp==700 && r.Max==700 && r.Caption=="双人合计","P2 duo");
        var scaled = new Encounter(14);
        f=default; f.Add(1,450,null); f.Add(1,450,null); scaled.Read(f);
        f=default; f.Add(1,300,null); scaled.Read(f);
        f=default; f.Add(1,520,null); r=scaled.Read(f);
        Verify(r.Max==520 && r.Hp==520, "update after healing");
        Console.WriteLine($"HUD checks={checks} passed");
    }

    internal static void CheckArenas(string path)
    {
        var unique = new HashSet<string>();
        int[] counts = new int[6];
        foreach (var line in File.ReadLines(path))
        {
            var p = line.Split('\t');
            int door = int.Parse(p[0]), id = Rooms.Identify(p[1]);
            Verify(id==int.Parse(p[2]) && id>0, "Unknown scene " + p[1]);
            unique.Add(p[1]); counts[door]++;
            for (int size=1; size<=3; size++)
            {
                Frame f=default;
                for (int j=3;j<p.Length;j++) {
                    var actor=p[j].Split(';');
                    int role=Rooms.Role(id,actor[0]);
                    Verify(role>0, "Unknown actor " + actor[0]);
                    int hp=int.Parse(actor[size]);
                    if (role==1 || role==10) f.Add(role,hp,null,false,hp);
                }
                Reading result = new Encounter(id).Read(f);
                Verify(result.Hp>0 && result.Max==result.Hp,"Missing initial HP in " + p[1]);
            }
        }
        for (int i=1;i<=5;i++) Verify(counts[i]==(i==5?42:10), "Incomplete pantheon "+i);
        Verify(unique.Count==55,"Incomplete scene set");
        foreach(var s in new[]{"GG_Spa","GG_Atrium","GG_Workshop","GG_Engine","GG_Engine_Prime","GG_Unn","GG_Wyrm","GG_Engine_Root"})
            Verify(Rooms.Identify(s)==0,"Non-combat scene "+s);
        Console.WriteLine($"P1..5 scene entries={counts[1]}/{counts[2]}/{counts[3]}/{counts[4]}/{counts[5]} unique={unique.Count}");
    }
}

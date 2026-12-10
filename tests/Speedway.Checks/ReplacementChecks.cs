using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;

public static class ReplacementChecks
{
    public static int Quick(string root)
    {int failed=0;Run(root,(n,a)=>{try{a();Console.WriteLine("OK "+n);}catch(Exception e){failed++;Console.Error.WriteLine("FAIL "+n+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failed;}
    static bool Rejected(Action a){try{a();return false;}catch(InvalidOperationException){return true;}}
    public static Career Scenario(League league=League.Klz)
    {
        var t=DemoTeams.Create();var s=new CareerState {Started=true,OpeningCash=10_000_000};
        s.Clubs.AddRange([new("player","Klub testowy ZZ",league,"POL","5421a0","ffd247"),new("start-gniezno","Start Gniezno",league,"POL","c21e32","131719")]);
        for(int round=1;round<=4;round++)s.Fixtures.Add(new("zz-"+round,round,league,round%2==1?"player":"start-gniezno",round%2==1?"start-gniezno":"player"));
        foreach(var l in new[]{t.Home,t.Away})foreach(var e in l.Entries)
        {
            string club=l.Home?"player":"start-gniezno";int slot=e.Number-(l.Home?9:1);
            s.Riders.Add(new(e.Rider,99,"Celowo niezależne KSM testowe","Test","scenario://si","2026-10-21","fixture"));
            s.Contracts.Add(new(e.Rider.Id,club,Contracts.Estimate(e.Rider,league,2027),0));
            s.ReplacementObservations.Add(new(e.Rider.Id,club,club,league==League.Pgee?"pgee":league==League.M2e?"m2e":"klz",2026,true,10,50,130-slot*10,0,0,0,0,0,"scenario://si","2026-10-21",[]));
        }
        return new(s);
    }
    static void FinishSynthetic(MatchSession m)
    {
        var fs=m.Preview(m.Heat).Where(g=>!m.IsUnavailable(g.Number)).OrderBy(g=>g.Number>=9).Select((g,i)=>new RaceFinish(g.Number,(g.Number>=9?m.Home:m.Away).At(g.Number).Id,i+1,Math.Max(0,3-i),false,0,60+i)).ToArray();
        m.Results.Add(new(m.Heat,fs.Where(x=>x.Number>=9).Sum(x=>x.Points),fs.Where(x=>x.Number<9).Sum(x=>x.Points),fs));foreach(var f in fs)m.Points[f.Number]+=f.Points;
    }
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        check("ZZ: dwie najwyższe SI w lidze, trzy w finałach; wszystkie ligi i obie drużyny",()=>
        {
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{true,false})
            {
                var c=Scenario(league);string club=home?"player":"start-gniezno";
                var ranked=c.SiClassification(club);foreach(var row in ranked.Take(4))c.State.RiderInjuries.Add(new(row.RiderId,club,2,"test","Uraz testowy"));
                var f=c.State.Fixtures[0];var regular=c.ReplacementOptions(club,f);var finals=c.ReplacementOptions(club,f with {Stage="Finał"});
                assert(regular.Count(x=>x.Eligible)==2&&finals.Count(x=>x.Eligible)==3,"Zły próg SI etapu / ligi");
                if(home)assert(Rejected(()=>c.SelectPlayerReplacement(ranked[2].RiderId)),"Trzecia SI dopuszczona w lidze");
                var t=DemoTeams.Create();var m=new MatchSession(t.Home with {League=league},t.Away with {League=league});int n=home?9:1;
                assert(Rejected(()=>m.DeclareReplacement(new(n,2.2,2,14,false,"test"))),"Zwolnienie krótsze od 15 dni");
                assert(Rejected(()=>m.DeclareReplacement(new(n,2.2,3,15,false,"test"))),"Trzecia SI ligi");
                m.DeclareReplacement(new(n,2.2,3,15,true,"test"));assert(Rejected(()=>m.DeclareReplacement(new(n+1,2.1,2,15,true,"test"))),"Dwie ZZ jednego zespołu");
            }
        });
        check("SI: przeliczniki lig, limit 3.000, brak danych, próg startów i puste miejsce juniora",()=>
        {
            var c=Scenario();string first=c.Squad("player").First().Rider.Id;
            int ix=c.State.ReplacementObservations.FindIndex(x=>x.RiderId==first);c.State.ReplacementObservations[ix]=c.State.ReplacementObservations[ix] with {League="pgee"};
            assert(c.SiClassification("player").Single(x=>x.RiderId==first).Si==3,"Brak ograniczenia przelicznika PGEE→KLŻ");
            c.State.ReplacementObservations[ix]=c.State.ReplacementObservations[ix] with {League="m2e",Points=100};
            assert(c.SiClassification("player").Single(x=>x.RiderId==first).Si==2.4,"Zły mnożnik M2E→KLŻ");
            var junior=c.Squad("player").First(x=>x.Rider.Age(2027)<=21).Rider.Id;ix=c.State.ReplacementObservations.FindIndex(x=>x.RiderId==junior);c.State.ReplacementObservations[ix]=c.State.ReplacementObservations[ix] with {Points=150};
            var ranks=c.SiClassification("player");assert(ranks[0].Junior&&ranks[1].Rank==2,"Junior nie pozostawił pustego miejsca SI");
            ix=c.State.ReplacementObservations.FindIndex(x=>x.RiderId==first);c.State.ReplacementObservations[ix]=c.State.ReplacementObservations[ix] with {Starts=20};
            assert(c.SiClassification("player").Single(x=>x.RiderId==first).Si is null,"Próg musi być ściśle >2×mecze");
            c.State.ReplacementObservations.RemoveAll(x=>x.RiderId==first);assert(c.SiClassification("player").Single(x=>x.RiderId==first).Rank==0,"KSM 99 lub siła zastąpiła brakującą SI");
        });
        check("SI: remisy rozstrzygają starty, punkty, a następnie stabilna decyzja klubu",()=>
        {
            var c=Scenario();var rows=c.State.ReplacementObservations.Where(x=>x.ClubId=="player").Take(3).ToArray();
            foreach(var row in rows){int i=c.State.ReplacementObservations.IndexOf(row);c.State.ReplacementObservations[i]=row with {Starts=row==rows[0]?60:50,Points=row==rows[0]?120:100};}
            var ranks=c.SiClassification("player");assert(ranks[0].RiderId==rows[0].RiderId,"Remis SI nie uwzględnia startów");
            assert(ranks[1].RiderId==rows.Skip(1).OrderBy(x=>x.RiderId,StringComparer.Ordinal).First().RiderId,"Końcowa decyzja klubu niestabilna");
        });
        check("SI po połowie ligi korzysta z zamkniętego bloku, bez nowych niepełnych wyników",()=>
        {
            var c=Scenario();var t=DemoTeams.Create();string id=t.Home.At(9).Id;
            for(int n=1;n<=2;n++)c.State.Matches.Add(new("zz-"+n,t.Home,t.Away,Enumerable.Range(1,5).Select(h=>new HeatResult(h,3,0,[new(9,id,1,3,false,0,60)])).ToArray(),[],2027,null));
            var first=c.SiClassification("player").Single(x=>x.RiderId==id);assert(first.Si==3&&first.Starts==10,"Nie przełączono na blok kariery");
            c.State.Matches.Add(new("zz-3",t.Home,t.Away,[new(1,0,3,[new(9,id,4,0,false,0,62)])],[],2027,null));
            assert(c.SiClassification("player").Single(x=>x.RiderId==id).Si==3,"Niepełny blok zmienia klasyfikację");
        });
        check("ZZ: cztery różne zastępstwa, partner tabelowy zablokowany, I/III–XIII i zapis",()=>
        {
            int verified=0;
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{true,false})foreach(uint seed in new uint[]{2026,2027})
            {
                var t=DemoTeams.Create();var m=new MatchSession(t.Home with {League=league},t.Away with {League=league},seed);int n=home?9:1;
                m.DeclareReplacement(new(n,2.5,1,15,false,"Sprawdzenie zasad 2026"));
                while(!m.Finished)
                {
                    var g=m.Preview(m.Heat).FirstOrDefault(x=>x.OriginalNumber==n);
                    if(g is not null)
                    {
                        string before=JsonSerializer.Serialize(m.Snapshot(),World.Json);var choices=m.ReserveChoices(n);
                        assert(JsonSerializer.Serialize(m.Snapshot(),World.Json)==before,"Podgląd ZZ zmienił stan meczu");
                        int partner=m.Preview(m.Heat).Single(x=>x.OriginalNumber!=n&&(x.Number>=9)==home).OriginalNumber;
                        assert(choices.Any(x=>x.Number==partner&&x.Kind==ReserveKind.Replacing&&!x.Legal),"Partner może zastępować ZZ");
                        assert(choices.All(x=>x.Kind!=ReserveKind.Tactical||!x.Legal),"RT za ZZ");
                        var pick=choices.First(x=>x.Kind==ReserveKind.Replacing&&x.Legal);m.Substitute(n,pick.Number,ReserveKind.Replacing);verified++;
                        m=MatchSession.Restore(JsonSerializer.Deserialize<MatchSnapshot>(JsonSerializer.Serialize(m.Snapshot(),World.Json),World.Json)!);
                    }
                    FinishSynthetic(m);
                }
                var used=m.Changes.Where(x=>x.Kind==ReserveKind.Replacing&&x.OriginalNumber==n).ToArray();
                assert(used.Length==4&&used.Select(x=>x.RiderNumber).Distinct().Count()==4,"Nie ma czterech odrębnych ZZ");
                assert(used.All(x=>x.Heat!=2&&x.Heat<=13),"ZZ poza dozwolonymi biegami");
                assert(m.Results.All(h=>h.Finishes.All(f=>f.Number!=n)),"Zawodnik ZZ wystartował");
                assert(used.All(x=>m.RiderCard(x.RiderNumber).Any(c=>c.Kind==ReserveKind.Replacing)),"Start ZZ nie trafił do karty");
            }
            Console.WriteLine("ZZ_SCHEDULED_REPLACEMENTS "+verified);
        });
        check("ZZ: legalne 5 zwykłych + 1 ZZ + 1 RT; zwykła rezerwa nie konsumuje prawa ZZ",()=>
        {
            var t=DemoTeams.Create();var m=new MatchSession(t.Home,t.Away);m.DeclareReplacement(new(9,2.5,1,15,false,"Test"));m.Substitute(9,10,ReserveKind.Replacing);
            while(m.Results.Count<13)FinishSynthetic(m);
            foreach(int n in m.Points.Keys.ToArray())m.Points[n]=0;m.Points[11]=50;m.Points[12]=40;
            m.SetNominations(true,10,13,11,12);FinishSynthetic(m);
            for(int i=0;i<m.Results.Count;i++)m.Results[i]=m.Results[i] with {Home=0,Away=5};
            assert(m.CountedStarts(10)==6&&m.ReserveStarts(10,ReserveKind.Replacing)==1,"Przygotowanie sześciu startów");
            m.Substitute(11,10,ReserveKind.Tactical);FinishSynthetic(m);
            assert(m.CountedStarts(10)==7&&m.RiderCard(10).Any(c=>c.Kind==ReserveKind.Tactical)&&m.RiderCard(10).Any(c=>c.Kind==ReserveKind.Replacing),"Odrzucony siódmy legalny start");
            var rz=new MatchSession(t.Home,t.Away);rz.DeclareReplacement(new(9,2.5,1,15,false,"Test"));rz.Substitute(9,14,ReserveKind.Ordinary);FinishSynthetic(rz);
            assert(rz.ReserveStarts(14,ReserveKind.Replacing)==0&&rz.ReserveStarts(14,ReserveKind.Ordinary)==1,"RZ liczona jako ZZ");
        });
        check("ZZ: krajowy U24, zagraniczny 8/16 i zachowanie rodzaju rezerwy w powtórce",()=>
        {
            var t=DemoTeams.Create();var entries=t.Home.Entries.ToArray();entries[7]=entries[7] with {Rider=entries[7].Rider with {Nationality="DEN",Federation="DMU"}};
            entries[0]=entries[0] with {Rider=entries[0].Rider with {Nationality="DEN",Federation="DMU"}};
            var m=new MatchSession(t.Home with {Entries=entries},t.Away);m.DeclareReplacement(new(13,2.5,1,15,false,"Test"));
            FinishSynthetic(m);FinishSynthetic(m);assert(Rejected(()=>m.Substitute(13,16,ReserveKind.Replacing)),"Zagraniczny 16 za krajowego U24 bez trzech seniorów krajowych");
            bool tested=false;
            for(uint seed=1;seed<300&&!tested;seed++)
            {
                m=new MatchSession(t.Home,t.Away,seed);m.DeclareReplacement(new(9,2.5,1,15,false,"Test"));m.Substitute(9,10,ReserveKind.Replacing);m.StartHeat();var r=m.Race!;while(r.Time<.6)r.Step();
                var victim=r.Bikes.Single(x=>x.Starter.Number==10);var attacker=r.Bikes.Single(x=>x.Starter.Number==1);
                foreach(var b in r.Bikes){b.Distance=b==victim||b==attacker?20:100+b.Gate*12;b.Lane=7;b.Speed=25;b.Heading=0;}
                victim.Lane=14;RacingSpace.ConstrainToTrack(r.Track,victim);attacker.Lane=victim.Lane-.8;attacker.Heading=.50;r.Step(attacker.Starter.Rider.Id,new(1,0));
                if(!r.NeedsRestart||victim.InjuryMatches==0||victim.Excluded)continue;
                assert(Rejected(()=>m.Substitute(9,14,ReserveKind.Ordinary,true)),"ZZ zmieniona na RZ w powtórce");
                m.RestartHeat();assert(m.Changes.Single(x=>x.OriginalNumber==9).Kind==ReserveKind.Replacing,"Powtórka nie zachowała ZZ");m.SkipHeat();
                assert(m.CountedStarts(10)==0&&m.ReserveStarts(10,ReserveKind.Replacing)==0&&m.ReserveStarts(14,ReserveKind.Replacing)==1,"Medyczne wycofanie zużyło ZZ");tested=true;
            }
            assert(tested,"Nie odtworzono medycznej powtórki ZZ");
        });
        check("Kariera ZZ: zgłoszenie, rzeczywista obsada, zapis, koszty, archiwum i odliczanie urazu",()=>
        {
            var c=Scenario();string id=c.SiClassification("player")[0].RiderId;c.State.RiderInjuries.Add(new(id,"player",3,"before","Test"));c.SelectPlayerReplacement(id);
            var preferred=c.LineupFor("player",true).Entries.Select(e=>e.Rider.Id).ToArray();(preferred[0],preferred[1])=(preferred[1],preferred[0]);
            c.SetLineup(preferred);assert(c.State.PlayerReplacementRiderId==id&&c.LineupFor("player",true).Entries[0].Rider.Id==preferred[0],"Edycja składu zgubiła status lub pozycję ZZ");
            var m=c.BeginMatch();int n=m.Home.Entries.Single(e=>e.Rider.Id==id).Number;
            assert(m.IsReplacement(n),"Brak deklaracji w meczu");m.SkipHeat();c.Checkpoint(m);
            string path=Path.Combine(root,"work/check-zz.json");CareerFiles.Save(c.State,path);c=new(CareerFiles.Load(path));m=c.BeginMatch();
            assert(m.Replacements.Single().Number==n&&m.Results.Count==1,"ZZ nie przetrwała zapisu");
            while(!m.Finished)m.SkipHeat();c.FinishPlayerMatch(m);
            assert(c.State.Matches.Single().Replacements?.Single().Number==n&&c.State.PlayerReplacementRiderId is null,"Archiwum lub wyczyszczenie deklaracji");
            assert(c.State.EngineUses.All(x=>x.RiderId!=id)&&c.Stats(id).Starts==0,"Nieobecny zużywa silnik lub dostaje starty");
            assert(c.InjuryRemaining(id)==2,"ZZ odnowiła istniejącą kontuzję");
            assert(c.State.Expenses.All(x=>!x.Id.StartsWith("pts-zz-1-")||!x.Id.EndsWith("-"+n)),"Wynagrodzenie za nieprzejechany bieg ZZ");
        });
    }
}

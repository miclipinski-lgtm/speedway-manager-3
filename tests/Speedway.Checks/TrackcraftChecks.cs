using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;

public static class TrackcraftChecks
{
    public static int Quick(string root)
    {int failures=0;Run(root,(name,action)=>{try{action();Console.WriteLine("OK "+name);}catch(Exception e){failures++;Console.Error.WriteLine("FAIL "+name+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failures;}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        var teams=DemoTeams.Create();
        RaceSimulation Ready(uint seed=91,int riders=1)
        {var r=new RaceSimulation(new(),riders==1?[new(9,teams.Home.At(9),"red")]:[new(9,teams.Home.At(9),"red"),new(1,teams.Away.At(1),"white")],seed);while(r.StartPhase!=StartPhase.Racing||r.Time<.6)r.Step(teams.Home.At(9).Id,new(0,0));return r;}
        Career Create(bool start=false)
        {
            var c=Career.Create(World.Load(Path.Combine(root,"data/world.json")),RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json")),"Test Toru","5421a0","ffd247",8_000_000);
            if(start){for(int i=0;i<8;i++){var id=c.SuggestedPurchase();if(id is null)break;c.Buy(id);}var reserve=c.FreeAgents.First(x=>x.Rider.Age(2027)<=21&&x.Rider.IsDomestic("POL"));c.Buy(reserve.Rider.Id);c.StartSeason();}return c;
        }
        check("Banda: mocny wjazd powoduje upadek, lekkie otarcie zachowuje walkę",()=>
        {
            var hard=Ready();var b=hard.Bikes[0];b.Distance=20;b.Lane=13.8;b.Speed=26;b.Heading=.42;hard.Step(b.Starter.Rider.Id,new(1,0));
            assert(hard.NeedsRestart&&b.Fell&&b.Excluded&&hard.Incidents.Count==1,"Brak wypadku / wykluczenia za twardy kontakt z bandą");
            var soft=Ready();b=soft.Bikes[0];b.Distance=20;b.Lane=13.8;b.Speed=26;b.Heading=.015;soft.Step(b.Starter.Rider.Id,new(1,0));
            assert(!b.Fell&&!soft.NeedsRestart,"Zwykłe otarcie zamieniło się w wypadek");
            int injured=0;foreach(uint seed in Enumerable.Range(1,32).Select(i=>(uint)i)){var r=Ready(seed);var p=r.Bikes[0];p.Distance=20;p.Lane=13.8;p.Speed=18+seed%14;p.Heading=.5;r.Step(p.Starter.Rider.Id,new(1,0));if(p.InjuryMatches>0){injured++;assert(p.InjuryMatches is >=2 and <=5,"Uraz poza zakresem 2–5 meczów");}}
            assert(injured<16,"Urazy nie mają losowości");
        });
        check("Brutalne wypchnięcie: wykluczony sprawca, nie automatycznie ofiara",()=>
        {
            var r=Ready(91,2);var attacker=r.Bikes[0];var victim=r.Bikes[1];
            victim.Distance=attacker.Distance=20;victim.Lane=14;victim.Speed=attacker.Speed=25;victim.Heading=0;RacingSpace.ConstrainToTrack(r.Track,victim);
            attacker.Lane=victim.Lane-.8;attacker.Heading=.50;
            r.Step(attacker.Starter.Rider.Id,new(1,0));
            assert(r.Incidents.Any(x=>x.Victim==victim.Starter.Number&&x.Culprit==attacker.Starter.Number),"Nie rozpoznano brutalnego wywiezienia");
            assert(attacker.Excluded&&!victim.Excluded,"Wykluczono ofiarę");
            if(r.NeedsRestart){r.Restart();assert(attacker.Excluded,"Sprawca wrócił do powtórki");}
        });
        check("Ostatnie okrążenie: wykluczenie i jazda do mety",()=>
        {
            var r=new RaceSimulation(new(),[new(9,teams.Home.At(9),"red"),new(1,teams.Away.At(1),"white"),new(11,teams.Home.At(11),"blue")],95);while(r.Time<.6)r.Step();foreach(var b in r.Bikes){b.Distance=r.Track.Length*3+20;b.Speed=25;b.Lane=7;}
            r.Bikes[1].Distance+=80;r.Bikes[1].Speed=8;r.Bikes[2].Distance+=40;r.Bikes[2].Speed=30;
            var culprit=r.Bikes[0];culprit.Lane=13.8;culprit.Heading=.45;r.Step(culprit.Starter.Rider.Id,new(1,0));
            assert(culprit.Excluded&&!r.Complete&&!r.NeedsRestart,"Bieg powinien trwać po wykluczeniu");
            while(!r.Complete && !r.NeedsRestart)r.Step();
            var results=r.Results();
            assert(results.Single(x=>x.Number==culprit.Starter.Number).Points==0 && results.Count(x=>x.Time.HasValue)==2,"Punkty i czasy na mecie");
        });
        check("Dosypka: lokalna burta, fizyka i zapis; ubijanie zmniejsza szprycę",()=>
        {
            var t=new TrackState();double angle=t.LocalBank(90,9),y=t.Position(90,11).Y,straight=t.Position(0,11).Y;
            t.Prepare(TrackWork.Material,TrackZone.Outside);assert(t.LocalBank(90,9)>angle&&t.Position(90,11).Y>y&&t.Position(0,11).Y==straight,"Dosypka nie zmienia lokalnej warstwy");
            t.Prepare(TrackWork.Water,TrackZone.Outside);double wet=t.RoostMass(90,11);t.Prepare(TrackWork.Compact,TrackZone.Outside);assert(t.RoostMass(90,11)<wet,"Ubijanie nie zmniejsza szprycy");
            var m=new MatchSession(teams.Home,teams.Away,2027,t);var restored=MatchSession.Restore(m.Snapshot());assert(restored.Track.MaterialDepth.Cast<double>().SequenceEqual(t.MaterialDepth.Cast<double>()),"Zgubiona dosypka w zapisie");
        });
        check("Szpryca spowalnia z tyłu i pozwala uciec na inną ścieżkę",()=>
        {
            RaceSimulation Run(double lane)
            {
                var r=Ready(92,2);r.Track.Prepare(TrackWork.Material);r.Track.Prepare(TrackWork.Water);
                var front=r.Bikes[0];var back=r.Bikes[1];front.Distance=25;back.Distance=20;front.Lane=7;back.Lane=lane;front.Speed=back.Speed=22;front.Heading=back.Heading=0;
                for(int i=0;i<12;i++)r.Step(back.Starter.Rider.Id,new(1,0));return r;
            }
            var behind=Run(7);var aside=Run(11);
            assert(behind.Bikes[1].RoostLoad>aside.Bikes[1].RoostLoad+.02&&behind.Bikes[1].RoostDeceleration>0,"Brak fizycznego wpływu stożka szprycy");
        });
        check("Doświadczenie przypisane do stadionu i tylko za przejechane okrążenia",()=>
        {
            var c=Create(true);var id=c.Squad("player").First().Rider.Id;c.PrepareBetweenMatches(TrackWork.Train,TrackZone.All);
            assert(c.TrackKnowledge(id,"player",c.HomeTrackState())>0&&c.Experience(id,"slask-swietochlowice") is null,"Doświadczenie przeniosło się na inny tor");
            var m=c.BeginMatch();m.SkipHeat();c.Checkpoint(m);int visits=c.State.TrackVisits.Count;var laps=c.State.TrackExperiences.Sum(x=>x.Laps);c.Checkpoint(m);
            assert(visits==m.Results[0].Finishes.Count(x=>x.TrackLaps>0)&&c.State.TrackVisits.Count==visits&&c.State.TrackExperiences.Sum(x=>x.Laps)==laps,"Dublowanie doświadczenia");
            var visitor=m.Results[0].Finishes.First(x=>x.Number<9);assert(visitor.SurfaceFamiliarity<.12,"Gość poznał tor w jednym biegu");
        });
        check("Pełny rynek zawiera Smektałę; klub oddaje zawodnika z legalnym zastępstwem",()=>
        {
            var c=Create();var owner=c.Contract("bartosz-smektala").ClubId;assert(c.TransferMarket.Any(x=>x.Rider.Id=="bartosz-smektala"),"Smektała niewidoczny na rynku");
            c.Buy("bartosz-smektala");assert(c.Contract("bartosz-smektala").ClubId=="player"&&Rules2026.Validate(c.LineupFor(owner,true)).Count==0,"Sprzedający został bez legalnego składu");
            assert(c.State.Contracts.Select(x=>x.RiderId).Distinct().Count()==c.State.Contracts.Count,"Podwójna własność");
            var leader=teams.Away.At(2) with {Ability=80,Nationality="DEN",Federation="DMU",BirthYear=1994};var q=Contracts.Estimate(leader,League.Klz,2027);var m=Contracts.Estimate(leader,League.M2e,2027);
            assert(q.Signing==600_000&&q.PerPoint==6000&&q.Signing==m.Signing,"Lider dostaje rabat za zejście do KLŻ");
        });
        check("Kafle zmian używają tego samego walidatora i nie zapisują próbnych zmian",()=>
        {
            var m=new MatchSession(teams.Home,teams.Away);int original=m.Preview(1).First(x=>x.OriginalNumber>=9).OriginalNumber;
            string before=JsonSerializer.Serialize(m.Snapshot(),World.Json);var choices=m.ReserveChoices(original);assert(choices.Any(x=>x.Legal&&x.Kind==ReserveKind.Ordinary)&&choices.All(x=>x.Kind!=ReserveKind.Tactical||!x.Legal),"Nielegalne RT przy równej punktacji");
            assert(before==JsonSerializer.Serialize(m.Snapshot(),World.Json),"Podgląd kafli zapisał próbną zmianę");
            m.Results.AddRange([new(1,1,5,[]),new(2,1,5,[])]);original=m.Preview(3).First(x=>x.OriginalNumber>=9).OriginalNumber;
            assert(m.ReserveChoices(original).Any(x=>x.Legal&&x.Kind==ReserveKind.Tactical),"Nie pokazano RT przy stracie 8");
        });
        check("Kontuzja wygasa po meczach klubu, nie samym przestawieniu kolejki",()=>
        {
            var c=Create(true);var first=c.BeginMatch();int number=first.Home.Entries[0].Number;string id=first.Home.At(number).Id;first.Injuries[number]=3;
            void Finish(MatchSession m){for(int i=1;i<=15;i++)m.Results.Add(new(i,3,3,[]));c.FinishPlayerMatch(m);}
            Finish(first);assert(c.InjuryRemaining(id)==3,"Nie zapisano 3 meczów");
            for(int round=1;round<=3;round++){c.State.CompletedRound=round;assert(c.InjuryRemaining(id)==4-round,"Czas wyleczył kontuzję bez meczu");Finish(c.BeginMatch());assert(c.InjuryRemaining(id)==3-round,"Rozegrany mecz nie zmniejszył przerwy");}
        });
        check("Migracja 0.7 zachowuje kadry i pieniądze bez nowej kariery",()=>
        {
            var c=Create();decimal cash=c.Cash;c.State.SimulationVersion="0.7-engines";string path=Path.Combine(root,"work/check-migration08.json");CareerFiles.Save(c.State,path);var loaded=new Career(CareerFiles.Load(path));
            assert(loaded.State.SimulationVersion==RaceSimulation.Version&&loaded.Cash==cash&&loaded.Contract("artiom-laguta").ClubId=="sparta-wroclaw","Nieudana migracja");
        });
        check("Wyjazd: tylko gospodarz przygotowuje tor, prace i zapis są jednokrotne",()=>
        {
            var c=Create(true);c.State.CompletedRound=1;var m=c.BeginMatch();var f=c.State.Fixtures.Single(x=>x.Id==c.State.ActiveFixtureId);assert(f.AwayId=="player","To nie wyjazd");
            bool rejected=false;try{c.PrepareDuringMatch(m,TrackWork.Water,TrackZone.All);}catch(InvalidOperationException){rejected=true;}assert(rejected,"Gość polał tor");
            for(int i=0;i<4;i++){m.SkipHeat();c.Checkpoint(m);}int count=m.TrackWorks.Count;c.Checkpoint(m);
            assert(count>0&&m.TrackWorks.Count==count&&m.TrackWorks.All(x=>x.AfterHeat==4),"Brak lub powielone prace gospodarza");
            assert(MatchSession.Restore(m.Snapshot()).TrackWorks.Count==count,"Zapis zgubił konserwację");
        });
        check("AI uzupełnia legalny skład po urazach krajowych, także klubu zagranicznego",()=>
        {
            var c=Create(true);var own=c.BeginMatch();for(int i=1;i<=15;i++)own.Results.Add(new(i,3,3,[]));c.FinishPlayerMatch(own);
            string id=c.State.Clubs.First(x=>x.Country=="LAT").Id;var target=c.State.Fixtures.First(x=>x.Round==1&&(x.HomeId==id||x.AwayId==id));
            foreach(var p in c.Squad(id).Where(x=>x.Rider.IsDomestic("LAT")))c.State.RiderInjuries.Add(new(p.Rider.Id,id,3,"test","test"));
            foreach(var fixture in c.State.Fixtures.Where(x=>x.Round==1&&x.Id!=target.Id&&c.State.Matches.All(m=>m.FixtureId!=x.Id)))
                c.State.Matches.Add(new(fixture.Id,teams.Home,teams.Away,[new(1,3,3,[])],[],2027,null));
            c.CompleteRound();assert(c.State.Matches.Any(x=>x.FixtureId==target.Id)&&Rules2026.Validate(c.LineupFor(id,true)).Count==0,"Zablokowany mecz po urazach krajowych");
        });
        check("Kontrola tempa na mokrej zewnętrznej i częstości wypadków",()=>
        {
            foreach(bool wet in new[]{false,true})
            {var t=new TrackState();if(wet)t.Prepare(TrackWork.Water,TrackZone.Outside);var r=new RaceSimulation(t,[new(9,teams.Home.At(9),"red"),new(1,teams.Away.At(1),"white")],2027);int steps=0;while(!r.Complete&&++steps<15000){if(r.NeedsRestart)r.Restart();r.Step();}assert(r.Complete,"Bieg się nie kończy");Console.WriteLine($"TEMPO wet={wet} "+string.Join(" / ",r.Results().Select(x=>$"{x.Number} {x.Time:0.00} {x.Status}"))+$" incidents={r.Incidents.Count} "+string.Join(" / ",r.Incidents.Select(x=>$"{x.Cause} t{x.Time:0.0} v{x.Speed:0.0} norm{x.Impact:0.0}")));assert(r.Incidents.Count==0,"AI rozbija się na standardowo polanej nawierzchni");}
        });
        check("AI zachowuje rywalizację po zmianach mokrej ścieżki",()=>
        {
            int crashes=0,heats=0;foreach(var zone in new[]{TrackZone.Inside,TrackZone.Middle,TrackZone.Outside})foreach(double rating in new[]{45d,70,92})foreach(uint seed in new uint[]{91,2027,8191})
            {
                var t=new TrackState();t.Prepare(TrackWork.Level);t.Prepare(TrackWork.Water,zone);t.Prepare(TrackWork.Water,zone);
                int[] numbers=[9,1,11,3];var starters=numbers.Select((n,i)=>new Starter(n,(n>=9?teams.Home:teams.Away).At(n) with {Ability=rating,DistanceSkill=rating},new[]{"red","white","blue","yellow"}[i])).ToArray();
                var r=new RaceSimulation(t,starters,seed);int steps=0;while(!r.Complete&&++steps<20000){if(r.NeedsRestart)r.Restart();r.Step();}assert(r.Complete,"Bieg zablokowany");crashes+=r.Incidents.Count;heats++;
            }
            Console.WriteLine($"AI_SURFACES incidents={crashes}/{heats}");assert(crashes<=3,"AI zbyt często uderza w bandę po zmianie warunków");
        });
    }
}

using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;

public static class VenueChecks
{
    public static int Quick(string root)
    {int failures=0;Run(root,(name,action)=>{try{action();Console.WriteLine("OK "+name);}catch(Exception e){failures++;Console.Error.WriteLine("FAIL "+name+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failures;}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        var teams=DemoTeams.Create();
        check("Profile stadionów pokrywają wszystkie kluby i przypisują prawdziwe barwy",()=>
        {
            var world=World.Load(Path.Combine(root,"data/world.json"));
            assert(world.Clubs.All(x=>ClubVenues.Find(x.Id) is not null),"Klub bez stadionu / barw");
            assert(ClubVenues.All.Select(x=>(x.Length,x.StraightFraction,x.Hardness,x.BendOneWidth)).Distinct().Count()==24,"Identyczne profile");
            assert(ClubVenues.Find("start-gniezno")!.Palette=="czerwono-czarne"&&ClubVenues.Find("wilki-krosno")!.Palette=="czerwono-czarno-grafitowe","Niepoprawne barwy");
            assert(ClubVenues.All.All(x=>x.SourceUrl.StartsWith("https://")&&x.Checked=="2026-10-21"),"Brak pochodzenia");
        });
        check("Geometria: zamknięty ciągły owal, właściwy obwód i szersze łuki każdego stadionu",()=>
        {
            foreach(var venue in ClubVenues.All)
            {
                var t=venue.CreateTrack();double perimeter=0;var previous=t.Position(0,t.WidthAt(0)/2,false);
                for(int i=1;i<=2000;i++){double d=t.Length*i/2000;var p=t.Position(d,t.WidthAt(d)/2,false);perimeter+=System.Numerics.Vector2.Distance(new(previous.X,previous.Z),new(p.X,p.Z));previous=p;}
                assert(Math.Abs(perimeter-t.Length)<.01,"Obwód: "+venue.ClubId);
                assert(System.Numerics.Vector3.Distance(t.Position(0,3),t.Position(t.Length,3))<.0001,"Niedomknięty owal");
                double bend=t.Straight/2+t.Arc/2;
                assert(t.WidthAt(bend)>t.WidthAt(0)&&t.Radius>20,"Brak geometrii łuku "+venue.ClubId);
                foreach(double boundary in new[]{t.Straight/2,t.Straight/2+t.Arc,t.Straight*1.5+t.Arc,t.Length-t.Straight/2})
                    assert(System.Numerics.Vector3.Distance(t.Position(boundary-.001,5,false),t.Position(boundary+.001,5,false))<.02,"Nieciągłość łuku");
            }
        });
        check("Mokre nieregularne pasy dają przyczepność, przesychają i wracają po polewaniu",()=>
        {
            var t=ClubVenues.Track("start-gniezno");var strip=t.WetStrips[0];double d=strip.Distance,l=strip.LaneFraction*t.WidthAt(d)+Math.Sin(d*.21+strip.Wave)*.42;
            var dry=TrackState.Restore(t.Snapshot());dry.WetStrips.Clear();double before=t.Sample(d,l).Moisture;
            assert(t.Grip(d,l)>dry.Grip(d,l)+.05,"Pas nie daje trakcji");
            t.Advance(600);assert(t.Sample(d,l).Moisture<before-.1&&t.WetStrips.Sum(x=>x.Strength)<.2,"Pasy nie przesychają");
            t.Prepare(TrackWork.Water,TrackZone.Outside);assert(t.WetStrips.TakeLast(2).All(x=>x.LaneFraction>2/3d),"Polewanie nie tworzy lokalnych pasów");
            var clone=TrackState.Restore(t.Snapshot());t.Prepare(TrackWork.Water,TrackZone.Middle);clone.Prepare(TrackWork.Water,TrackZone.Middle);
            assert(t.WetStrips.SequenceEqual(clone.WetStrips),"Wzór wody zależy od odczytu zapisu");
        });
        check("Koleiny: średnio dwie, jedna perturbacja na przejazd, równanie usuwa wybrane",()=>
        {
            double mean=Enumerable.Range(1,1000).Select(i=>ClubVenues.Track("start-gniezno",(uint)i).Ruts.Count).Average();
            assert(mean is >1.85 and <2.15,"Średnia kolein: "+mean);
            var r=new RaceSimulation(new(),[new(9,teams.Home.At(9),"red")],2027);while(r.Time<.6)r.Step(teams.Home.At(9).Id,new(0,0));
            r.Track.Ruts.Add(new(0,20,.5,7,.9,.025));var b=r.Bikes[0];b.Distance=19;b.Lane=7;b.Speed=20;
            r.Step(b.Starter.Rider.Id,new(0,0));assert(b.RutHits==1&&b.Speed<19.4&&Math.Abs(b.RutDisturbance)>.02,"Brak perturbacji / utraty prędkości");
            for(int i=0;i<6&&!r.NeedsRestart;i++)r.Step(b.Starter.Rider.Id,new(0,0));assert(b.RutHits==1,"Losowanie koleiny w każdej klatce");
            r.Track.Prepare(TrackWork.Level,TrackZone.Inside);assert(r.Track.Ruts.Count==1,"Równanie innej strefy usunęło koleinę");
            r.Track.Prepare(TrackWork.Level);assert(r.Track.Ruts.Count==0,"Równanie nie usunęło kolein");
        });
        check("Koleiny: wspólny próg 3% daje rzadkie upadki przy pojedynczym najechaniu",()=>
        {
            int fell=0;
            for(uint seed=1;seed<=1000;seed++)
            {
                var r=new RaceSimulation(new(),[new(9,teams.Home.At(9),"red")],seed);while(r.Time<.6)r.Step(teams.Home.At(9).Id,new(0,0));
                r.Track.Ruts.Add(new(0,20,.5,6,.9,.025));var b=r.Bikes[0];b.Distance=20;b.Lane=7;b.Speed=20;
                r.Step(b.Starter.Rider.Id,new(0,0));if(b.Fell)fell++;
            }
            Console.WriteLine($"RUT_FALLS {fell}/1000");assert(RaceSimulation.RutFallProbability==.03&&fell is >=15 and <=48,"Częstość upadków: "+fell);
        });
        check("Konserwacja obu gospodarzy: cztery serie, obie prace na całym torze, bez dublowania",()=>
        {
            var m=new MatchSession(teams.Home,teams.Away,2027,ClubVenues.Track("start-gniezno"));
            foreach(int after in new[]{4,7,10,13})
            {
                while(m.Results.Count<after)m.Results.Add(new(m.Results.Count+1,3,3,[]));
                m.EnsureSeriesMaintenance();m.EnsureSeriesMaintenance();
                assert(m.TrackWorks.Count(x=>x.AfterHeat==after)==2&&m.TrackWorks.Where(x=>x.AfterHeat==after).All(x=>x.Zone==TrackZone.All),"Brak pełnej konserwacji / dublet");
            }
            var clone=MatchSession.Restore(m.Snapshot());clone.EnsureSeriesMaintenance();assert(clone.TrackWorks.Count==8,"Powielony serwis po wznowieniu");
        });
        check("Zapis zachowuje stadion, koleiny i film wodny; następny bieg jest odtwarzalny",()=>
        {
            var m=new MatchSession(teams.Home,teams.Away,2027,ClubVenues.Track("speedway-krakow"));m.Track.Advance(37.42);
            var snapshot=JsonSerializer.Deserialize<MatchSnapshot>(JsonSerializer.Serialize(m.Snapshot(),World.Json),World.Json)!;var restored=MatchSession.Restore(snapshot);
            assert(JsonSerializer.Serialize(m.Track.Snapshot(),World.Json)==JsonSerializer.Serialize(restored.Track.Snapshot(),World.Json),"Niepełny zapis nawierzchni");
            m.SkipHeat();restored.StartHeat();while(!restored.Race!.Complete){if(restored.Race.NeedsRestart)restored.Race.Restart();restored.Race.Step();}restored.Collect();
            assert(JsonSerializer.Serialize(m.Results,World.Json)==JsonSerializer.Serialize(restored.Results,World.Json),"Oglądanie i pomijanie różnią się");
        });
        check("Obowiązkowy serwis kosztuje gospodarza 12 tys.; gość nie płaci, wznowienie nie dubluje kosztu",()=>
        {
            var c=Career.Create(World.Load(Path.Combine(root,"data/world.json")),RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json")),"Klub Testowy","5421a0","ffd247",8_000_000);
            c.State.Started=true; // Fixture/lineups below isolate accounting from squad drafting.
            foreach(var id in new[]{"player",c.State.Clubs.First(x=>x.Id!="player").Id})
            {
                bool home=id=="player";var fixture=new CareerFixture("service-"+id,1,League.Klz,id,home?"start-gniezno":"player");c.State.Fixtures.Add(fixture);c.State.ActiveFixtureId=fixture.Id;
                var m=new MatchSession(teams.Home,teams.Away);decimal before=c.Costs;
                foreach(int after in new[]{4,7,10,13})
                {
                    while(m.Results.Count<after)m.Results.Add(new(m.Results.Count+1,3,3,[]));
                    c.Checkpoint(m);c.Checkpoint(m);
                }
                assert(c.Costs-before==(home?12000:0),"Błędny koszt serwisu: "+(c.Costs-before));
                c.State.ActiveMatch=m.Snapshot();string path=Path.Combine(root,"work/check-maintenance09.json");CareerFiles.Save(c.State,path);var loaded=new Career(CareerFiles.Load(path));loaded.Checkpoint(loaded.BeginMatch());
                assert(loaded.Costs==c.Costs,"Powtórnie zapłacony serwis po wczytaniu");
            }
        });
        check("Migracja 0.8 zachowuje pieniądze, kontrakty, barwy własnego klubu i rozpoczętą geometrię",()=>
        {
            var c=Career.Create(World.Load(Path.Combine(root,"data/world.json")),RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json")),"Mój Klub","5421a0","ffd247",8_000_000);
            c.State.Started=true;
            var old=new TrackState().Snapshot();c.State.SimulationVersion="0.8-trackcraft";c.State.HomeTrack=old;c.State.ActiveFixtureId="legacy";
            // A resumed match needs its fixture to identify the AI side; real saves already contain it.
            c.State.Fixtures.Add(new("legacy",1,League.Klz,"player","start-gniezno"));
            c.State.ActiveMatch=new MatchSession(teams.Home,teams.Away,2027).Snapshot() with {SimulationVersion="0.8-trackcraft"};
            string path=Path.Combine(root,"work/check-migration09.json");CareerFiles.Save(c.State,path);var loaded=new Career(CareerFiles.Load(path));
            assert(loaded.Cash==c.Cash&&loaded.State.Contracts.SequenceEqual(c.State.Contracts)&&loaded.Player.Primary=="5421a0","Migracja zmieniła majątek / własne barwy");
            assert(loaded.HomeTrackState().BendWidth==17&&loaded.BeginMatch().Track.BendWidth==14,"Migrowano geometrię trwającego biegu");
            assert(loaded.Club("start-gniezno").Primary=="d32635"&&loaded.State.SimulationVersion==RaceSimulation.Version,"Niepoprawna wersja / barwy");
        });
        check("AI radzi sobie z geometrią wszystkich stadionów i mokrymi pasami",()=>
        {
            int incidents=0,heats=0;
            foreach(var profile in ClubVenues.All)
            {
                var fresh=DemoTeams.Create();
                var t=profile.CreateTrack();t.Prepare(TrackWork.Water,TrackZone.Outside);
                var starters=new[]{9,1,11,3}.Select((n,i)=>new Starter(n,(n>=9?fresh.Home:fresh.Away).At(n),new[]{"red","white","blue","yellow"}[i])).ToArray();
                var r=new RaceSimulation(t,starters,2027);int frames=0;
                while(!r.Complete&&++frames<25000){if(r.NeedsRestart)r.Restart();r.Step();}
                assert(r.Complete&&r.Results().All(x=>x.Status!="limit_czasu"),"Niedokończony bieg / zablokowany zawodnik: "+profile.ClubId);incidents+=r.Incidents.Count;heats++;
                Console.WriteLine($"VENUE {profile.ClubId} {t.Length}m incidents={r.Incidents.Count} "+string.Join(" / ",r.Results().Select(x=>$"{x.Time:0.0} {x.Status}")));
            }
            assert(incidents<heats/3,"AI nadmiernie wypada: "+incidents+" / "+heats);
        });
    }
}

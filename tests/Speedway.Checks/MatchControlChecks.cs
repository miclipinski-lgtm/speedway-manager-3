using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;

public static class MatchControlChecks
{
    public static int Quick(string root)
    {int failures=0;Run(root,(name,action)=>{try{action();Console.WriteLine("OK "+name);}catch(Exception e){failures++;Console.Error.WriteLine("FAIL "+name+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failures;}
    static bool Rejected(Action action){try{action();return false;}catch(InvalidOperationException){return true;}}
    static MatchSession Through(int heats,bool losingHome=false,League league=League.Klz,uint seed=2027)
    {
        var t=DemoTeams.Create();var m=new MatchSession(t.Home with {League=league},t.Away with {League=league},seed);
        for(int h=1;h<=heats;h++)
        {
            var finish=m.Preview(h).OrderBy(g=>(g.Number>=9)==losingHome).Select((g,i)=>new RaceFinish(g.Number,(g.Number>=9?m.Home:m.Away).At(g.Number).Id,i+1,3-i,false,0,60+i)).ToArray();
            m.Results.Add(new(h,finish.Where(x=>x.Number>=9).Sum(x=>x.Points),finish.Where(x=>x.Number<9).Sum(x=>x.Points),finish));
            foreach(var f in finish)m.Points[f.Number]+=f.Points;
        }
        return m;
    }
    public static MatchSession Henriksson14(bool home=false,League league=League.Klz)
    {
        var m=Through(13,home,league);var l=home?m.Home:m.Away;int first=home?9:1;
        string previousId=l.Entries[0].Rider.Id;
        l.Entries[0]=l.Entries[0] with {Rider=l.Entries[0].Rider with {Id="casper-henriksson",Name="Casper Henriksson",BirthYear=2004,Nationality="SWE",Federation="SVEMO"}};
        for(int i=0;i<m.Results.Count;i++)m.Results[i]=m.Results[i] with {Finishes=m.Results[i].Finishes.Select(f=>f.RiderId==previousId?f with {RiderId="casper-henriksson"}:f).ToArray()};
        int[] points=[5,6,7,5,3,3,2,0];for(int i=0;i<8;i++)m.Points[first+i]=points[i];
        _=m.Preview(14);return m;
    }
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        check("XIV bieg wyjazdu: RT za Henrikssona przeżywa zatwierdzenie nominacji, zapis i start",()=>
        {
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{false,true})
            {
                var m=Henriksson14(home,league);int first=home?9:1;
                m.Substitute(first,first+1,ReserveKind.Tactical);m.SetNominations(home,first,first+3,first+2,first+1);
                assert(m.Preview(14).Any(x=>x.OriginalNumber==first&&x.Number==first+1),"Nominacje usunęły RT");
                var clone=MatchSession.Restore(JsonSerializer.Deserialize<MatchSnapshot>(JsonSerializer.Serialize(m.Snapshot(),World.Json),World.Json)!);clone.StartHeat();
                assert(clone.Race!.Bikes.Any(x=>x.Starter.Number==first+1)&&clone.Race.Bikes.All(x=>x.Starter.Number!=first),"RT nie weszła do startu");
                clone.SkipHeat();assert(clone.Results[^1].Finishes.Any(x=>x.Number==first+1)&&clone.RiderCard(first+1).Any(c=>c.Kind==ReserveKind.Tactical),"RT nie weszła do programu");
            }
        });
        check("XIV: Henriksson nie zastąpi zawodnika, z którym już jest nominowany w parze",()=>
        {
            var m=Henriksson14();assert(Rejected(()=>m.Substitute(4,1,ReserveKind.Tactical)),"RT partnera tabelowego");
            m.Substitute(1,2,ReserveKind.Tactical);string before=JsonSerializer.Serialize(m.Snapshot(),World.Json);
            assert(Rejected(()=>m.SetNominations(false,2,4,3,1)),"Przyjęto nielegalne nominacje / konflikt RT");
            assert(JsonSerializer.Serialize(m.Snapshot(),World.Json)==before,"Nieudana nominacja zmieniła stan");
        });
        check("RT: granica 5/6 punktów, II/III bieg oraz obie strony we wszystkich ligach",()=>
        {
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{true,false})
            {
                var m=Through(2,home,league);int target=m.Preview(3).First(x=>(x.Number>=9)==home).OriginalNumber;
                int replacement=home?9:1;int other=home?3:5;
                m.Results.Clear();m.Results.Add(new(1,home?0:3,home?3:0,[]));m.Results.Add(new(2,home?0:2,home?2:0,[]));
                assert(Rejected(()=>m.Substitute(target,replacement,ReserveKind.Tactical)),"RT przy stracie pięciu");
                m.Results[1]=new(2,home?0:3,home?3:0,[]);m.Substitute(target,replacement,ReserveKind.Tactical);
                assert(m.Preview(3).Any(x=>x.Number==replacement),"Brak RT przy sześciu");
                assert(Rejected(()=>m.Substitute(target,other,ReserveKind.Tactical)),"Przyjęto zawodnika drugiej drużyny");
                var early=Through(1,home,league);int junior=early.Preview(2).First(x=>(x.Number>=9)==home).OriginalNumber;
                assert(Rejected(()=>early.Substitute(junior,home?16:8,ReserveKind.Tactical)),"RT w drugim biegu");
            }
        });
        check("Każdy legalny kafel RT staje się tą samą obsadą biegu, bez mutacji podglądu",()=>
        {
            int checkedChoices=0;
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{true,false})foreach(uint seed in new uint[]{2026,2027})foreach(int h in new[]{3,4,7,13,14,15})
            {
                var m=Through(Math.Min(13,h-1),home,league,seed);if(h==15){m.Results.Add(new(14,3,3,[]));}
                foreach(var gate in m.Preview(h).Where(x=>(x.Number>=9)==home))
                {
                    string before=JsonSerializer.Serialize(m.Snapshot(),World.Json);var choices=m.ReserveChoices(gate.OriginalNumber);
                    assert(before==JsonSerializer.Serialize(m.Snapshot(),World.Json),"Podgląd zapisał próbną zmianę");
                    foreach(var choice in choices.Where(x=>x.Kind==ReserveKind.Tactical&&x.Legal))
                    {var copy=MatchSession.Restore(JsonSerializer.Deserialize<MatchSnapshot>(before,World.Json)!);copy.Substitute(gate.OriginalNumber,choice.Number,choice.Kind);copy.StartHeat();assert(copy.Race!.Bikes.Count(b=>b.Starter.Number==choice.Number)==1&&copy.Race.Bikes.All(b=>b.Starter.Number!=gate.OriginalNumber),"Kafel i start mają inną obsadę");checkedChoices++;}
                }
            }
            Console.WriteLine("RT_LEGAL_CHOICES "+checkedChoices);assert(checkedChoices>100,"Zbyt małe pokrycie RT");
        });
        check("Junior: pięć zwykłych startów + jedna RT; ponowna RT i siódmy start odrzucone",()=>
        {
            var m=Through(13,true);int junior=14;
            foreach(int h in new[]{1,9})
            {
                var old=m.Results[h-1];var f=old.Finishes.First(x=>x.Number==9);
                m.Results[h-1]=old with {Finishes=old.Finishes.Select(x=>x==f?x with {Number=junior,RiderId=m.Home.At(junior).Id}:x).ToArray()};m.Changes.Add(new(h,9,junior,ReserveKind.Ordinary));
            }
            int target=m.Preview(14).First(x=>x.Number>=9).OriginalNumber;
            assert(m.CountedStarts(junior)==5&&Rejected(()=>m.Substitute(target,junior,ReserveKind.Ordinary)),"Szósty zwykły start juniora");
            m.Substitute(target,junior,ReserveKind.Tactical);m.Results.Add(new(14,3,0,[new(junior,m.Home.At(junior).Id,1,3,false,0,60)]));
            target=m.Preview(15).First(x=>x.Number>=9).OriginalNumber;
            assert(Rejected(()=>m.Substitute(target,junior,ReserveKind.Tactical))&&Rejected(()=>m.Substitute(target,junior,ReserveKind.Ordinary)),"Siódmy start / druga RT");
        });
        check("Kontuzja: najlepszy legalny junior; juniora może zastąpić także 8/16",()=>
        {
            foreach(bool home in new[]{true,false})
            {
                int first=home?9:1;var m=Through(0);m.Injuries[first]=3;m.AutoReplaceInjured();
                assert(m.Changes.Single().RiderNumber==first+5&&m.Changes.Single().Medical,"Nie wybrano najlepszego juniora za seniora");
                m=Through(1);m.Injuries[first+6]=4;m.AutoReplaceInjured();
                assert(m.Changes.Single().RiderNumber==first+7,"8/16 nie zastąpił kontuzjowanego juniora w II");
                m=Through(3);m.Injuries[first+5]=4;m.AutoReplaceInjured();
                assert(m.Changes.Any(c=>c.RiderNumber==first+6),"Drugi krajowy junior nie zastępuje kontuzjowanego w IV");
            }
        });
        check("Brak legalnego zdrowego juniora nie przekracza limitów i nie wystawia kontuzjowanego",()=>
        {
            var m=Through(0);foreach(int n in new[]{9,14,15,16})m.Injuries[n]=3;m.AutoReplaceInjured();m.StartHeat();
            assert(m.Changes.Count==0&&m.Race!.Bikes.All(x=>x.Starter.Number!=9),"Nielegalny lub chory zastępca");
        });
        check("Powtórka usuwa sprawcę z toru, a za kontuzjowaną ofiarę wpuszcza legalnego juniora",()=>
        {
            MatchSession? found=null;
            for(uint seed=1;seed<60&&found is null;seed++)
            {
                var m=Through(0,seed:seed);m.StartHeat();var r=m.Race!;while(r.Time<.6)r.Step();
                var victim=r.Bikes.Single(b=>b.Starter.Number==9);var attacker=r.Bikes.Single(b=>b.Starter.Number==1);
                foreach(var b in r.Bikes){b.Distance=b.Starter.Number==9||b.Starter.Number==1?20:100+b.Gate*12;b.Lane=7;b.Speed=25;b.Heading=0;}
                victim.Lane=14;RacingSpace.ConstrainToTrack(r.Track,victim);attacker.Lane=victim.Lane-.8;attacker.Heading=.50;
                r.Step(attacker.Starter.Rider.Id,new(1,0));
                if(!r.NeedsRestart||victim.InjuryMatches==0||victim.Excluded)continue;
                m.RestartHeat();assert(attacker.RemovedFromTrack&&attacker.Excluded,"Sprawca nadal leży na torze powtórki");
                assert(r.MedicalWithdrawals.Single().RemovedFromTrack&&r.Bikes.All(x=>x.Starter.Number!=9)&&r.Bikes.Any(x=>x.Starter.Number==14),"Nie wykonano medycznej rezerwy");
                m.SkipHeat();assert(m.CountedStarts(9)==0&&m.CountedStarts(14)==1&&m.Injuries[9]>0,"Nieprawidłowy limit startów po medycznej powtórce");found=m;
            }
            assert(found is not null,"Nie odtworzono wypadku z urazem");
        });
        check("Powtórka zawodnika RT zachowuje RT; medyczne wycofanie nie zużywa jego prawa do RT",()=>
        {
            bool tested=false;
            for(uint seed=1;seed<300&&!tested;seed++)
            {
                var m=Through(2,true,seed:seed);
                // Two 0:5 heats leave a six-point deficit even after winning the interrupted third 5:1.
                for(int i=0;i<2;i++)m.Results[i]=m.Results[i] with {Home=0,Finishes=m.Results[i].Finishes.Select(f=>f.Number>=9?f with {Points=0,Place=0,Status="W"}:f).ToArray()};
                foreach(int n in m.Points.Keys.Where(n=>n>=9).ToArray())m.Points[n]=0;
                m.Substitute(13,9,ReserveKind.Tactical);m.StartHeat();var r=m.Race!;
                while(r.Time<.6)r.Step();var victim=r.Bikes.Single(b=>b.Starter.Number==9);var attacker=r.Bikes.Single(b=>b.Starter.Number==5);
                foreach(var b in r.Bikes){b.Distance=b==victim||b==attacker?20:100+b.Gate*12;b.Lane=7;b.Speed=25;b.Heading=0;}
                victim.Lane=14;RacingSpace.ConstrainToTrack(r.Track,victim);attacker.Lane=victim.Lane-.8;attacker.Heading=.50;r.Step(attacker.Starter.Rider.Id,new(1,0));
                if(!r.NeedsRestart||victim.InjuryMatches==0||victim.Excluded)continue;
                m.RestartHeat();assert(m.Changes.Any(c=>c.Heat==3&&c.OriginalNumber==13&&c.RiderNumber==14&&c.Kind==ReserveKind.Tactical),"RT zamieniono w RZ w powtórce");
                m.SkipHeat();assert(m.CountedStarts(9)==1,"Wycofanie medyczne doliczone do limitu");
                // Injury itself correctly prevents another ride; a recovered copy isolates the unused tactical entitlement.
                m.Injuries.Remove(9);assert(m.ReserveChoices(10).Any(x=>x.Number==9&&x.Kind==ReserveKind.Tactical&&x.Legal),"Przerwana medyczna RT zużyła prawo zawodnika");tested=true;
            }
            assert(tested,"Nie odtworzono urazu zawodnika RT");
        });
        check("Na suchym i ubitym torze również istnieje lekka szpryca, także po odjęciu gazu",()=>
        {
            foreach(double moisture in new[]{0d,.25,.5,1})foreach(double compact in new[]{.4,1})
            {
                var teams=DemoTeams.Create();var t=new TrackState();for(int s=0;s<96;s++)for(int l=0;l<6;l++){t.Moisture[s,l]=moisture;t.Compaction[s,l]=compact;t.Loose[s,l]=0;}
                var r=new RaceSimulation(t,[new(9,teams.Home.At(9),"red")],2027);while(r.Time<.6)r.Step();var b=r.Bikes[0];b.Speed=20;b.Throttle=0;r.Step(b.Starter.Rider.Id,new(0,0));
                assert(b.RoostEmission>.02&&b.RoostLoad==0,"Znikająca szpryca własna / mylenie z otrzymaną");
            }
        });
        check("Mokry tor i bliskość bandy: asystent nie odcina napędu stojącego motocykla",()=>
        {
            foreach(string venue in new[]{"player","lokomotiv-daugavpils"})foreach(bool manual in new[]{true,false})foreach(double moisture in new[]{.45,.80,1.0})
            {
                var teams=DemoTeams.Create();var t=ClubVenues.Track(venue);t.Ruts.Clear();t.WetStrips.Clear();
                for(int s=0;s<96;s++)for(int l=0;l<6;l++)t.Moisture[s,l]=moisture;
                var r=new RaceSimulation(t,[new(9,teams.Home.At(9),"red")],2027);while(r.Time<.6)r.Step(teams.Home.At(9).Id,new(0,0));
                var b=r.Bikes[0];b.Distance=0;b.Speed=0;b.Heading=0;b.Lane=t.WidthAt(0)-1.1;
                for(int frame=0;frame<180;frame++)r.Step(manual?b.Starter.Rider.Id:null,manual?new(1,0):null);
                assert(b.Distance>1&&b.Speed>.8,"Motocykl utknął: manual="+manual+" water="+moisture+" speed="+b.Speed);
            }
        });
        check("Wznowienie 0.8 nie pobiera ponownie opłaty za dawne prace torowe",()=>
        {
            var c=Career.Create(World.Load(Path.Combine(root,"data/world.json")),RosterRegistry.Load(Path.Combine(root,"data/rosters-2026.json")),"Sprawdzenie Zapisu","5421a0","ffd247",8_000_000);
            var teams=DemoTeams.Create();var m=new MatchSession(teams.Home,teams.Away);for(int i=1;i<=13;i++)m.Results.Add(new(i,3,3,[]));
            foreach(int after in new[]{4,7,10,13}){m.TrackWorks.Add(new(after,TrackWork.Level,TrackZone.All));m.TrackWorks.Add(new(after,TrackWork.Water,TrackZone.All));}
            c.State.Started=true;c.State.Fixtures.Add(new("legacy-fees",1,League.Klz,"player","start-gniezno"));c.State.ActiveFixtureId="legacy-fees";
            c.Expense("old-work-paid","Historyczne opłacone prace",12000);decimal costs=c.Costs,cash=c.Cash;c.Checkpoint(m);c.Checkpoint(m);
            assert(c.Costs==costs&&c.Cash==cash,"Aktualizacja ponownie naliczyła serwis 0.8");
        });
    }
}

using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;

public static class MeetingManagementChecks
{
    public static int Quick(string root)
    {int failed=0;Run(root,(n,a)=>{try{a();Console.WriteLine("OK "+n);}catch(Exception e){failed++;Console.Error.WriteLine("FAIL "+n+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failed;}
    static bool Rejected(Action a){try{a();return false;}catch(InvalidOperationException){return true;}}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        check("AI: Musielak 3,2,3 protected from tactical reserves in 6 and 15",()=>{
            var t=DemoTeams.Create();
            foreach(int heat in new[]{6,15}){
                var m=new MatchSession(t.Home,t.Away){AiAway=true};
                for(int i=1;i<heat;i++){
                    int p=i==9?2:3;
                    RaceFinish[] f=i is 1 or 9 or 11?[new RaceFinish(1,t.Away.At(1).Id,4-p,p,false,0,60)]:[];
                    m.Results.Add(new(i,6-p,p,f));m.Points[1]+=f.Length*p;
                }
                m.Points[4]=7;
                assert(m.Preview(heat).Any(g=>g.Number==1),"Missing scheduled rider");
                m.ManageAiTeams();
                assert(!m.Changes.Any(c=>c.OriginalNumber==1),"Replaced the leader");
            }
        });
        check("AI zachowuje RT w biegach 1–3 i daje zawodnikowi pierwszy start w biegu 4",()=>
        {
            for(int heat=1;heat<=4;heat++)
            {
                var teams=DemoTeams.Create();
                var match=new MatchSession(teams.Home,teams.Away){AiHome=true};
                for(int n=1;n<heat;n++)match.Results.Add(new(n,0,5,[]));
                match.ManageAiTeams();
                assert(match.Changes.All(c=>c.Kind!=ReserveKind.Tactical),"Przedwczesna RT w biegu "+heat);
            }
        });
        check("Przed meczem: limit 50% obejmuje ustawienie, mokre pasy, dodatkową wodę i stare zapisy",()=>
        {
            void AtMost50(TrackState t)
            {
                assert(t.Moisture.Cast<double>().Max()<=.50,"Komórka toru przekracza 50%");
                for(int s=0;s<96;s++)for(int l=0;l<12;l++)assert(t.Sample(s*t.Length/96,t.WidthAt(s*t.Length/96)*(l+.5)/12).Moisture<=.5000000001,"Mokry pas przekracza 50%");
            }
            var c=ReplacementChecks.Scenario();decimal cash=c.Cash;
            assert(Rejected(()=>c.SetPrematchMoisture(.50001))&&Rejected(()=>c.SetPrematchMoisture(double.NaN))&&c.Cash==cash,"Niedozwolone przygotowanie przyjęte");
            var t=ClubVenues.Track("player");assert(Rejected(()=>t.ResetMeetingMoisture(.51)),"Obejście granicy przez model toru");
            foreach(double target in new[]{.27,.42,.50}){t.ResetMeetingMoisture(target);AtMost50(t);}
            c.SetPrematchMoisture(.50);c.PrepareBetweenMatches(TrackWork.Water,TrackZone.All);AtMost50(c.HomeTrackState());
            c.State.PrematchMoisture=.62;c.State.HomePreparedFor="zz-1";
            for(int s=0;s<96;s++)for(int l=0;l<6;l++)t.Moisture[s,l]=.90;
            t.AddWetStrips(TrackZone.All,3,.1);c.State.HomeTrack=t.Snapshot();c.State.SimulationVersion="0.11-meeting-management";
            string path=Path.Combine(root,"work/check-prematch-limit.json");CareerFiles.Save(c.State,path);decimal before=c.Cash;int contracts=c.State.Contracts.Count;
            c=new(CareerFiles.Load(path));assert(c.State.PrematchMoisture==.50&&c.Cash==before&&c.State.Contracts.Count==contracts,"Migracja zmieniła majątek lub nie ograniczyła celu");AtMost50(c.HomeTrackState());
            var teams=DemoTeams.Create();var fresh=new MatchSession(teams.Home,teams.Away,2027,t);var snapshot=fresh.Snapshot();AtMost50(MatchSession.Restore(snapshot).Track);
            fresh.StartHeat();AtMost50(fresh.Track);
            var ongoing=MatchSession.Restore(snapshot with {Results=Enumerable.Range(1,4).Select(h=>new HeatResult(h,3,3,[])).ToArray()});
            ongoing.Prepare(TrackWork.Water,TrackZone.Outside);assert(ongoing.Track.ZoneMoisture(TrackZone.Outside)>.50,"Limit przedmeczowy błędnie ogranicza prace w trakcie meczu");
        });
        check("Woda: cztery serwisy przywracają wzorzec zamiast kumulować wilgoć; zapis zachowuje cel",()=>
        {
            var t=DemoTeams.Create();var track=ClubVenues.Track("player");track.ResetMeetingMoisture(.42);var m=new MatchSession(t.Home,t.Away,2027,track);double target=track.AverageMoisture;
            foreach(int after in new[]{4,7,10,13})
            {
                m.Track.RestoreWeather(null); // This regression isolates standard watering in dry, neutral weather.
                m.Track.Advance(240);double dry=m.Track.AverageMoisture;assert(dry<target-.035,"Brak przesychania przez serię");
                while(m.Results.Count<after)m.Results.Add(new(m.Results.Count+1,3,3,[]));m.EnsureSeriesMaintenance();
                assert(Math.Abs(m.Track.AverageMoisture-target)<.000001,"Standard dolał wody ponad przygotowany cel");
                assert(m.Track.WetStrips.Count<=2,"Kumulacja mokrych pasów");
                string json=JsonSerializer.Serialize(m.Snapshot(),World.Json);m=MatchSession.Restore(JsonSerializer.Deserialize<MatchSnapshot>(json,World.Json)!);
                assert(m.Track.Snapshot().ServiceMoisture!.SequenceEqual(track.Snapshot().ServiceMoisture!),"Zapis utracił wzorzec");
            }
            assert(m.TrackWorks.Count==8,"Nieprawidłowa liczba prac");
        });
        check("Woda: dodatkowa strefa pozostaje strategią, standard nie dolewa ponad cel",()=>
        {
            var track=ClubVenues.Track("player");track.ResetMeetingMoisture(.42);track.Prepare(TrackWork.Water,TrackZone.Outside);
            double wet=track.ZoneMoisture(TrackZone.Outside);track.ServiceWater();
            assert(Math.Abs(track.ZoneMoisture(TrackZone.Outside)-wet)<.000001&&wet>.55,"Serwis powiększył lub magicznie osuszył dodatkowe polewanie");
            double loose=track.Loose[0,2],outside=track.Loose[0,3],water=track.Moisture[0,2];
            for(int i=0;i<200;i++)track.Passage(0,track.WidthAt(0)*2.5/6);
            assert(track.Loose[0,2]<loose&&track.Loose[0,3]>outside&&track.Moisture[0,2]<water-.02,"Przejazdy nie odsypują i nie suszą ścieżki");
        });
        check("Nowy domowy mecz nie dziedziczy przelania; przygotowanie przed startem, blokada gościa",()=>
        {
            var c=ReplacementChecks.Scenario();var old=ClubVenues.Track("player");for(int s=0;s<96;s++)for(int l=0;l<6;l++)old.Moisture[s,l]=.99;
            old.Prepare(TrackWork.Material,TrackZone.Outside);double depth=old.MaterialDepth.Cast<double>().Average();c.State.HomeTrack=old.Snapshot();
            assert(c.HomeTrackState().AverageMoisture<.43&&Math.Abs(c.HomeTrackState().MaterialDepth.Cast<double>().Average()-depth)<1e-9,"Dziedziczenie wody lub utrata materiału");
            c.SetPrematchMoisture(.50);var m=c.BeginMatch();assert(m.Track.AverageMoisture>.49&&m.Track.AverageMoisture<=.50,"Brak ustawienia przed meczem");
            c.SetPrematchMoisture(.27,m);assert(m.Track.AverageMoisture<.28,"Nie można poprawić toru przed pierwszym startem");
            m.StartHeat();assert(Rejected(()=>c.SetPrematchMoisture(.42,m)),"Przygotowanie w trakcie jazdy");m.SkipHeat();
            assert(Rejected(()=>c.SetPrematchMoisture(.42,m)),"Przygotowanie po rozpoczęciu meczu");
            // A separate completed fixture isolates between-meeting weather from race results and money.
            var t=DemoTeams.Create();c.State.Matches.Add(new("zz-1",t.Home,t.Away,[],[],2027,null));c.State.ActiveFixtureId=null;c.State.ActiveMatch=null;c.State.HomePreparedFor=null;c.State.PrematchMoisture=.42;c.State.CompletedRound=1;
            var over=old.Snapshot();c.State.HomeTrack=over;assert(c.HomeTrackState().AverageMoisture<.43,"Nowy cykl pozostawił przelany tor");
            m=c.BeginMatch();assert(c.State.Fixtures.Single(f=>f.Id==c.State.ActiveFixtureId).AwayId=="player","Nie wybrano wyjazdu");
            assert(Rejected(()=>c.SetPrematchMoisture(.50,m)),"Gość przygotował tor gospodarza");
        });
        check("AI: RT przy stracie co najmniej sześciu, najmocniejszy legalny kolega, wszystkie ligi i strony",()=>
        {
            foreach(var league in Enum.GetValues<League>())foreach(bool home in new[]{true,false})
            {
                var m=MatchControlChecks.Henriksson14(home,league);m.AiHome=home;m.AiAway=!home;int first=home?9:1;m.ManageAiTeams();
                assert(m.Changes.Any(c=>c.Kind==ReserveKind.Tactical&&c.OriginalNumber==first+3&&c.RiderNumber==first+1),"AI nie wstawiła najlepszego legalnego seniora");
                assert(m.Changes.All(c=>(c.OriginalNumber>=9)==home),"AI zmieniła skład człowieka");
                var restored=MatchSession.Restore(m.Snapshot());m.StartHeat();assert(m.Race!.Bikes.Any(b=>b.Starter.Number==first+1)&&m.Race.Bikes.All(b=>b.Starter.Number!=first+3),"Inna obsada na torze");
                m.SkipHeat();restored.SkipHeat();assert(JsonSerializer.Serialize(m.Results,World.Json)==JsonSerializer.Serialize(restored.Results,World.Json),"AI: inny bieg po zapisie / pominięciu");
                var five=MatchControlChecks.Henriksson14(home,league);five.AiHome=home;five.AiAway=!home;
                for(int i=0;i<five.Results.Count;i++)five.Results[i]=five.Results[i] with {Home=3,Away=3};five.Results[^1]=five.Results[^1] with {Home=home?0:5,Away=home?5:0};five.ManageAiTeams();
                assert(five.Changes.All(c=>c.Kind!=ReserveKind.Tactical),"AI użyła RT przy pięciu punktach straty");
            }
        });
        check("AI: mocniejszy junior z 8/16 jako legalna RZ, bez dublowania pary",()=>
        {
            foreach(bool home in new[]{true,false})
            {
                var t=DemoTeams.Create();var l=home?t.Home:t.Away;l.Entries[7]=l.Entries[7] with {Rider=l.Entries[7].Rider with {Ability=85,StartSkill=85,DistanceSkill=85}};
                var m=new MatchSession(t.Home,t.Away){AiHome=home,AiAway=!home};m.ManageAiTeams();int reserve=home?16:8;
                assert(m.Changes.Count==1&&m.Changes[0].Kind==ReserveKind.Ordinary&&m.Changes[0].RiderNumber==reserve,"AI nie korzysta z lepszej RZ");
                assert(m.Preview(1).Select(g=>g.Number).Distinct().Count()==4,"AI zdublowała zawodnika");m.StartHeat();assert(m.Race!.Bikes.Any(b=>b.Starter.Number==reserve),"RZ AI nie startuje");
            }
        });
        check("RT za U24: wspólny limit drużyny w M2E/KLŻ obejmuje obie zmiany tego samego biegu",()=>
        {
            foreach(var league in Enum.GetValues<League>())
            {
                var t=DemoTeams.Create();t.Home.Entries[3]=t.Home.Entries[3] with {Rider=t.Home.Entries[3].Rider with {BirthYear=2004}};
                var m=new MatchSession(t.Home with {League=league},t.Away with {League=league});m.Results.Add(new(1,0,5,[]));m.Results.Add(new(2,0,5,[]));
                m.Substitute(12,9,ReserveKind.Tactical);bool rejected=Rejected(()=>m.Substitute(13,11,ReserveKind.Tactical));
                assert(rejected==(league!=League.Pgee),"Niewłaściwy limit ligowy / pominięta równoczesna RT");
            }
        });
    }
}

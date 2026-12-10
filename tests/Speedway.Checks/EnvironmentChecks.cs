using Speedway.Core;
using System.Text.Json;
namespace Speedway.Checks;
public static class EnvironmentChecks
{
    public static int Quick(string root)
    {int failures=0;Run(root,(n,a)=>{try{a();Console.WriteLine("OK "+n);}catch(Exception e){failures++;Console.Error.WriteLine("FAIL "+n+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failures;}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        check("Pogoda: powtarzalność ziarna, różne mecze i płynna zmiana w trakcie biegu",()=>
        {
            var w=new RaceWeather(2027);var clone=new RaceWeather(2027);bool changed=false;
            for(int i=0;i<600;i++){var before=w.Current;w.Advance(1);clone.Advance(1);assert(w.Current==clone.Current,"Niedeterministyczna pogoda");assert(Math.Abs(w.Current.Rain-before.Rain)<.04,"Skok opadu w sekundę");changed|=Math.Abs(w.Current.Cloud-w.At(0).Cloud)>.1;}
            assert(changed&&w.Current!=new RaceWeather(2028,600).Current,"Warunki nie zmieniają się między meczami");
        });
        check("Deszcz nawilża, słońce i wiatr przyspieszają przesychanie",()=>
        {
            uint rainy=Enumerable.Range(1,10000).Select(x=>(uint)x).First(x=>new RaceWeather(x).At(0).Rain>1&&new RaceWeather(x).At(120).Rain>1);
            uint dry=Enumerable.Range(1,10000).Select(x=>(uint)x).First(x=>new RaceWeather(x).At(0).Rain==0&&new RaceWeather(x).At(120).Rain==0);
            var a=ClubVenues.Track("player");a.ResetMeetingMoisture(.42,false);var b=TrackState.Restore(a.Snapshot());a.ConfigureWeather(rainy);b.ConfigureWeather(dry);
            for(int i=0;i<120;i++){a.Advance(1);b.Advance(1);}
            assert(a.AverageMoisture>b.AverageMoisture+.025,"Opad nie zmienia nawierzchni");
            assert(new WeatherFrame(28,.1,0,7,0,.4).Evaporation>new WeatherFrame(14,.9,0,1,0,.8).Evaporation,"Brak wpływu pogody na parowanie");
            Console.WriteLine($"WEATHER_WATER rain={a.AverageMoisture:0.000} dry={b.AverageMoisture:0.000}");
        });
        check("Nawierzchnia: bronowanie otwiera warstwę, ubijanie ją zamyka; podłoże przechowuje wodę",()=>
        {
            var a=new TrackState();a.Prepare(TrackWork.Water);var b=TrackState.Restore(a.Snapshot());a.Prepare(TrackWork.Harrow);b.Prepare(TrackWork.Compact);
            for(int i=0;i<120;i++){a.Advance(1);b.Advance(1);}
            assert(a.SubsurfaceMoisture.Cast<double>().Average()>b.SubsurfaceMoisture.Cast<double>().Average(),"Bronowanie nie zmienia przenikania wody");
            assert(a.Compaction.Cast<double>().Average()<b.Compaction.Cast<double>().Average()&&a.Loose.Cast<double>().Average()>b.Loose.Cast<double>().Average(),"Brak reakcji warstwy na pracę");
            var wet=TrackState.Restore(a.Snapshot());assert(wet.Material==a.Material&&wet.SubsurfaceMoisture.Cast<double>().SequenceEqual(a.SubsurfaceMoisture.Cast<double>()),"Utrata materiału/podłoża w zapisie");
        });
        check("Niższe ligi: większa lokalna zmienność toru, zachowane rozmiary i 10% urazów",()=>
        {
            var top=ClubVenues.Track("ks-torun");var mid=ClubVenues.Track("wilki-krosno");var low=ClubVenues.Track("start-gniezno");
            assert(top.AverageRoughness<mid.AverageRoughness&&mid.AverageRoughness<low.AverageRoughness,"Brak trudniejszych warunków niższych lig");
            assert(low.Roughness.Cast<double>().Max()>low.Roughness.Cast<double>().Min()+.05,"Jednolity tor KLŻ");
            assert(ClubVenues.All.All(v=>v.CreateTrack().Material.ClayFraction is >=.10 and <=.15),"Niepoprawny model mieszanki");
            assert(low.Length==348&&RaceSimulation.InjuryProbability==.10,"Zmiana geometrii lub ryzyka urazu");
        });
        check("Zapis: pogoda, podłoże i zegar dają identyczny dalszy stan",()=>
        {
            var a=ClubVenues.Track("start-gniezno");a.ResetMeetingMoisture(.50);a.ConfigureWeather(119);
            for(int i=0;i<151;i++)a.Advance(1.0/60);
            var b=TrackState.Restore(JsonSerializer.Deserialize<TrackSnapshot>(JsonSerializer.Serialize(a.Snapshot(),World.Json),World.Json)!);
            for(int i=0;i<1000;i++){a.Advance(1.0/60);b.Advance(1.0/60);}
            assert(JsonSerializer.Serialize(a.Snapshot(),World.Json)==JsonSerializer.Serialize(b.Snapshot(),World.Json),"Wznowienie zmieniło stan środowiska");
            a.ResetMeetingMoisture(.42);assert(a.Weather is null&&a.SubsurfaceMoisture.Cast<double>().All(x=>x==.42),"Nowy mecz odziedziczył pogodę lub wodę");
        });
        check("Telemetria: pełny obrys, brak dublowania drobnych zmian i wykluczenie par klubowych",()=>
        {
            var teams=DemoTeams.Create();RaceSimulation Scenario(bool teammates)=>new(new TrackState(),[new(9,teams.Home.At(9),"red"),new(teammates?10:1,teammates?teams.Home.At(10):teams.Away.At(1),"blue")],2027);
            void Place(RaceSimulation r,double a,double b){r.Bikes[0].Distance=a;r.Bikes[1].Distance=b;foreach(var x in r.Bikes){x.Speed=0;x.Lane=x.Gate==0?3:9;}r.Step();}
            var r=Scenario(false);while(r.Time<1)r.Step();Place(r,220,225);Place(r,227,225);assert(r.Passes.Count==0,"Wystarczyło wysunięcie przedniego koła");Place(r,230,225);
            for(int i=0;i<10;i++)Place(r,230+i*.01,225);
            assert(r.Passes.Count==1&&r.Passes[0].Attacker==9&&r.Passes[0].Line=="wewnętrzna","Błędne lub zdublowane wyprzedzenie");
            var mates=Scenario(true);while(mates.Time<1)mates.Step();Place(mates,220,225);Place(mates,230,225);assert(mates.Passes.Count==0,"Policzono partnerów klubowych");
            string json=JsonSerializer.Serialize(r.ExportTelemetry(),World.Json);var copy=JsonSerializer.Deserialize<RaceTelemetryExport>(json,World.Json)!;
            assert(copy.Passes.Length==1&&copy.Frames.Length>0&&copy.InitialTrack.Weather is null&&copy.Version==RaceSimulation.Version&&copy.Starters.Length==2&&copy.Controls.Length>0,"Niekompletny eksport do kalibracji");
        });
        check("Oglądanie i pominięcie: identyczny wynik, mijanki i pogoda po wczytaniu",()=>
        {
            var teams=DemoTeams.Create();var a=new MatchSession(teams.Home,teams.Away,119,ClubVenues.Track("start-gniezno"));var b=MatchSession.Restore(a.Snapshot());a.StartHeat();
            for(int i=0;i<600&&!a.Race!.Complete&&!a.Race.NeedsRestart;i++)a.Race.Step();a.SkipHeat();b.SkipHeat();
            assert(JsonSerializer.Serialize(a.Results,World.Json)==JsonSerializer.Serialize(b.Results,World.Json),"Tryb oglądania zmienia wynik/mijanki");
            assert(JsonSerializer.Serialize(a.Track.Snapshot(),World.Json)==JsonSerializer.Serialize(b.Track.Snapshot(),World.Json),"Tryb oglądania zmienia tor/pogodę");
        });
    }
}

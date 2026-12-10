using Speedway.Core;
namespace Speedway.Checks;

public static class IncidentBalanceChecks
{
    public static int Quick(string root)
    {int failed=0;Run(root,(n,a)=>{try{a();Console.WriteLine("OK "+n);}catch(Exception e){failed++;Console.Error.WriteLine("FAIL "+n+": "+e);}},(v,m)=>{if(!v)throw new Exception(m);});return failed;}
    public static void Run(string root,Action<string,Action> check,Action<bool,string> assert)
    {
        var t=DemoTeams.Create();
        RaceSimulation Ready(uint seed,bool pair=false)
        {
            var r=new RaceSimulation(new(),pair?[new(9,t.Home.At(9),"red"),new(1,t.Away.At(1),"white")]:[new(9,t.Home.At(9),"red")],seed);
            while(r.Time<.6)r.Step(t.Home.At(9).Id,new(0,0));return r;
        }
        check("Banda: otarcia 0–19 stopni przy 18–32 m/s nie powodują automatycznego upadku",()=>
        {
            foreach(double speed in new[]{18.0,22,26,30,32})foreach(double degrees in new[]{0.0,3,8,12,16,19})
            {
                var r=Ready(71);var b=r.Bikes[0];b.Distance=20;b.Speed=speed;b.Heading=degrees*Math.PI/180;b.Lane=14;
                r.Step(b.Starter.Rider.Id,new(1,0));
                assert(!r.NeedsRestart&&!b.Fell&&b.InjuryMatches==0,$"Otarcie {speed} m/s, {degrees}°");
                assert(RacingSpace.LaneBounds(r.Track,b).Max<=r.Track.WidthAt(b.Distance)+.001,"Model wyszedł za bandę");
                assert(b.Speed>speed-1,"Otarcie nadmiernie zahamowało motocykl");
            }
            var clean=Ready(72);var grazing=Ready(72);
            foreach(var r in new[]{clean,grazing}){r.Bikes[0].Distance=20;r.Bikes[0].Speed=25;r.Bikes[0].Heading=.12;r.Bikes[0].Lane=r==clean?7:14;r.Step(r.Bikes[0].Starter.Rider.Id,new(1,0));}
            assert(grazing.Bikes[0].Speed<clean.Bikes[0].Speed,"Lekkie otarcie nie zabrało energii");
            var rub=Ready(75);var rider=rub.Bikes[0];rider.Distance=5;rider.Speed=25;rider.Heading=.15;rider.Lane=14;
            for(int frame=0;frame<45;frame++)rub.Step(rider.Starter.Rider.Id,new(1,0));
            assert(!rider.Fell&&!rub.NeedsRestart&&rider.Distance>20,"Dłuższe otarcie przerwało jazdę");
        });
        check("Banda: duża składowa boczna i rzeczywisty kontakt nadal powodują upadek",()=>
        {
            foreach(double speed in new[]{22.0,26,30})
            {
                var hard=Ready(73);var b=hard.Bikes[0];b.Distance=20;b.Speed=speed;b.Heading=.55;b.Lane=14;hard.Step(b.Starter.Rider.Id,new(1,0));
                assert(hard.NeedsRestart&&b.Fell&&b.Excluded,"Silne uderzenie pominięte");
                var safe=Ready(74);b=safe.Bikes[0];b.Distance=20;b.Speed=speed;b.Heading=.55;b.Lane=8;safe.Step(b.Starter.Rider.Id,new(1,0));
                assert(!b.Fell,"Sam kąt jazdy bez kontaktu z bandą wywołał upadek");
            }
        });
        check("Kontakt przy bandzie: łagodne wypychanie jest walką; brutalne boczne uderzenie wyklucza sprawcę",()=>
        {
            foreach(double heading in new[]{.15,.25,.50})
            {
                var r=Ready(91,true);var a=r.Bikes[0];var b=r.Bikes[1];a.Distance=b.Distance=20;a.Speed=b.Speed=25;b.Heading=0;b.Lane=14;RacingSpace.ConstrainToTrack(r.Track,b);a.Lane=b.Lane-.8;a.Heading=heading;
                r.Step(a.Starter.Rider.Id,new(1,0));
                if(heading<.5)assert(r.Incidents.Count==0&&!a.Fell&&!b.Fell,"Zwykłe wywożenie wywołało wypadek");
                else assert(r.Incidents.Any(x=>x.Culprit==a.Starter.Number&&x.Victim==b.Starter.Number)&&a.Excluded&&!b.Excluded,"Brutalny atak nie został rozpoznany");
            }
        });
        check("Kontuzje: około 10% upadków przy różnej sile, pozostałe bez urazu",()=>
        {
            assert(RaceSimulation.InjuryProbability==.10,"Zmienione założenie 10%");
            foreach(double speed in new[]{22.0,32})
            {
                int falls=0,injuries=0;
                for(uint seed=1;seed<=1000;seed++)
                {
                    var r=Ready(seed);var b=r.Bikes[0];b.Distance=20;b.Speed=speed;b.Heading=.6;b.Lane=14;r.Step(b.Starter.Rider.Id,new(1,0));
                    if(!b.Fell)continue;falls++;
                    if(b.InjuryMatches>0){injuries++;assert(b.InjuryMatches is >=2 and <=5,"Długość urazu poza 2–5 meczów");}
                    else assert(b.InjuryDays==0,"Dni kontuzji mimo braku urazu");
                }
                Console.WriteLine($"INJURY_RATE speed={speed} falls={falls} injuries={injuries}");
                assert(falls==1000&&injuries is >=65 and <=135,"Ryzyko kontuzji odbiega od 10%");
            }
        });
    }
}

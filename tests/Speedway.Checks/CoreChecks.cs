using System.Text.Json;
using Speedway.Core;

namespace Speedway.Checks;

public static class CoreChecks
{
public static int Run(string root,bool raceOnly=false)
{
int failed=0;
int passed=0;
void Check(string name,Action run)
{
    try{run();passed++;Console.WriteLine("OK  "+name);}
    catch(Exception e){Console.Error.WriteLine("FAIL "+name+": "+e.Message);failed++;}
}
void Assert(bool condition,string message="Warunek niespełniony") {if(!condition)throw new Exception(message);}
var teams=DemoTeams.Create();
Check("Riding styles: line, surface, venue and cap",()=>{
    var a=RidingStyle.For("first");
    Assert(a==RidingStyle.For("first")&&a!=RidingStyle.For("second"));
    Assert(a.Multiplier(.2,.6,.4)==1);
    Assert(a.Multiplier(.9,.6,.4)>1 && a.Multiplier(.2,.1,.4)>1 && a.Multiplier(.2,.6,.95)>1);
    Assert(new RidingStyle(1,1,1,.008).Multiplier(1,0,1)==1.024);
    var c=new Career(new CareerState());
    var before=c.StyleAt("first","track",true);
    c.State.TrackExperiences.Add(new("first","track",100,.5,[]));
    Assert(c.StyleAt("first","track",true).Outside>before.Outside);
    Assert(c.StyleAt("first","other",true)==before);
});
Check("Legalne pełne składy KLŻ",()=>Assert(Rules2026.Validate(teams.Home).Count==0&&Rules2026.Validate(teams.Away).Count==0));
Check("Wiek rocznikowy w karierze 2027",()=>Assert(teams.Home.At(13).Age(2027)==23));
Check("Granica U24 2003/2002",()=>
{
    var entries=teams.Home.Entries.Select(x=>x with {Rider=x.Rider with {BirthYear=x.Number==13?2003:x.Rider.BirthYear}}).ToArray();
    Assert(!Rules2026.Validate(teams.Home with {Entries=entries}).Any(x=>x.Code=="u24"));
    entries[4]=entries[4] with {Rider=entries[4].Rider with {BirthYear=2002}};
    Assert(Rules2026.Validate(teams.Home with {Entries=entries}).Any(x=>x.Code=="u24"));
});
Check("Polski paszport bez właściwej federacji nie spełnia limitu",()=>
{
    var entries=teams.Home.Entries.Select(x=>x with {Rider=x.Rider with {Federation=x.Rider.Nationality=="POL"?"SVEMO":x.Rider.Federation}}).ToArray();
    Assert(Rules2026.Validate(teams.Home with {Entries=entries}).Any(x=>x.Code=="domestic"));
});
Check("Brak daty nie staje się uprawnieniem",()=>
{
    var entries=teams.Home.Entries.ToArray();entries[0]=entries[0] with {Rider=entries[0].Rider with {BirthYear=null}};
    Assert(Rules2026.Validate(teams.Home with {Entries=entries}).Any(x=>x.Code=="identity"));
});
Check("Junior zagraniczny: różnica PGEE / M2E",()=>
{
    var entries=teams.Home.Entries.ToArray();entries[5]=entries[5] with {Rider=entries[5].Rider with {Nationality="SWE",Federation="SVEMO"}};
    Assert(Rules2026.Validate(teams.Home with {League=League.Pgee,Entries=entries}).Count==0);
    Assert(Rules2026.Validate(teams.Home with {League=League.M2e,Entries=entries}).Any(x=>x.Code=="junior"));
});
Check("Rezerwa taktyczna: pięć/sześć punktów i bieg II/III",()=>
{
    Assert(!Rules2026.CanUseTactical(3,5,false));Assert(!Rules2026.CanUseTactical(2,6,false));
    Assert(Rules2026.CanUseTactical(3,6,false));Assert(!Rules2026.CanUseTactical(3,6,true));
});
Check("Zagraniczny 8/16: limit krajowych PGEE i M2E",()=>
{
    var entries=teams.Home.Entries.ToArray();entries[0]=entries[0] with {Rider=entries[0].Rider with {Nationality="SWE",Federation="SVEMO"}};
    var lineup=teams.Home with {Entries=entries};
    Assert(!Rules2026.ForeignReserveForDomesticU24(lineup with {League=League.Pgee}));
    Assert(!Rules2026.ForeignReserveForDomesticU24(lineup with {League=League.M2e}));
    Assert(Rules2026.ForeignReserveForDomesticU24(teams.Home with {League=League.Pgee}));
    Assert(Rules2026.ForeignReserveForDomesticU24(teams.Home with {League=League.M2e}));
});
Check("Tabela biegowa zgodna z przepisaną dokumentacją, oba zestawy",()=>
{
    using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"tests/Speedway.Checks/Fixtures/heat-schedule.json")));
    foreach(var set in doc.RootElement.GetProperty("sets").EnumerateArray())
        foreach(var heat in set.GetProperty("heats").EnumerateArray())
        {
            var actual=Schedule.Heat(heat.GetProperty("heat").GetInt32(),set.GetProperty("id").GetInt32());
            int index=0;
            foreach(var gate in heat.GetProperty("gates").EnumerateArray())
            {
                int? expected=gate.GetProperty("rider_number").ValueKind==JsonValueKind.Null?null:gate.GetProperty("rider_number").GetInt32();
                Assert(actual.Gates[index].RiderNumber==expected);Assert(actual.Gates[index].Helmet==gate.GetProperty("helmet").GetString());index++;
            }
        }
});
Check("Import: sześć sezonów ligowych, źródła i sumy punktów",()=>
{
    var world=World.Load(Path.Combine(root,"data/world.json"));
    Assert(world.Observations.Length==463);Assert(world.Clubs.Count(c=>c.League2026 is not null)==23);
    Assert(world.Observations.All(x=>x.SourceUrl.StartsWith("https://")&&x.Retrieved=="2026-10-20"));
    Assert(world.Observations.GroupBy(x=>(x.League,x.Season)).Count()==6);
});
Check("Estymacja cen nie jest oznaczona jako dane kontraktowe",()=>
{
    var rider=teams.Home.At(13);var quote=Contracts.Estimate(rider,League.Klz,2027);
    Assert(quote.Evidence.Contains("Szacunek"));Assert(quote.Forecast(100)>quote.Forecast(50));
    Assert(Contracts.Estimate(rider,League.Pgee,2027).Signing>quote.Signing);
});
Check("Koszt, gotówka, zobowiązania i odporność na podwójne rozliczenie",()=>
{
    var ledger=new ClubLedger(100_000);Assert(ledger.Commit("a","Kontrakt",50_000,10_000));
    Assert(ledger.Cash==90_000&&ledger.Costs==50_000&&ledger.Liabilities==40_000);
    Assert(!ledger.Commit("a","Kontrakt",50_000,10_000));Assert(ledger.Cash==90_000);
});
Check("Przemoczony tor nie daje bezwarunkowej korzyści",()=>
{
    var track=new TrackState();double before=track.Grip(120,3);
    for(int i=0;i<6;i++)track.Prepare(TrackWork.Water);
    Assert(track.Grip(120,3)<before);
});
Check("Regulaminowe przerwy na prace i blokada w trakcie biegu",()=>
{
    var session=new MatchSession(teams.Home,teams.Away);session.StartHeat();
    bool rejected=false;try{session.Prepare(TrackWork.Water);}catch(InvalidOperationException){rejected=true;}Assert(rejected);
    session.SkipHeat();rejected=false;try{session.Prepare(TrackWork.Water);}catch(InvalidOperationException){rejected=true;}Assert(rejected);
});
Check("Oglądanie i pomijanie: identyczny pełny mecz",()=>
{
    var a=new MatchSession(DemoTeams.Create().Home,DemoTeams.Create().Away,7181);
    var b=new MatchSession(DemoTeams.Create().Home,DemoTeams.Create().Away,7181);
    while(!a.Finished)a.SkipHeat();
    while(!b.Finished)
    {
        b.StartHeat();int guard=0;
        while(!b.Race!.Complete){if(b.Race.NeedsRestart)b.Race.Restart();b.Race.Step();Assert(++guard<60000);}
        b.Collect();
    }
    Assert(a.HomeScore==b.HomeScore&&a.AwayScore==b.AwayScore);
    Assert(JsonSerializer.Serialize(a.Results)==JsonSerializer.Serialize(b.Results));
    Assert(a.HomeScore+a.AwayScore<=90&&a.Results.Count==15);
    Assert(a.Results.All(h=>h.Finishes.Any(f=>f.Fell)||h.Home+h.Away==6));
    Assert(a.Results.SelectMany(h=>h.Finishes).GroupBy(f=>f.Number).All(g=>g.Count()<=5));
    Assert(a.Results.Where(h=>h.Number is 14 or 15).SelectMany(h=>h.Finishes).GroupBy(f=>f.Number).All(g=>g.Count()==1));
});
Check("Gaz steruje przyspieszeniem, a pogoda wpływa na tor",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");
    var idle=new RaceSimulation(new TrackState(),[starter],81);
    var gas=new RaceSimulation(new TrackState(),[starter],81);
    // Isolate throttle on the straight: riding straight into the first bend now correctly hits the fence.
    int steps=0;while(gas.Bikes[0].Distance<30&&++steps<1000){idle.Step(starter.Rider.Id,new(0,0));gas.Step(starter.Rider.Id,new(1,0));}
    Assert(idle.Bikes[0].Distance==0&&gas.Bikes[0].Distance>=30);
});
Check("Powtórna próba rozliczenia nie dodaje punktów",()=>
{
    var s=new MatchSession(DemoTeams.Create().Home,DemoTeams.Create().Away);s.SkipHeat();
    bool rejected=false;try{s.Collect();}catch(InvalidOperationException){rejected=true;}
    Assert(rejected&&s.Results.Count==1);
});
Check("Brak gazu nie jest losową kontuzją",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");var race=new RaceSimulation(new TrackState(),[starter],1);
    for(int i=0;i<12000&&!race.Complete;i++)race.Step(starter.Rider.Id,new(0,0));
    var result=race.Results().Single();Assert(result.Status=="limit_czasu"&&!result.Fell&&result.InjuryDays==0);
});
Check("Skala kontraktów użytkownika: lider, słaby senior, junior",()=>
{
    var elite=teams.Home.At(9) with {Ability=94};var top=Contracts.Estimate(elite,League.Pgee,2027);
    Assert(top.Signing==1_400_000&&top.PerPoint==14_000);
    var weak=Contracts.Estimate(elite with {Ability=35},League.Klz,2027);
    Assert(weak.Signing<=100_000&&weak.PerPoint==1000);
    var junior=Contracts.Estimate(elite with {BirthYear=2006},League.Pgee,2027,amateurJunior:true);
    Assert(junior.Amateur&&junior.Signing==0&&junior.PerPoint==0&&junior.PerStart==500&&junior.Installments(2027).Length==0);
    var transferJunior=Contracts.Estimate(elite with {BirthYear=2006},League.Pgee,2027);
    Assert(!transferJunior.Amateur&&transferJunior.Signing>0&&transferJunior.PerPoint>0);
    Assert(!Contracts.Estimate(elite with {BirthYear=2005},League.Pgee,2027).Amateur);
});
Check("Raty sumują się do podpisu; płatność nie nalicza kosztu drugi raz",()=>
{
    var quote=new ContractQuote(100_000.03m,1000,0,"test");var installments=quote.Installments(2027);
    Assert(installments.Sum(x=>x.Amount)==quote.Signing);
    Assert(installments.Select(x=>x.Due.Month).SequenceEqual(new[]{1,3,5,7}));
    var ledger=new ClubLedger(200_000);ledger.Commit("contract","Podpis",quote.Signing,0);
    foreach(var payment in installments)ledger.Pay("contract",payment.Amount);
    Assert(ledger.Cash==99_999.97m&&ledger.Costs==quote.Signing&&ledger.Liabilities==0);
    bool rejected=false;try{ledger.Pay("contract",1);}catch(InvalidOperationException){rejected=true;}Assert(rejected);
});
Check("Oficjalne roczniki mają pochodzenie i nie stają się obywatelstwem",()=>
{
    var world=World.Load(Path.Combine(root,"data/world.json"));
    Assert(world.Riders.Count(x=>x.BirthYear is not null)==216);
    Assert(world.Riders.All(x=>x.Nationality is null));
    var junior=Ratings.From(world,"bartosz-banbor");Assert(junior.Age(2027)==20);
    Assert(Contracts.Estimate(junior,League.Pgee,2027).PerPoint>0&&!Contracts.Estimate(junior,League.Pgee,2027).Amateur);
    using var json=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"data/world.json")));
    Assert(json.RootElement.GetProperty("riders").EnumerateArray().Where(x=>x.GetProperty("birthYear").ValueKind==JsonValueKind.Number)
        .All(x=>x.GetProperty("identityEvidence").GetProperty("sourceDate").GetString()=="2026-06-01"));
});
Check("Polewanie zmienia tylko wybraną strefę i zwiększa jej przyczepność",()=>
{
    var t=new TrackState();double inside=t.ZoneMoisture(TrackZone.Inside),middle=t.ZoneMoisture(TrackZone.Middle),grip=t.Grip(135,11.5);
    t.Prepare(TrackWork.Water,TrackZone.Outside);
    Assert(t.ZoneMoisture(TrackZone.Inside)==inside&&t.ZoneMoisture(TrackZone.Middle)==middle);
    Assert(t.Grip(135,11.5)>grip+.2);
    Assert(TrackState.Cost(TrackWork.Water,TrackZone.Outside)==600);
});
Check("Pochylenie ma bezwładność i wpływa na trajektorię",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");
    var left=new RaceSimulation(new TrackState(),[starter],99);var straight=new RaceSimulation(new TrackState(),[starter],99);
    while(left.StartPhase!=StartPhase.Racing||left.Time<1){left.Step(starter.Rider.Id,new(0,0));straight.Step(starter.Rider.Id,new(0,0));}
    left.Bikes[0].Speed=straight.Bikes[0].Speed=15;left.Bikes[0].Distance=straight.Bikes[0].Distance=30;
    left.Bikes[0].Lane=straight.Bikes[0].Lane=7;
    for(int i=0;i<36;i++){left.Step(starter.Rider.Id,new(1,-1));straight.Step(starter.Rider.Id,new(1,0));}
    Assert(left.Bikes[0].Lean>0&&left.Bikes[0].Lean<RaceSimulation.MaxLean);
    Assert(left.Bikes[0].Lane<straight.Bikes[0].Lane-.1);
    double lean=left.Bikes[0].Lean;left.Step(starter.Rider.Id,new(1,0));Assert(left.Bikes[0].Lean>lean*.9);
});
Check("Mokra zewnętrzna tworzy użyteczną drogę ataku dla obu ekip",()=>
{
    RaceSimulation Run(bool water,out double outsideFraction)
    {
        var track=new TrackState();if(water)track.Prepare(TrackWork.Water,TrackZone.Outside);
        var race=new RaceSimulation(track,[new Starter(9,teams.Home.At(9),"red"),new Starter(1,teams.Away.At(1),"white")],2027);
        int outer=0,count=0;
        while(!race.Complete){if(race.NeedsRestart)race.Restart();race.Step();count++;outer+=race.Bikes.Count(b=>b.Lane>9);Assert(count<12000);}
        outsideFraction=outer/(2.0*count);return race;
    }
    var dry=Run(false,out var dryOuter);var wet=Run(true,out var wetOuter);
    // Dry tracks can now also support an outside route; verify use and actual gain, not a forced percentage shift.
    Assert(wetOuter>.40,$"AI nie korzysta z przygotowanej zewnętrznej: sucho {dryOuter}, mokro {wetOuter}");
    Assert(wet.Bikes.All(b=>b.FinishTime<dry.Bikes.Single(d=>d.Starter.Number==b.Starter.Number).FinishTime),"Czasy / wypadki: "+string.Join(" | ",wet.Bikes.Select(b=>$"{b.Starter.Number} wet={b.FinishTime} dry={dry.Bikes.Single(d=>d.Starter.Number==b.Starter.Number).FinishTime}"))+" / "+string.Join(",",wet.Incidents.Select(x=>x.Cause)));
});
Check("Start w połowie prostej: geometria i krzywizna są zgodne",()=>
{
    var t=new TrackState();Assert(Math.Abs(t.Position(0,7,false).X)<.001);
    Assert(!t.InCorner(0)&&!t.InCorner(44.9)&&t.InCorner(45.1));
    Assert(Math.Abs(t.DistanceToCorner(0)-45)<.001);
    Assert(System.Numerics.Vector3.Distance(t.Position(0,7,false),t.Position(t.Length,7,false))<.001);
});
Check("Motocykle stoją na zielonym i ruszają dopiero po zwolnieniu taśmy",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");var race=new RaceSimulation(new TrackState(),[starter],117);
    bool sawGreen=false;int steps=0;
    while(race.SequenceTime+RaceSimulation.StepSeconds<race.TapeReleaseAt)
    {
        race.Step(starter.Rider.Id,new(1,-1));steps++;
        if(race.StartPhase==StartPhase.GreenLight){sawGreen=true;Assert(race.GreenLightOn);}
        Assert(race.Bikes[0].Distance==0&&race.Bikes[0].Speed==0&&race.Time==0&&race.TapeLift==0);
        Assert(steps<1000);
    }
    Assert(sawGreen);
    for(int i=0;i<90;i++)race.Step(starter.Rider.Id,new(1,0));
    Assert(race.StartPhase==StartPhase.Racing&&race.TapeLift==1&&race.Bikes[0].Distance>1);
    Assert(race.Time<2);
});
Check("Powtórka przywraca procedurę startu z opuszczoną taśmą",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");var race=new RaceSimulation(new TrackState(),[starter],117);
    while(race.StartPhase!=StartPhase.Racing)race.Step();
    // Force the interruption boundary to exercise Restart without depending on a rare random fall.
    typeof(RaceSimulation).GetProperty(nameof(RaceSimulation.NeedsRestart))!.SetValue(race,true);
    race.Restart();Assert(race.StartPhase==StartPhase.Grid&&!race.GreenLightOn&&race.TapeLift==0&&race.Time==0);
    Assert(race.Bikes.Single().Distance==0&&race.Bikes.Single().Lean==0);
});
Check("Strój drużynowy jest wspólny i niezależny od koloru kasku",()=>
{
    Assert(TeamKit.ForStartingNumber(9)==TeamKit.ForStartingNumber(15));
    Assert(TeamKit.ForStartingNumber(1)==TeamKit.ForStartingNumber(7));
    Assert(TeamKit.ForStartingNumber(9)!=TeamKit.ForStartingNumber(1));
    Assert(TeamKit.Away.SourceUrl is not null&&TeamKit.Home.SourceUrl is null);
});
Check("Pełny gaz na prostej: człowiek i AI mają ten sam napęd i reakcję",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");
    var ai=new RaceSimulation(new TrackState(),[starter],99);var human=new RaceSimulation(new TrackState(),[starter],99);
    while(ai.Bikes[0].Distance<7)
    {
        ai.Step();human.Step(starter.Rider.Id,new(1,0));
        Assert(ai.Bikes[0].Distance==human.Bikes[0].Distance&&ai.Bikes[0].Speed==human.Bikes[0].Speed);
    }
});
Check("Zbyt duże wyłamanie zabiera prędkość i napęd",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");
    RaceSimulation Prepared(double slip,double lean)
    {
        var race=new RaceSimulation(new TrackState(),[starter],19);
        while(race.StartPhase!=StartPhase.Racing||race.Time<1)race.Step(starter.Rider.Id,new(0,0));
        var bike=race.Bikes.Single();bike.Distance=90;bike.Lane=7;bike.Speed=18;bike.SlipAngle=slip;bike.Lean=lean;return race;
    }
    var clean=Prepared(.20,.85);var sideways=Prepared(.70,1.15);
    for(int i=0;i<24;i++)
    {clean.Step(starter.Rider.Id,new(1,-.85/RaceSimulation.MaxLean));sideways.Step(starter.Rider.Id,new(1,-1));}
    Assert(sideways.Bikes[0].SlipDeceleration>clean.Bikes[0].SlipDeceleration+1,$"Opór: bokiem {sideways.Bikes[0].SlipDeceleration}, płynnie {clean.Bikes[0].SlipDeceleration}");
    Assert(sideways.Bikes[0].Speed<17&&sideways.Bikes[0].Speed<clean.Bikes[0].Speed-.5,$"Prędkość: bokiem {sideways.Bikes[0].Speed}, płynnie {clean.Bikes[0].Speed}");
});
Check("AI ponosi koszt uślizgu według tej samej fizyki",()=>
{
    var starter=new Starter(9,teams.Home.At(9),"red");var race=new RaceSimulation(new TrackState(),[starter],99);
    while(race.Time<1)race.Step();
    var bike=race.Bikes[0];bike.Speed=20;bike.Distance=90;bike.Lane=7;bike.SlipAngle=.70;race.Step();
    Assert(bike.SlipDeceleration>5);
});
Check("Klawiatura narasta płynnie i wraca do wyprostu",()=>
{
    var input=new KeyboardSteering();double first=input.Step(-1,RaceSimulation.StepSeconds);
    Assert(first<0&&first>-.1);
    for(int i=0;i<30;i++)input.Step(-1,RaceSimulation.StepSeconds);
    Assert(input.Value==-1);
    for(int i=0;i<30;i++)input.Step(0,RaceSimulation.StepSeconds);
    Assert(input.Value==0);
    input.Step(1,RaceSimulation.StepSeconds);input.Reset();Assert(input.Value==0);
});
Check("Wyłamany motocykl zajmuje szerszy pas niż ustawiony prosto",()=>
{
    var track=new TrackState();var b=new Bike(new(9,teams.Home.At(9),"red"),0,1){Distance=90,Lane=7};
    var straight=RacingSpace.LaneBounds(track,b);b.SlipAngle=.60;b.Lean=.95;
    var slide=RacingSpace.LaneBounds(track,b);Assert(slide.Max-slide.Min>straight.Max-straight.Min+.7);
});
Check("Kontakt rozdziela motocykle; szybki tylny nie przejeżdża przez lidera",()=>
{
    var track=new TrackState();
    var leader=new Bike(new(9,teams.Home.At(9),"red"),0,1){Distance=30,Lane=5,Speed=15};
    var follower=new Bike(new(1,teams.Away.At(1),"white"),1,1){Distance=29,Lane=5,Speed=24};
    Assert(RacingSpace.Overlap(track,leader,follower,out _,out _));RacingSpace.Resolve(track,[leader,follower]);
    Assert(!RacingSpace.Overlap(track,leader,follower,out _,out _));Assert(follower.Distance<leader.Distance);
    Assert(follower.Speed<=24&&leader.Speed<=15);
});
Check("Zamknięty krawężnik: zawodnik nie przenika przez rywala ani nie spycha koła poza tor",()=>
{
    var track=new TrackState();var inner=new Bike(new(1,teams.Away.At(1),"white"),0,1){Distance=60,Lane=.9,Speed=17};
    var closer=new Bike(new(9,teams.Home.At(9),"red"),1,1){Distance=60.6,Lane=1.7,Speed=17,Heading=-.25,Lean=.8};
    RacingSpace.Resolve(track,[inner,closer]);Assert(!RacingSpace.Overlap(track,inner,closer,out _,out _));
    var pose=RacingSpace.GetPose(track,inner);var tyre=RacingSpace.Footprint(track,inner,true).Project(pose.Outward);
    Assert(tyre.Min-System.Numerics.Vector2.Dot(pose.Anchor,pose.Outward)+inner.Lane>=.1);
});
Check("Zamknięta banda: rywal musi ustąpić miejsca, a sylwetka zostaje wewnątrz ogrodzenia",()=>
{
    var track=new TrackState();var outer=new Bike(new(1,teams.Away.At(1),"white"),0,1){Distance=61,Lane=13.3,Speed=17};
    var closer=new Bike(new(9,teams.Home.At(9),"red"),1,1){Distance=61.7,Lane=12.5,Speed=17,Heading=.2};
    RacingSpace.Resolve(track,[outer,closer]);Assert(!RacingSpace.Overlap(track,outer,closer,out _,out _));
    Assert(RacingSpace.LaneBounds(track,outer).Max<track.Width+.001);
});
Check("Kontakt boczny może wywieźć zewnętrznego zawodnika szerzej",()=>
{
    var track=new TrackState();var inner=new Bike(new(9,teams.Home.At(9),"red"),0,1){Distance=90,Lane=5,Speed=19,Heading=.22};
    var outer=new Bike(new(1,teams.Away.At(1),"white"),1,1){Distance=90.1,Lane=5.7,Speed=19};
    double before=outer.Lane;RacingSpace.Resolve(track,[inner,outer]);
    Assert(outer.Lane>before+.05);Assert(!RacingSpace.Overlap(track,inner,outer,out _,out _));
});
Check("Rozstrzyganie kontaktu jest niezależne od kolejności listy zawodników",()=>
{
    Bike[] Field()=>new[]{new Bike(new(9,teams.Home.At(9),"red"),0,1){Distance=90,Lane=7,Speed=19},new Bike(new(1,teams.Away.At(1),"white"),1,1){Distance=89,Lane=7.4,Speed=22}};
    var a=Field();var b=Field().Reverse().ToArray();RacingSpace.Resolve(new TrackState(),a);RacingSpace.Resolve(new TrackState(),b);
    foreach(var bike in a){var other=b.Single(x=>x.Starter.Number==bike.Starter.Number);Assert(bike.Distance==other.Distance&&bike.Lane==other.Lane&&bike.Speed==other.Speed);}
});
Check("Cały bieg: aktywne sylwetki nie przenikają się po żadnym kroku",()=>
{
    var t=DemoTeams.Create();var s=new MatchSession(t.Home,t.Away,2027);s.Prepare(TrackWork.Water,TrackZone.Outside);s.StartHeat();
    int steps=0;
    while(!s.Race!.Complete)
    {
        if(s.Race.NeedsRestart)s.Race.Restart();s.Race.Step();Assert(++steps<14000);
        var active=s.Race.Bikes.Where(b=>!b.Fell&&!b.Retired).ToArray();
        for(int i=0;i<active.Length;i++)for(int j=i+1;j<active.Length;j++)
            Assert(!RacingSpace.Overlap(s.Track,active[i],active[j],out _,out double depth)||depth<.004,$"Przenikanie {depth:0.000} m, krok {steps}, {active[i].Starter.Number}/{active[j].Starter.Number}");
    }
    Assert(s.Race.ContactFrames>0);
});
Check("Scenki walki: trzy układy mają miejsce dla czterech motocykli",()=>
{
    foreach(var kind in Enum.GetValues<DuelDrill>())
    {
        var s=DuelPractice.Create(kind);var bikes=s.Race!.Bikes;Assert(bikes.Count==4&&s.Race.StartPhase==StartPhase.Racing);
        for(int i=0;i<bikes.Count;i++)for(int j=i+1;j<bikes.Count;j++)
            Assert(!RacingSpace.Overlap(s.Track,bikes[i],bikes[j],out _,out double depth)||depth<.004,$"Układ {kind}: {depth}");
    }
});
Check("Kontakt działa także po obu stronach linii okrążenia",()=>
{
    var track=new TrackState();var a=new Bike(new(9,teams.Home.At(9),"red"),0,1){Distance=359,Lane=5,Speed=22};
    var b=new Bike(new(1,teams.Away.At(1),"white"),1,1){Distance=1,Lane=5,Speed=18};
    Assert(RacingSpace.Overlap(track,a,b,out _,out _));RacingSpace.Resolve(track,[a,b]);
    Assert(!RacingSpace.Overlap(track,a,b,out _,out _));
});
if(raceOnly){Console.WriteLine($"RACE_CORE {passed} OK / {failed} błędów");return failed==0?0:1;}
ManagerChecks.Run(root,Check,Assert);
TrackcraftChecks.Run(root,Check,Assert);
VenueChecks.Run(root,Check,Assert);
MatchControlChecks.Run(root,Check,Assert);
ReplacementChecks.Run(root,Check,Assert);
IncidentBalanceChecks.Run(root,Check,Assert);
MeetingManagementChecks.Run(root,Check,Assert);
EnvironmentChecks.Run(root,Check,Assert);
SeasonUpgradeChecks.Run(root,Check,Assert);
Check("Ścieżki: tempo suchej i przygotowanej zewnętrznej oraz brak jazdy po szynie",()=>Assert(LineBalanceChecks.Quick(root)==0));
Console.WriteLine($"{passed} sprawdzeń zakończonych powodzeniem.");

return failed==0?0:1;
}
}

namespace Speedway.Core;

public record AudienceQuote(int Loyal,int ResultsDriven,int Attendance,decimal TicketPrice,decimal Tickets,
    decimal MatchSponsor,decimal RoundSponsor,double Performance,string Evidence="Estymacja frekwencji i sponsoringu gry 2026-10-20");

public sealed partial class Career
{
    public double TeamPerformance()
    {
        var own=State.Matches.Where(m=>State.Fixtures.Any(f=>f.Id==m.FixtureId&&(f.HomeId==Player.Id||f.AwayId==Player.Id))).TakeLast(5).ToArray();
        if(own.Length==0)return .5;
        double form=own.Average(m=>
        {bool home=State.Fixtures.Single(f=>f.Id==m.FixtureId).HomeId==Player.Id;int diff=m.Heats.Sum(h=>home?h.Home-h.Away:h.Away-h.Home);return diff>0?1:diff==0?.5:0;});
        var table=Table(Player.League);int rank=Array.FindIndex(table,x=>x.ClubId==Player.Id);
        double position=table.All(x=>x.Matches==0)?.5:(table.Length-rank-1)/(double)Math.Max(1,table.Length-1);
        return Math.Clamp(form*.75+position*.25,0,1);
    }
    public AudienceQuote RevenueForecast()
    {
        double performance=TeamPerformance();int loyal=Math.Clamp(State.LoyalSupporters,200,5000);
        int variable=(int)Math.Round(500+2500*performance);int attendance=Math.Min(7000,loyal+variable);
        if(Player.League==League.M2e && State.Year>=2028)
        {
            attendance=Math.Min(10_000,loyal+2400+(int)Math.Round(performance*3900));
            return new(loyal,attendance-loyal,attendance,45,attendance*45,Math.Round(45_000+(decimal)performance*55_000),Math.Round(60_000+(decimal)performance*70_000),performance);
        }
        decimal ticket=Player.League==League.Klz?35:Player.League==League.M2e?45:60;
        return new(loyal,attendance-loyal,attendance,ticket,attendance*ticket,
            Math.Round(15_000+(decimal)performance*25_000),Math.Round(25_000+(decimal)performance*50_000),performance);
    }
    void SettleHomeRevenue(CareerFixture fixture,MatchSession match)
    {
        var quote=State.MatchAudiences.GetValueOrDefault(fixture.Id)??RevenueForecast();
        if(!State.Incomes.Any(x=>x.Id=="tickets-"+fixture.Id))State.Incomes.Add(new("tickets-"+fixture.Id,$"Bilety: {quote.Attendance} kibiców × {quote.TicketPrice:0} zł (stali: {quote.Loyal})",quote.Tickets));
        if(!State.Incomes.Any(x=>x.Id=="matchsponsor-"+fixture.Id))State.Incomes.Add(new("matchsponsor-"+fixture.Id,"Sponsor meczu / wyniki + premia za zwycięstwo",quote.MatchSponsor+(match.HomeScore>match.AwayScore?10_000:0)));
    }
}

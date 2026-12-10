namespace Speedway.Core;

public record SiStanding(string RiderId,double? Si,int Rank,int Starts,int Points,string Basis,bool Junior);
public record ReplacementOption(SiStanding Standing,int CertificateDays,bool Eligible,string Reason);

public sealed partial class Career
{
    public void InitializeReplacementSi(World world)
    {
        if(State.ReplacementObservations.Count==0)State.ReplacementObservations.AddRange(world.Observations);
    }
    int SiBlock(string clubId)
    {
        int fixtures=State.Fixtures.Count(x=>x.Stage=="Liga"&&(x.HomeId==clubId||x.AwayId==clubId));
        // The additional player club changes the number of KLŻ fixtures; use the actual half-season.
        return fixtures>0?fixtures/2:Club(clubId).League==League.Klz?6:7;
    }
    public SiStanding[] SiClassification(string clubId)
    {
        var club=Club(clubId);int block=SiBlock(clubId);
        var matches=State.Matches.Where(x=>{var f=State.Fixtures.Single(y=>y.Id==x.FixtureId);return f.HomeId==clubId||f.AwayId==clubId;}).ToArray();
        var period=matches.Length>=2*block?matches.Skip(block).Take(block).ToArray():matches.Length>=block?matches.Take(block).ToArray():[];
        var values=new List<SiStanding>();
        foreach(var p in Squad(clubId))
        {
            int starts=0,points=0,bonuses=0;double? si=null;string basis;
            if(period.Length>0)
            {
                foreach(var match in period)foreach(var h in match.Heats)
                {
                    var f=h.Finishes.FirstOrDefault(x=>x.RiderId==p.Rider.Id&&x.Status!="medical_withdrawal");if(f is null)continue;
                    starts++;points+=f.Points;var order=h.Finishes.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();int i=Array.IndexOf(order,f);
                    if(i>0&&f.Points>0&&(order[i-1].Number>=9)==(f.Number>=9))bonuses++;
                }
                if(starts>period.Length*2)si=Math.Round((points+bonuses)/(double)starts,3,MidpointRounding.AwayFromZero);
                basis=$"SI gry {State.Year}: zamknięty blok {(matches.Length>=2*block?2:1)}, {period.Length} meczów klubu; {starts} startów. Wymóg > {period.Length*2}.";
            }
            else
            {
                var row=State.ReplacementObservations.Where(x=>x.RiderId==p.Rider.Id&&x.Season==State.Year-1&&x.Starts>0).OrderBy(x=>x.League=="pgee"?0:x.League=="m2e"?1:2).FirstOrDefault();
                if(row is not null)
                {
                    int teamMatches=State.ReplacementObservations.Where(x=>x.Season==row.Season&&x.ClubId==row.ClubId&&x.League==row.League).Max(x=>x.Matches);
                    starts=row.Starts;points=row.Points;bonuses=row.Bonuses;
                    if(starts>teamMatches*2)
                    {
                        double factor=(row.League,club.League) switch {("pgee",League.M2e)=>1.2,("pgee",League.Klz)=>1.4,("m2e",League.Pgee)=>1/1.3,("m2e",League.Klz)=>1.2,("klz",League.Pgee)=>1/1.6,("klz",League.M2e)=>1/1.2,_=>1};
                        si=Math.Min(3,Math.Round(Math.Round((points+bonuses)/(double)starts,3,MidpointRounding.AwayFromZero)*factor,3,MidpointRounding.AwayFromZero));
                    }
                    basis=$"SI gry: statystyki {row.Season} {row.League.ToUpperInvariant()}, {starts} startów / próg > {teamMatches*2}, przelicznik do {club.League}. Liczba meczów klubu szacowana maksimum w bazie; projekcja zasad 2026 na {State.Year}. {row.SourceUrl} · pobrano {row.Retrieved}";
                }
                else basis=$"Brak danych {State.Year-1}: brak SI; KSM i ocena umiejętności nie zastępują klasyfikacji.";
            }
            values.Add(new(p.Rider.Id,si,0,starts,points,basis,p.Rider.Age(State.Year)<=21));
        }
        var ranked=values.Where(x=>x.Si is not null).OrderByDescending(x=>x.Si).ThenByDescending(x=>x.Starts).ThenByDescending(x=>x.Points).ThenBy(x=>x.RiderId,StringComparer.Ordinal).Select((x,i)=>x with {Rank=i+1}).ToArray();
        // Youth riders leave holes in the classification, rather than promoting the next senior.
        return ranked.Concat(values.Where(x=>x.Si is null).OrderBy(x=>x.RiderId,StringComparer.Ordinal)).ToArray();
    }
    public ReplacementOption[] ReplacementOptions(string clubId,CareerFixture fixture)
    {
        bool final=fixture.Stage!="Liga";int limit=final?3:2;
        return SiClassification(clubId).Select(s=>
        {
            // The career currently measures injuries in club matches, without calendar dates or real certificates.
            int days=IsInjured(s.RiderId)?Math.Max(15,InjuryRemaining(s.RiderId)*7):0;
            string reason=s.Junior?"Junior nie uzyskuje statusu zawodnika zastępowanego.":s.Si is null?"Brak sklasyfikowanej SI.":s.Rank>limit?$"Pozycja {s.Rank}; ten etap dopuszcza pierwsze {limit} SI kadry.":days<15?"Zawodnik zdrowy — brak medycznej podstawy ZZ.":"Dostępna medyczna ZZ · zwolnienie w modelu gry ≥ 15 dni.";
            return new ReplacementOption(s,days,!s.Junior&&s.Si is not null&&s.Rank<=limit&&days>=15,reason);
        }).ToArray();
    }
    public void SelectPlayerReplacement(string? riderId)
    {
        if(State.ActiveFixtureId is not null)throw new InvalidOperationException("Zgłoś ZZ przed otwarciem meczu.");
        if(riderId is not null)
        {
            var f=NextPlayerFixture??throw new InvalidOperationException("Brak najbliższego meczu.");
            var o=ReplacementOptions(Player.Id,f).SingleOrDefault(x=>x.Standing.RiderId==riderId);
            if(o is null||!o.Eligible)throw new InvalidOperationException(o?.Reason??"Zawodnik spoza kadry.");
            _=ReplacementLineup(Player.Id,true,riderId);
        }
        State.PlayerReplacementRiderId=riderId;
    }
    Lineup ReplacementLineup(string clubId,bool home,string riderId)
    {
        var club=Club(clubId);var available=Squad(clubId).Select(x=>x.Rider).Where(x=>!IsInjured(x.Id)||x.Id==riderId).ToArray();
        if(clubId==Player.Id&&State.PreferredLineup.Count>=7&&State.PreferredLineup.Take(5).Contains(riderId)&&State.PreferredLineup.All(id=>available.Any(r=>r.Id==id)))
        {
            var preferred=new Lineup(club.League,State.Year,home,club.Country,State.PreferredLineup.Select((id,i)=>new LineupEntry((home?9:1)+i,available.Single(x=>x.Id==id))).ToArray());
            if(Rules2026.Validate(preferred).Count==0)return preferred;
        }
        var chosen=SelectSeven(available.Select(x=>x.Id==riderId?x with {Ability=10000}:x),club).Select(x=>available.Single(y=>y.Id==x.Id)).ToArray();
        if(chosen.Take(5).All(x=>x.Id!=riderId))throw new InvalidOperationException("Brak legalnego miejsca seniorskiego dla ZZ.");
        var reserve=available.Where(x=>!IsInjured(x.Id)&&chosen.All(y=>y.Id!=x.Id)&&x.Age(State.Year)<=24).OrderByDescending(x=>x.Ability).FirstOrDefault();
        if(reserve is not null)chosen=[..chosen,reserve];
        var lineup=new Lineup(club.League,State.Year,home,club.Country,chosen.Select((r,i)=>new LineupEntry((home?9:1)+i,r)).ToArray());
        var issues=Rules2026.Validate(lineup);if(issues.Count>0)throw new InvalidOperationException(string.Join(" ",issues.Select(x=>x.Message)));
        return lineup;
    }
    string? ReplacementForFixture(string clubId,CareerFixture fixture)=>clubId==Player.Id?State.PlayerReplacementRiderId:
        ReplacementOptions(clubId,fixture).FirstOrDefault(x=>x.Eligible)?.Standing.RiderId;
    Lineup FixtureLineup(string clubId,bool home,CareerFixture fixture)
    {
        string? id=ReplacementForFixture(clubId,fixture);
        return id is null?LineupFor(clubId,home):ReplacementLineup(clubId,home,id);
    }
    void DeclareFixtureReplacements(MatchSession match,CareerFixture fixture)
    {
        foreach(var l in new[]{match.Home,match.Away})
        {
            string club=l.Home?fixture.HomeId:fixture.AwayId;string? id=ReplacementForFixture(club,fixture);if(id is null)continue;
            var o=ReplacementOptions(club,fixture).Single(x=>x.Standing.RiderId==id);
            if(!o.Eligible)throw new InvalidOperationException("Wybrane ZZ utraciło uprawnienia: "+o.Reason);
            match.DeclareReplacement(new(l.Entries.Single(x=>x.Rider.Id==id).Number,o.Standing.Si!.Value,o.Standing.Rank,o.CertificateDays,fixture.Stage!="Liga",o.Standing.Basis));
        }
    }
}

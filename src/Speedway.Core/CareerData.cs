using System.Text.Json;

namespace Speedway.Core;

public record RegisteredRider(string Id,string Name,int BirthYear,string Federation,string ScenarioCountry,string? RegisteredClubId,
    string RegisteredClub,string Rights2026,string SourceUrl,string SourceDate,string Retrieved,string EligibilityEvidence);
public record ProjectedLeague(string ClubId,League League,string Reason);
public record ProjectedClub(string ClubId,string[] Primary,string[] Reserves,string[] Decisions);
public record RosterProjection(string Id,string Title,string SourceTitle,string SourceDate,string Retrieved,
    string SourceKind,string SourceAttachmentId,string DecisionDate,string RuleBasis,ProjectedLeague[] LeagueDecisions,ProjectedClub[] Clubs,string SourceSha256="");
public record RosterRegistry(RegisteredRider[] Riders,RosterProjection? Projection2027=null)
{
    public static RosterRegistry Load(string path)
    {
        var registry=JsonSerializer.Deserialize<RosterRegistry>(File.ReadAllText(path),World.Json)??throw new InvalidDataException("Brak rejestru kadr.");
        string overlay=Path.Combine(Path.GetDirectoryName(path)!,"rosters-2027-projection.json");
        if(!File.Exists(overlay))throw new InvalidDataException("Brak lokalnej prognozy składów 2027. Przygotuj aktualną wersję gry.");
        return registry with {Projection2027=JsonSerializer.Deserialize<RosterProjection>(File.ReadAllText(overlay),World.Json)??throw new InvalidDataException("Nie można odczytać prognozy składów 2027.")};
    }
}
public record CareerRider(Rider Rider,double? HistoricalKsm,string HistoricalBasis,string RegisteredClub,
    string SourceUrl,string SourceDate,string EligibilityEvidence,string? RegisteredClubId=null,string? AcademyClubId=null,string AcademyEvidence="brak ustalenia");
public record CareerClub(string Id,string Name,League League,string Country,string Primary,string Secondary);
public record CareerContract(string RiderId,string ClubId,ContractQuote Quote,int SignedRound);
public record CareerExpense(string Id,string Description,decimal Cost,decimal Paid,string Evidence);
public record CareerIncome(string Id,string Description,decimal Amount);
public record TransferNews(int Round,string RiderId,string ClubId,bool Player);
public record CareerFixture(string Id,int Round,League League,string HomeId,string AwayId,string Stage="Liga",string? TieId=null);
public record CareerMatch(string FixtureId,Lineup Home,Lineup Away,HeatResult[] Heats,Substitution[] Changes,uint Seed,Dictionary<int,int[]>? Nominated,string SimulationVersion="0.7-engines",RiderReplacement[]? Replacements=null);
public record Standing(string ClubId,int Matches,int Wins,int Draws,int Losses,int Bonus,int Points,int For,int Against);
public record RiderSeasonStats(string RiderId,int Matches,int Starts,int Points,int Bonuses,int Wins,double Average,double HomeAverage,double AwayAverage,string LastPoints,int HomeStarts=0,int AwayStarts=0,int ManualStarts=0);

public sealed record SeasonLoan(decimal Principal, decimal Interest, int Year, decimal Paid = 0);

public sealed class CareerState
{
    public List<string> EliteMarketDepartures {get;set;}=[];
    public int SchemaVersion {get;set;}=2;
    public string SimulationVersion {get;set;}=RaceSimulation.Version;
    public int Year {get;set;}=2027;
    public uint Seed {get;set;}=2027;
    public string RosterScenario {get;set;}="2026-baseline";
    public string RosterAllocation {get;set;}="historical";
    public List<RiderEngine> Engines {get;set;}=[];
    public Dictionary<string,string> EngineSelection {get;set;}=[];
    public Dictionary<string,Dictionary<string,string>> FixtureEngines {get;set;}=[];
    public List<EngineUse> EngineUses {get;set;}=[];
    public List<SeasonLine> History {get;set;}=[];
    public List<TrackExperience> TrackExperiences {get;set;}=[];
    public List<TrackVisit> TrackVisits {get;set;}=[];
    public List<CareerInjury> RiderInjuries {get;set;}=[];
    public List<TrainingSession> TrainingSessions {get;set;}=[];
    public Dictionary<string,AudienceQuote> MatchAudiences {get;set;}=[];
    public int LoyalSupporters {get;set;}=1000;
    public RosterProjection? RosterProjection {get;set;}
    public Dictionary<string,string[]> ProjectedLineups {get;set;}=[];
    public bool Started {get;set;}
    public int CompletedRound {get;set;}
    public int LastWindowClosedRound {get;set;}=-1;
    public string PlayerClubId {get;set;}="player";
    public List<SeasonLoan> Loans {get;set;}=[];
    public decimal OpeningCash {get;set;}
    public List<CareerRider> Riders {get;set;}=[];
    public List<CareerClub> Clubs {get;set;}=[];
    public List<CareerContract> Contracts {get;set;}=[];
    public List<CareerExpense> Expenses {get;set;}=[];
    public List<CareerIncome> Incomes {get;set;}=[];
    public List<TransferNews> News {get;set;}=[];
    public List<AiClubInvestment> AiInvestments {get;set;}=[];
    public List<string> AiPreparationCampaigns {get;set;}=[];
    public List<CareerFixture> Fixtures {get;set;}=[];
    public List<CareerMatch> Matches {get;set;}=[];
    public Dictionary<string,int> InjuredUntilRound {get;set;}=[];
    public string? ActiveFixtureId {get;set;}
    public MatchSnapshot? ActiveMatch {get;set;}
    public TrackSnapshot? HomeTrack {get;set;}
    public string? HomePreparedFor {get;set;}
    public double PrematchMoisture {get;set;}=.42;
    public double HomeTraining {get;set;}
    public Dictionary<string,double> HomeFamiliarity {get;set;}=[];
    public List<string> PreferredLineup {get;set;}=[];
    public string? PlayerReplacementRiderId {get;set;}
    public List<Observation> ReplacementObservations {get;set;}=[];
    public List<string> CompletedPayments {get;set;}=[];
    public List<string> Notices {get;set;}=[];
}

public static class CareerFiles
{
    public static void Save(CareerState state,string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp=path+".tmp";
        File.WriteAllText(temp,JsonSerializer.Serialize(state,World.Json));
        if(File.Exists(path))File.Copy(path,path+".bak",true);
        File.Move(temp,path,true);
    }
    public static CareerState Load(string path)
    {
        var state=JsonSerializer.Deserialize<CareerState>(File.ReadAllText(path),World.Json)??throw new InvalidDataException("Nie można odczytać kariery.");
        if(state.SchemaVersion!=2)throw new InvalidDataException("Ten zapis ma starszy format. Wersja 0.7 wymaga nowej kariery.");
        if(state.PrematchMoisture>TrackState.MaxPrematchMoisture)state.Notices.Add("Przygotowanie przedmeczowe ograniczono do 50% wilgotności.");
        state.PrematchMoisture=Math.Clamp(state.PrematchMoisture,.18,TrackState.MaxPrematchMoisture);
        if(state.SimulationVersion=="0.7-engines")
        {
            state.Notices.Add("Aktualizacja 0.8: zachowano kadry, kontrakty i wyniki. Nowy model działa od następnego biegu; wcześniejsze wyniki mają wersję archiwalną.");
            if(state.ActiveMatch is {} active)state.ActiveMatch=active with {Injuries=active.Injuries.ToDictionary(x=>x.Key,x=>Math.Clamp((int)Math.Ceiling(x.Value/7.0),2,5))};
            foreach(var (id,until) in state.InjuredUntilRound.Where(x=>x.Value>state.CompletedRound))
            {var contract=state.Contracts.FirstOrDefault(x=>x.RiderId==id);if(contract is not null)state.RiderInjuries.Add(new(id,contract.ClubId,Math.Clamp(until-state.CompletedRound,2,5),"migration-0.7","Migracja wcześniejszego urazu"));}
            state.InjuredUntilRound.Clear();
            state.SimulationVersion=RaceSimulation.Version;
        }
        if(state.SimulationVersion is "0.8-trackcraft" or "0.9-venues" or "0.9.1-match-control" or "0.10-rider-replacement" or "0.10.1-race-balance" or "0.11-meeting-management" or "0.11.1-prematch-limit" or "0.12-weather-telemetry" or "0.13-lines-and-playoffs")
        {
            state.Notices.Add("Aktualizacja 0.13.1: zachowano kadry, umowy, finanse i rozegrane mecze. Dodano chronologiczne karty RT/ZZ, statystyki ligi, plan play-off i przygotowania rywali. Nowy model ścieżek działa od następnego biegu; historia pozostaje historyczna.");
            state.SimulationVersion=RaceSimulation.Version;
        }
        // The riding model changed without any schema or historical result changes.
        if(state.SimulationVersion is "0.13.1-lines-and-playoffs" or "0.14.0-bend-test")state.SimulationVersion=RaceSimulation.Version;
        // Old home tracks acquire the player's wider bends for the next meeting. Active matches keep their geometry.
        if(state.HomeTrack is {VenueId:"prototype"} oldTrack)
        {
            var venue=ClubVenues.Track(state.PlayerClubId,state.Seed).Snapshot();
            state.HomeTrack=venue with {Moisture=oldTrack.Moisture,Compaction=oldTrack.Compaction,Loose=oldTrack.Loose,Roughness=oldTrack.Roughness,MaterialDepth=oldTrack.MaterialDepth};
        }
        if(state.SimulationVersion!=RaceSimulation.Version)throw new InvalidDataException("Ten zapis ma niezgodny model jazdy. Rozpocznij nową karierę.");
        if(state.Contracts.Select(x=>x.RiderId).Distinct().Count()!=state.Contracts.Count)throw new InvalidDataException("Zapis zawiera podwójne kontrakty.");
        return state;
    }
}

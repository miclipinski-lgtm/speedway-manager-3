namespace Speedway.Core;

public record HeatResult(int Number,int Home,int Away,RaceFinish[] Finishes,RaceIncident[]? Incidents=null,PassEvent[]? Passes=null);
public sealed partial class MatchSession
{
    public Lineup Home { get; }
    public Lineup Away { get; }
    public TrackState Track { get; }
    public List<HeatResult> Results { get; }=[];
    public Dictionary<int,int> Points { get; }=[];
    public Dictionary<int,int> Bonuses { get; }=[];
    public Dictionary<int,int> Injuries { get; }=[];
    public int HomeScore=>Results.Sum(x=>x.Home);
    public int AwayScore=>Results.Sum(x=>x.Away);
    public RaceSimulation? Race { get; private set; }
    public bool Finished=>Results.Count==15;
    public int Heat=>Results.Count+1;
    public uint Seed { get; }
    public string SimulationVersion {get;internal set;}=RaceSimulation.Version;
    public int Set { get; }
    private bool collected;
    private Dictionary<int,int[]>? nominated;
    public MatchSession(Lineup home,Lineup away,uint seed=2027,TrackState? track=null,bool preserveTrack=false)
    {
        Home=home;Away=away;Seed=seed;Set=(int)(seed%2)+1;Track=track??new();
        if(!preserveTrack)Track.LimitPrematchMoisture();Track.EnsureServiceMoisture();if(Track.Weather is null)Track.ConfigureWeather(seed);
        var issues=Rules2026.Validate(home).Concat(Rules2026.Validate(away)).ToArray();
        if(issues.Length>0)throw new InvalidOperationException(string.Join(" ",issues.Select(x=>x.Message)));
        foreach(var entry in home.Entries.Concat(away.Entries)){Points[entry.Number]=0;Bonuses[entry.Number]=0;}
    }
    public void StartHeat()
    {
        if(Finished||Race is {Complete:false}||Race is not null&&!collected)throw new InvalidOperationException("Poprzedni bieg nie został rozliczony.");
        if(Results.Count==0&&Race is null)Track.LimitPrematchMoisture(false);
        if(Track.Weather is null)Track.ConfigureWeather(Seed);
        EnsureSeriesMaintenance();
        AutoReplaceInjured();
        AutoSelectReplacements();
        if(Heat>=14&&nominated is null)Nominate();
        ManageAiTeams();
        var starters=Preview(Heat).Select(g=>IsUnavailable(g.Number)?null:
            new Starter(g.Number,(g.Number>=9?Home:Away).At(g.Number),g.Helmet)).ToArray();
        Race=new(Track,starters,Seed+(uint)Heat*7919){ClutchStart=Home.Year>=2028};collected=false;
    }
    void Nominate()
    {
        var home=Home.Entries.Where(x=>x.Number is >=9 and <=13).OrderBy(x=>IsUnavailable(x.Number)).ThenByDescending(x=>Points[x.Number]).ThenBy(x=>x.Number).ToArray();
        var away=Away.Entries.Where(x=>x.Number is >=1 and <=5).OrderBy(x=>IsUnavailable(x.Number)).ThenByDescending(x=>Points[x.Number]).ThenBy(x=>x.Number).ToArray();
        nominated=new(){[14]=[home[2].Number,home[3].Number,away[2].Number,away[3].Number],
                         [15]=[home[0].Number,home[1].Number,away[0].Number,away[1].Number]};
    }
    public HeatResult Collect()
    {
        if(Race is not {Complete:true}||collected)throw new InvalidOperationException("Bieg nie jest gotowy do rozliczenia.");
        var finish=Race.Results();
        foreach(var result in finish)
        {
            Points[result.Number]+=result.Points;if(result.InjuryMatches>0)Injuries[result.Number]=result.InjuryMatches;
            var lineup=result.Number>=9?Home:Away;int index=Array.FindIndex(lineup.Entries,x=>x.Number==result.Number);
            if(index>=0)lineup.Entries[index]=lineup.Entries[index] with {Rider=lineup.Entries[index].Rider with {TrackKnowledge=result.SurfaceFamiliarity}};
        }
        var ordered=finish.Where(x=>x.Status=="finished").OrderBy(x=>x.Place).ToArray();
        for(int i=1;i<ordered.Length;i++)
            if(ordered[i].Points>0&&(ordered[i-1].Number>=9)==(ordered[i].Number>=9))Bonuses[ordered[i].Number]++;
        var heat=new HeatResult(Heat,finish.Where(x=>x.Number>=9).Sum(x=>x.Points),finish.Where(x=>x.Number<9).Sum(x=>x.Points),finish,Race.Incidents.ToArray(),Race.Passes.ToArray());
        Results.Add(heat);collected=true;EnsureSeriesMaintenance();AutoReplaceInjured();ManageAiTeams();return heat;
    }
    public void SkipHeat()
    {
        if(Race is null||collected)StartHeat();
        int limit=0;
        while(!Race!.Complete)
        {if(Race.NeedsRestart)RestartHeat();Race.Step();if(++limit>60000)throw new InvalidOperationException("Bieg przekroczył limit symulacji.");}
        Collect();
    }
    public void EnsureSeriesMaintenance()
    {
        if(!new[]{4,7,10,13}.Contains(Results.Count)||Race is {Complete:false})return;
        foreach(var work in new[]{TrackWork.Level,TrackWork.Water})
            if(!TrackWorks.Any(x=>x.AfterHeat==Results.Count&&x.Work==work&&x.Zone==TrackZone.All))Prepare(work,TrackZone.All,true);
    }
    public void Prepare(TrackWork work,TrackZone zone=TrackZone.All,bool mandatory=false)
    {
        if(Race is {Complete:false})throw new InvalidOperationException("Prace niedostępne w trakcie biegu.");
        if(Results.Count>0 && (!new[]{4,7,10,13}.Contains(Results.Count)||work is not(TrackWork.Water or TrackWork.Level)))
            throw new InvalidOperationException("W prototypie prace meczowe są dostępne tylko w przerwach technicznych: polewanie i równanie.");
        var before=Track.Signature();if(mandatory&&work==TrackWork.Water)Track.ServiceWater();else Track.Prepare(work,zone);
        if(Results.Count==0)Track.LimitPrematchMoisture();
        TrackWorks.Add(new(Results.Count,work,zone,mandatory));
        if(work!=TrackWork.Train)
        {
            double change=TrackState.Difference(before,Track.Signature());
            foreach(var lineup in new[]{Home,Away})for(int i=0;i<lineup.Entries.Length;i++)
            {var e=lineup.Entries[i];double knowledge=e.Rider.TrackKnowledge;lineup.Entries[i]=e with {Rider=e.Rider with {TrackKnowledge=knowledge*Math.Clamp(1-change*(1.3-knowledge*.5),.45,1)}};}
        }
        if(work==TrackWork.Train)
            for(int i=0;i<Home.Entries.Length;i++)Home.Entries[i]=Home.Entries[i] with {Rider=Home.Entries[i].Rider with {TrackKnowledge=.8}};
    }
}

public static class DemoTeams
{
    public static (Lineup Home,Lineup Away) Create()
    {
        // Explicitly fictional sparring squads keep unverified real-world identities out of eligibility checks.
        string[] names=["Adam Borowski","Mikkel Norgaard","Patryk Mazur","Oliver Sund","Kamil Zawadzki","Jakub Brzeziński","Filip Wrona","Michał Król"];
        int[] births=[1994,1998,1997,1999,2004,2007,2008,2008];
        var home=Enumerable.Range(0,8).Select(i=>new LineupEntry(i+9,new Rider("demo-home-"+i,names[i],births[i],i is 1 or 3?"DEN":"POL",i is 1 or 3?"DMU":"PZM",67-i*3,65-i*2,66-i*3,.35,true))).ToArray();
        var away=Enumerable.Range(0,8).Select(i=>new LineupEntry(i+1,new Rider("demo-away-"+i,new[]{"Mateusz Lis","Lars Holm","Dawid Wilk","Jonas Berg","Tomasz Duda","Oskar Cichy","Bartosz Kania","Daniel Nowak"}[i],births[i],i is 1 or 3?"SWE":"POL",i is 1 or 3?"SVEMO":"PZM",65-i*2.5,66-i*2,64-i*2,.1,true))).ToArray();
        return(new(League.Klz,2027,true,"POL",home),new(League.Klz,2027,false,"POL",away));
    }
}

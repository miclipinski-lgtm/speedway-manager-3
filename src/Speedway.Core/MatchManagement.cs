namespace Speedway.Core;

public enum ReserveKind { Ordinary,Tactical,Replacing }
public record Substitution(int Heat,int OriginalNumber,int RiderNumber,ReserveKind Kind,bool Medical=false);
public record ProgramGate(string Gate,string Helmet,int OriginalNumber,int Number);
public record MatchTrackWork(int AfterHeat,TrackWork Work,TrackZone Zone,bool Mandatory=false);
public record TrackSnapshot(double[] Moisture,double[] Compaction,double[] Loose,double[] Roughness,double[]? MaterialDepth=null,
    string VenueId="prototype",double Length=360,double Width=14,double Bank=.06,double Straight=90,double BendWidth=14,double SecondBendWidth=14,
    double DryingRate=.00022,bool VariableMoisture=false,uint SurfaceSeed=2027,double Elapsed=0,int WateringCount=0,WetStrip[]? WetStrips=null,TrackRut[]? Ruts=null,double DryingClock=0,double[]? ServiceMoisture=null,double[]? SubsurfaceMoisture=null,SurfaceMaterial? Material=null,WeatherSnapshot? Weather=null);
public record MatchSnapshot(Lineup Home,Lineup Away,uint Seed,HeatResult[] Results,Dictionary<int,int> Points,
    Dictionary<int,int> Bonuses,Dictionary<int,int> Injuries,Substitution[] Changes,Dictionary<int,int[]>? Nominated,TrackSnapshot Track,string SimulationVersion="0.7-engines",MatchTrackWork[]? TrackWorks=null,RiderReplacement[]? Replacements=null,bool AiHome=false,bool AiAway=false);

public sealed partial class MatchSession
{
    public List<Substitution> Changes {get;}=[];
    public List<MatchTrackWork> TrackWorks {get;}=[];
    public ProgramGate[] Preview(int heat)
    {
        if(heat>=14&&Results.Count>=13&&nominated is null)Nominate();
        int hi=0,ai=0;
        return Schedule.Heat(heat,Set).Gates.Select(g=>
        {
            bool home=g.Helmet is "red" or "blue";
            int original=g.RiderNumber??(nominated is null?0:nominated[heat][home?hi++:2+ai++]);
            int number=Changes.FirstOrDefault(c=>c.Heat==heat&&c.OriginalNumber==original)?.RiderNumber??original;
            return new ProgramGate(g.GateName,g.Helmet,original,number);
        }).ToArray();
    }
    public void Substitute(int original,int replacement,ReserveKind kind,bool medicalRestart=false)
    {
        if(Finished||Race is {Complete:false}&&!(medicalRestart&&Race.NeedsRestart))throw new InvalidOperationException("Zmiany zgłaszaj przed rozpoczęciem kolejnego biegu.");
        var gates=Preview(Heat);var gate=gates.SingleOrDefault(x=>x.OriginalNumber==original)??throw new InvalidOperationException("Ten numer nie jest przewidziany w biegu.");
        if(medicalRestart&&(Race is not {NeedsRestart:true}||!Race.Bikes.Any(x=>x.Starter.Number==gate.Number&&!x.Excluded&&x.InjuryMatches>0)))throw new InvalidOperationException("W powtórce można zastąpić niewykluczonego zawodnika z kontuzją.");
        if(medicalRestart&&(Changes.FirstOrDefault(x=>x.Heat==Heat&&x.OriginalNumber==original)?.Kind??ReserveKind.Ordinary)!=kind)throw new InvalidOperationException("W powtórce należy zachować rodzaj rezerwy.");
        bool home=original>=9;var lineup=home?Home:Away;int first=home?9:1;
        if((replacement>=9)!=home||lineup.Entries.All(x=>x.Number!=replacement))throw new InvalidOperationException("Wybierz zawodnika ze zgłoszonego składu swojego zespołu.");
        if(original==replacement)throw new InvalidOperationException("Zawodnik nie zastępuje samego siebie.");
        if(gates.Any(x=>x.OriginalNumber!=original&&(x.Number==replacement||kind is ReserveKind.Tactical or ReserveKind.Replacing&&x.OriginalNumber==replacement)))throw new InvalidOperationException("Zawodnik jest już w parze tego biegu.");
        if(IsUnavailable(replacement))throw new InvalidOperationException("Kontuzjowany lub zastępowany zawodnik nie może jechać.");
        int slot=replacement-first+1,target=original-first+1;
        var rider=lineup.At(replacement);var replaced=lineup.At(original);
        bool medical=Injuries.ContainsKey(gate.Number)||Injuries.ContainsKey(original);
        int used=CountedStarts(replacement);
        int tactical=ReserveStarts(replacement,ReserveKind.Tactical),zz=ReserveStarts(replacement,ReserveKind.Replacing);
        string reference=lineup.League==League.Klz?"KLŻ art. 1167–1169":lineup.League==League.M2e?"M2E art. 768–770":"PGEE art. 718–720";
        if(kind==ReserveKind.Tactical)
        {
            if(IsReplacement(original))throw new InvalidOperationException("Za zawodnika ze statusem ZZ nie można zgłosić RT.");
            int deficit=home?AwayScore-HomeScore:HomeScore-AwayScore;
            if(!Rules2026.CanUseTactical(Heat,deficit,tactical>0))throw new InvalidOperationException("RT: od III biegu, strata minimum 6 punktów i tylko raz na zawodnika. "+reference);
            if(target is 6 or 7&&Heat<=13&&!(slot is 6 or 7||slot==8&&rider.Age(lineup.Year)<=21&&rider.IsDomestic(lineup.Country)))throw new InvalidOperationException("Do XIII biegu juniora zastępuje RT juniora z uprawnionego numeru.");
            if(lineup.League!=League.Pgee&&target<=5&&replaced.Age(lineup.Year)<=24&&Heat<=13&&slot<=5&&Changes.Any(x=>x.Kind==ReserveKind.Tactical&&x.Heat<=Heat&&x.OriginalNumber!=original&&(x.OriginalNumber>=9)==home&&(x.RiderNumber-first)<5&&lineup.At(x.OriginalNumber).Age(lineup.Year)<=24))
                throw new InvalidOperationException("Seniorska RT za U24 została już wykorzystana.");
        }
        else if(kind==ReserveKind.Replacing)
        {
            if(!IsReplacement(original)||Heat==2||Heat>13)throw new InvalidOperationException("Rezerwa ZZ: tylko za zgłoszonego zawodnika zastępowanego, w I i III–XIII biegu.");
            if(zz>0)throw new InvalidOperationException("Ten zawodnik już wykorzystał jeden start ZZ w tym meczu.");
        }
        else
        {
            if(slot<6)throw new InvalidOperationException("Rezerwa zwykła: numery 6/7/8 lub 14/15/16.");
            if(target is 6 or 7)
            {
                bool junior=rider.Age(lineup.Year)<=21&&rider.IsDomestic(lineup.Country);
                if(!junior||!medical&&!(slot==8&&Heat<=13))
                    throw new InvalidOperationException("Zdrowego juniora zastępuje krajowy junior 8/16 do XIII biegu; po kontuzji można użyć dostępnego krajowego juniora 6/7/8 lub 14/15/16 (wariant medyczny gry).");
                if(!medical&&Changes.Any(x=>x.Kind==ReserveKind.Ordinary&&!x.Medical&&x.OriginalNumber==original&&x.RiderNumber==replacement&&x.Heat<Heat))throw new InvalidOperationException("Junior 8/16 może zastąpić każdego zdrowego juniora tylko raz.");
            }
            else if(Heat==2)throw new InvalidOperationException("Zwykła rezerwa seniorska nie jest dostępna w II biegu.");
        }
        if(slot==8&&!rider.IsDomestic(lineup.Country)&&replaced.IsDomestic(lineup.Country)&&replaced.Age(lineup.Year)<=24&&!Rules2026.ForeignReserveForDomesticU24(lineup))
            throw new InvalidOperationException("Zagraniczny 8/16 nie spełnia warunku krajowych przy zastępowaniu krajowego U24.");
        if(kind==ReserveKind.Ordinary&&used-tactical-zz>=5||used>=7)throw new InvalidOperationException("Wykorzystany limit: 5 zwykłych startów + 1 RT + 1 ZZ.");
        int remaining=Enumerable.Range(Math.Min(16,Heat+1),Math.Max(0,15-Heat)).Count(h=>h<=13?Schedule.Heat(h,Set).Gates.Any(g=>g.RiderNumber==replacement):nominated is not null&&nominated[h].Contains(replacement));
        if(used-tactical-zz+(kind==ReserveKind.Ordinary?1:0)+remaining>5)throw new InvalidOperationException("Zmiana przekroczyłaby limit pięciu zwykłych startów po doliczeniu pozostałych biegów tabelowych tego zawodnika.");
        Changes.RemoveAll(x=>x.Heat==Heat&&x.OriginalNumber==original);Changes.Add(new(Heat,original,replacement,kind,medical));
    }
    public int CountedStarts(int number)=>Results.Sum(x=>x.Finishes.Count(f=>f.Number==number&&f.Status!="medical_withdrawal"));
    public SubstitutionChoice[] ReserveChoices(int original,bool medicalRestart=false,params ReserveKind[] kinds)
    {
        var result=new List<SubstitutionChoice>();var changes=Changes.ToArray();
        try
        {
            foreach(var entry in (original>=9?Home:Away).Entries)
            foreach(var kind in kinds.Length==0?Enum.GetValues<ReserveKind>():kinds)
            {
                try{Substitute(original,entry.Number,kind,medicalRestart);result.Add(new(entry.Number,kind,true,""));}
                catch(InvalidOperationException e){result.Add(new(entry.Number,kind,false,e.Message));}
                finally{Changes.Clear();Changes.AddRange(changes);}
            }
        }
        finally{Changes.Clear();Changes.AddRange(changes);}
        return result.ToArray();
    }
    public void CancelSubstitution(int original)
    {if(Race is {Complete:false})throw new InvalidOperationException("Bieg już rozpoczęty.");Changes.RemoveAll(x=>x.Heat==Heat&&x.OriginalNumber==original);}
    public void SetNominations(bool home,int first14,int second14,int first15,int second15)
    {
        if(Results.Count!=13||Race is {Complete:false})throw new InvalidOperationException("Nominacje zgłaszaj po XIII biegu.");
        var lineup=home?Home:Away;int offset=home?9:1;int[] ids=[first14,second14,first15,second15];
        if(ids.Distinct().Count()!=4||ids.Any(x=>x<offset||x>offset+4||IsUnavailable(x)))throw new InvalidOperationException("Nominuj czterech różnych, zdrowych seniorów; rezerwy zgłoś osobno.");
        var ranked=lineup.Entries.Where(x=>x.Number<offset+5&&!IsUnavailable(x.Number)).OrderByDescending(x=>Points[x.Number]).ToArray();
        if(ranked.Length<4)throw new InvalidOperationException("Wymagane ręczne rezerwy przy brakach medycznych; automatyczna nominacja pozostaje dostępna.");
        int top=Points[ranked[0].Number],second=Points[ranked[1].Number];
        if(Points[first15]<second||Points[second15]<second||!new[]{first15,second15}.Any(x=>Points[x]==top))throw new InvalidOperationException("W XV muszą jechać dwaj najlepsi seniorzy po XIII; przy remisie możesz wybrać.");
        if(nominated is null)Nominate();int start=home?0:2;
        foreach(var c in Changes.Where(c=>c.Heat is 14 or 15&&(c.OriginalNumber>=9)==home))
        {
            int[] pair=c.Heat==14?[first14,second14]:[first15,second15];
            if(!pair.Contains(c.OriginalNumber)||pair.Where(x=>x!=c.OriginalNumber).Contains(c.RiderNumber))
                throw new InvalidOperationException("Nowe nominacje kolidują z zatwierdzoną rezerwą. Najpierw cofnij tę zmianę. RT nie została skasowana.");
        }
        nominated![14][start]=first14;nominated[14][start+1]=second14;nominated[15][start]=first15;nominated[15][start+1]=second15;
    }
    public MatchSnapshot Snapshot()
    {
        return new(Home with {Entries=Home.Entries.ToArray()},Away with {Entries=Away.Entries.ToArray()},Seed,Results.ToArray(),new(Points),new(Bonuses),new(Injuries),Changes.ToArray(),nominated?.ToDictionary(x=>x.Key,x=>x.Value.ToArray()),Track.Snapshot(),SimulationVersion,TrackWorks.ToArray(),Replacements.ToArray(),AiHome,AiAway);
    }
    public static MatchSession Restore(MatchSnapshot snapshot)
    {
        var m=new MatchSession(snapshot.Home with {Entries=snapshot.Home.Entries.ToArray()},snapshot.Away with {Entries=snapshot.Away.Entries.ToArray()},snapshot.Seed,TrackState.Restore(snapshot.Track),true);m.SimulationVersion=snapshot.SimulationVersion.Contains(RaceSimulation.Version)?snapshot.SimulationVersion:snapshot.SimulationVersion+" / "+RaceSimulation.Version;m.Results.AddRange(snapshot.Results);
        foreach(var (n,v) in snapshot.Points)m.Points[n]=v;foreach(var (n,v) in snapshot.Bonuses)m.Bonuses[n]=v;foreach(var (n,v) in snapshot.Injuries)m.Injuries[n]=v;
        m.Changes.AddRange(snapshot.Changes);m.nominated=snapshot.Nominated?.ToDictionary(x=>x.Key,x=>x.Value.ToArray());m.collected=true;
        m.TrackWorks.AddRange(snapshot.TrackWorks??[]);
        m.Replacements.AddRange(snapshot.Replacements??[]);
        if(snapshot.Results.Length==0)m.Track.LimitPrematchMoisture(false);
        m.AiHome=snapshot.AiHome;m.AiAway=snapshot.AiAway;
        if(snapshot.Track.ServiceMoisture is null&&snapshot.Results.Length>0)m.Track.CaptureServiceMoisture(.48);
        m.AutoReplaceInjured();m.ManageAiTeams();return m;
    }
}
public record SubstitutionChoice(int Number,ReserveKind Kind,bool Legal,string Reason);

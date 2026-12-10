namespace Speedway.Core;

// Source dimensions are observations, not a homologation for 2027. The oval, banking,
// hardness and drying rates are explicitly authored game estimates, not surveyed soil data.
public record VenueProfile(string ClubId,string Mark,string Primary,string Secondary,string Trim,
    string Palette,string SourceUrl,double Length,double StraightWidth,double BendOneWidth,double BendTwoWidth,
    double StraightFraction,double Hardness,double Banking,double Drying,bool DampPatches,string DimensionsEvidence="Źródło: karta stadionu ligi; odczyt 2026-10-21",string? PaletteSource=null)
{
    public string Checked=>"2026-10-21";
    public string DimensionsUrl=>ClubId=="start-gniezno"?"https://polskizuzel.pl/2ligazuzlowa/kluby-2-liga-zuzlowa/":SourceUrl;
    public TeamKit Kit(string? name=null)=>new(ClubId,name??Mark,Primary,Secondary,Trim,
        "Barwy klubu: "+Palette+"; odcienie i wzór są autorskim projektem gry",PaletteSource??SourceUrl,Checked){Mark=Mark};
    public TrackState CreateTrack(uint seasonSeed=2027)
    {
        uint seed=seasonSeed;foreach(char c in ClubId)seed=unchecked(seed*31+c);
        var t=new TrackState{VenueId=ClubId,Length=Length,Width=StraightWidth,BendWidth=BendOneWidth,SecondBendWidth=BendTwoWidth,
            Straight=Length*StraightFraction,Bank=Banking,DryingRate=Drying,SurfaceSeed=seed,VariableMoisture=true,Material=SurfaceMaterial.ForHardness(Hardness)};
        // Maintenance variability requested by the player; not an audit of actual clubs' tracks.
        int tier=ClubVenues.MaintenanceTier(ClubId);
        for(int s=0;s<TrackState.Sectors;s++)for(int l=0;l<TrackState.Lanes;l++)
        {
            t.Compaction[s,l]=Math.Clamp(Hardness-l*.021+.018*Math.Sin(s*.19),.3,.97);
            t.Moisture[s,l]=.27+.018*Math.Sin(s*.23+l);
            t.SubsurfaceMoisture[s,l]=t.Moisture[s,l];
            t.Loose[s,l]=.07+(1-Hardness)*.30+l*.022;
            double patch=Math.Pow(Math.Max(0,Math.Sin(s*.29+seed%31)*Math.Cos(l*1.7+s*.07)),2);
            t.Roughness[s,l]=.045+tier*.025+patch*tier*.038;
            t.Compaction[s,l]=Math.Clamp(t.Compaction[s,l]-patch*tier*.055,.3,.97);
            t.Loose[s,l]=Math.Min(.65,t.Loose[s,l]+patch*tier*.035);
        }
        if(DampPatches)t.AddWetStrips(TrackZone.All,3,.20);
        t.SeedRuts();return t;
    }
}

public static class ClubVenues
{
    public static int MaintenanceTier(string id)=>id is "ks-torun" or "motor-lublin" or "sparta-wroclaw" or "gkm-grudziadz" or "falubaz-zielona-gora" or "stal-gorzow" or "unia-leszno" or "polonia-bydgoszcz"?0:
        id is "wlokniarz-czestochowa" or "row-rybnik" or "stal-rzeszow" or "psz-poznan" or "ostrovia" or "wilki-krosno" or "orzel-lodz" or "polonia-pila"?1:2;
    const string League="https://ekstraliga.pl/se/druzyny/";
    const string Klz="https://polskizuzel.pl/2ligazuzlowa/";
    public static readonly VenueProfile[] All=[
        new("ks-torun","APATOR TORUŃ","edc834","174b9d","f1f3ed","żółto-niebiesko-białe",League+"1/2026/info",318,12,17,16.2,.230,.88,.058,.00023,false),
        new("motor-lublin","MOTOR LUBLIN","e4c72e","f1f2ec","204b91","żółto-biało-niebieskie",League+"14/2026/info",382,10.5,14.1,14.7,.266,.79,.050,.00019,true),
        new("sparta-wroclaw","SPARTA WROCŁAW","edca32","c92432","24262e","żółto-czerwone",League+"3/2026/info",352,12,16.3,15.2,.244,.85,.065,.00026,false),
        new("gkm-grudziadz","GKM GRUDZIĄDZ","e9c830","2354a5","eeeeda","żółto-niebieskie",League+"2/2026/info",355,10.5,16,16.8,.259,.92,.045,.00027,false),
        new("falubaz-zielona-gora","FALUBAZ ZIELONA GÓRA","e9cb31","278449","f2f1e9","żółto-biało-zielone",League+"5/2026/info",344,10.4,17.4,17,.264,.84,.070,.00024,true),
        new("stal-gorzow","STAL GORZÓW","ecc832","2459a0","eef1eb","żółto-niebieskie",League+"8/2026/info",329,10,14.8,14.5,.273,.89,.055,.00025,false),
        new("unia-leszno","UNIA LESZNO","e9efee","2457a3","18324e","biało-niebieskie",League+"6/2026/info",339,12.2,16.8,16.5,.237,.82,.075,.00022,true),
        new("polonia-bydgoszcz","POLONIA BYDGOSZCZ","e9eeee","ca263b","252d34","biało-czerwone",League+"13/2026/info",348,12.2,14.9,14.6,.222,.75,.065,.00019,true),
        new("wlokniarz-czestochowa","WŁÓKNIARZ CZĘSTOCHOWA","eef0e8","24884a","213b30","biało-zielone",League+"9/2026/info",373,10.5,14.2,14.3,.257,.87,.052,.00026,false),
        new("row-rybnik","ROW RYBNIK","288447","1c2425","e8ece7","zielono-czarne",League+"7/2026/info",365,11.4,16.9,16.5,.251,.80,.060,.00020,true,PaletteSource:"https://row.rybnik.com.pl/news/niezbednik-meczowy-rybnik-bydgoszcz"),
        new("stal-rzeszow","STAL RZESZÓW","edf0ee","2463ad","1b324a","biało-niebieskie",League+"10/2026/info",392.5,10,15.6,15.6,.272,.77,.050,.00018,true),
        new("psz-poznan","PSŻ POZNAŃ","e4c72c","202627","eee9d5","żółto-czarne",League+"18/2026/info",366,11,16,16,.263,.86,.040,.00028,false),
        new("ostrovia","OSTROVIA OSTRÓW","d32e3b","eeeeeb","25292d","czerwono-białe",League+"15/2026/info",372,14,16,16,.240,.81,.060,.00022,false),
        new("wilki-krosno","WILKI KROSNO","cc293b","1d2026","535963","czerwono-czarno-grafitowe",League+"21/2026/info",396,12.4,16.7,15.7,.277,.76,.075,.00018,true,PaletteSource:"https://wilkikrosno.pl/klub/"),
        new("orzel-lodz","ORZEŁ ŁÓDŹ","e9eeee","2471b6","213549","biało-niebieskie","https://media.speedwayekstraliga.pl/programmes/5689.pdf",321,12,17,16.2,.226,.90,.060,.00025,false),
        new("polonia-pila","POLONIA PIŁA","d1b832","be2739","287d47","żółto-czerwono-zielone",League+"22/2026/info",349,10.2,15.4,16,.255,.78,.055,.00021,true),
        new("start-gniezno","START GNIEZNO","d32635","1c2025","f1eee4","czerwono-czarne","https://startgniezno.com/2026/01/14/zaprojektuj-szalik-startu-gniezno-i-wygraj-karnet-na-sezon-2026/",348,11,16,16,.267,.83,.060,.00024,true,"Długość 348 m: oficjalny serwis KLŻ / kluby-2-liga-zuzlowa; szerokości: estymacja gry"),
        new("wybrzeze-gdansk","WYBRZEŻE GDAŃSK","c62b3c","235ba3","eaeceb","czerwono-biało-niebieskie","https://www.wybrzezegdansk.pl/stadion",349,10,15,15,.269,.79,.045,.00020,true,"Wymiary z karty stadionu klubu; odczyt 2026-10-21",PaletteSource:"https://www.wybrzezegdansk.pl/files/4/oferta_2023_szeroka.pdf"),
        new("landshut-devils","LANDSHUT DEVILS","ca2b36","202127","e9e8e0","czerwono-czarne",Klz+"landshut-devils/",390,12,15,15.5,.275,.85,.040,.00027,false,"Długość 390 m: roboczy profil gry; szerokości: estymacja"),
        new("kolejarz-opole","KOLEJARZ OPOLE","ecefee","245aa0","c32b40","biało-niebiesko-czerwone",Klz+"kolejarz-opole/",321,10.5,15,15,.260,.87,.045,.00028,false,"Długość 321 m: oficjalna karta KLŻ; szerokości: estymacja gry"),
        new("lokomotiv-daugavpils","LOKOMOTIV DAUGAVPILS","8d2339","ecebe6","29242c","bordowo-białe",Klz+"lokomotiv-daugavpils/",373,11.5,16.5,16,.258,.74,.065,.00017,true,"Długość 373 m: oficjalna karta KLŻ; szerokości: estymacja gry"),
        new("speedway-krakow","SPEEDWAY KRAKÓW","e9edee","252a31","2473b9","biało-czarno-niebieskie",Klz+"speedway-krakow/",386,11,15.5,16,.279,.73,.050,.00018,true,"Długość 386 m: oficjalna karta KLŻ; szerokości: estymacja gry"),
        new("slask-swietochlowice","ŚLĄSK ŚWIĘTOCHŁOWICE","e9edec","276bb1","24364c","biało-niebieskie",Klz+"slask-swietochlowice/",373,11,15.5,15.8,.281,.78,.048,.00023,false,"Długość 373 m: oficjalna karta KLŻ; szerokości: estymacja gry"),
        new("unia-tarnow","UNIA TARNÓW","e9eeee","275ba4","21324d","biało-niebieskie",League+"4/2026/info",385,11.2,15.1,15.1,.270,.81,.055,.00020,true)
    ];
    public static VenueProfile? Find(string id)=>All.FirstOrDefault(x=>x.ClubId==id);
    public static TrackState Track(string id,uint seed=2027)=>Find(id)?.CreateTrack(seed)??new VenueProfile(id,"TWÓJ STADION","5421a0","ffd247","231438","wybrane przez gracza","",360,14,17,16.5,.25,.82,.06,.00022,true,"Fikcyjny stadion gracza; parametry gry").CreateTrack(seed);
    public static TeamKit Kit(CareerClub club)=>Find(club.Id)?.Kit(club.Name)??new(club.Id,club.Name,club.Primary,club.Secondary,"231438","Barwy wybrane przez gracza",null,"2026-10-21"){Mark=club.Name.ToUpperInvariant()};
}

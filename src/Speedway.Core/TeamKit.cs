namespace Speedway.Core;

// Garment colours are independent of the four mandatory helmet colours.
// Hex shades/patterns are original game art, not official colour specifications or replicas.
public record TeamKit(string Id,string Name,string Primary,string Secondary,string Trim,
    string Evidence,string? SourceUrl,string Checked)
{
    public string Mark {get;init;}="SPEEDWAY";
    public static readonly TeamKit Home=new("prototype-purple-yellow","Twój klub · fiolet / żółty","5421a0","ffd247","231438",
        "Original prototype design requested by user; game artwork",null,"2026-10-20"){Mark="TWÓJ KLUB"};
    public static readonly TeamKit Away=new("unia-leszno-inspired","Goście · barwy Unii Leszno","194b9e","edf2f6","102445",
        "Official club confirms white-blue palette; original game pattern and approximate shades",
        "https://unia.leszno.pl/80-lat-ks-unia-leszno/","2026-10-20"){Mark="UNIA LESZNO"};
    public static TeamKit ForStartingNumber(int number)=>number>=9?Home:Away;
}

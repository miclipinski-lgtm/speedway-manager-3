using Godot;
using Speedway.Core;
namespace Speedway.Game;

public partial class Main
{
    static string ReserveName(ReserveKind kind)=>kind switch {ReserveKind.Tactical=>"RT",ReserveKind.Replacing=>"ZZ",_=>"RZ"};
    void ShowReplacementRegistration()
    {
        if(career!.State.ActiveFixtureId is not null)throw new InvalidOperationException("ZZ zgłasza się przed meczem. W rozpoczętym meczu dostępne są rezerwy za już zgłoszonego zawodnika ZZ.");
        var f=career.NextPlayerFixture??throw new InvalidOperationException("Brak najbliższego meczu.");
        var popup=ManagerPopup("Zastępstwo zawodnika / zgłoszenie przed meczem",out var box,980,720);
        ManagerText(box,$"MEDYCZNA ZZ · {(f.Stage=="Liga"?"pierwsze DWIE":"pierwsze TRZY")} SI aktualnej kadry · co najmniej 15 dni zwolnienia. Zawodnik pozostaje w zgłoszonej siódemce. Cztery biegi tabelowe przejmują koledzy, każdy z jednym dodatkowym startem ZZ.",18,Accent);
        ManagerText(box,"SI gry jest wyliczana osobno od siły i KSM historycznego, z przeliczeniem lig. Dane historyczne i model zwolnienia są podstawą scenariusza 2027, a nie oficjalnym komunikatem SI. Junior pozostawia puste miejsce w rankingu.",14);
        if(career.State.PlayerReplacementRiderId is {} selected)ManagerText(box,"WYBRANO ZZ: "+career.Profile(selected).Rider.Name,18,Accent);
        foreach(var option in career.ReplacementOptions(career.Player.Id,f))
        {
            var o=option;var s=o.Standing;var card=Card(box);
            card.AddChild(Text($"{(s.Rank>0?s.Rank+". SI":"—")}   {career.Profile(s.RiderId).Rider.Name}   ·   {s.Si?.ToString("0.000")??"brak SI"}"+(s.Junior?" · junior":""),18));
            ManagerText(card,o.Reason,14,o.Eligible?Accent:Muted);
            var b=ActionButton(o.Eligible?"Zgłoś tego zawodnika jako ZZ":"Niedostępne",()=>{career.SelectPlayerReplacement(s.RiderId);SaveCareer();popup.QueueFree();ShowCareer();},o.Eligible);b.Disabled=!o.Eligible;card.AddChild(b);
            card.AddChild(ActionButton("Pokaż podstawę obliczenia SI",()=>Notice(s.Basis)));
        }
        box.AddChild(ActionButton("Graj pełnym składem — bez ZZ",()=>{career.SelectPlayerReplacement(null);SaveCareer();popup.QueueFree();ShowCareer();}));
        popup.PopupCentered();
    }
    void AddReplacementStatus(Control parent,MatchSession m,bool interactive)
    {
        foreach(var d in m.Replacements)
        {
            var l=d.Number>=9?m.Home:m.Away;var card=Card(parent);int used=m.Changes.Count(c=>c.Kind==ReserveKind.Replacing&&c.OriginalNumber==d.Number&&c.Heat<=m.Results.Count);
            card.AddChild(Text($"ZZ · #{d.Number} {l.At(d.Number).Name} · {d.Rank}. SI {d.Si:0.000} · wykorzystane biegi {used}/4",18,Accent));
            ManagerText(card,"Jedna ZZ na kolegę; biegi I i III–XIII. Wynik ZZ pojawia się chronologicznie w karcie z oznaczeniem ZZ. Za zawodnika zastępowanego nie można stosować RT.",13);
            ManagerText(card,string.Join("   ·   ",l.Entries.Where(e=>e.Number!=d.Number).Select(e=>$"#{e.Number} {e.Rider.Name}: "+(m.ReserveStarts(e.Number,ReserveKind.Replacing)>0?"ZZ wykorzystana":m.IsUnavailable(e.Number)?"niedostępny":"ZZ wolna"))),14);
            if(interactive&&!m.Finished&&m.Preview(m.Heat).Any(g=>g.OriginalNumber==d.Number)&&(d.Number>=9)==PlayerIsHome)
                card.AddChild(ActionButton("Wybierz zastępcę ZZ na najbliższy bieg",()=>{managerReserveKind=ReserveKind.Replacing;ShowManagerChanges();},true));
        }
    }
}

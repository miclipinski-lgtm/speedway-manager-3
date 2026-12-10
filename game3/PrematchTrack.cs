using Godot;
using Speedway.Core;
namespace Speedway.Game;
public partial class Main
{
    void ShowPrematchMoisture()
    {
        var popup=ManagerPopup("Tor przed pierwszym biegiem",out var box,760,500);
        AddPrematchWaterControls(box,session,()=>{popup.QueueFree();ShowManagerProgram(null,true);});popup.PopupCentered();
    }
    void AddPrematchWaterControls(VBoxContainer box,MatchSession? match,Action refresh)
    {
        ManagerText(box,"ŚWIEŻE PRZYGOTOWANIE MECZOWE",18,Accent);
        ManagerText(box,"Przed meczem wilgotność może wynosić maksymalnie 50%, także po dodatkowym polewaniu. Zwykły serwis po serii uzupełni ubytek do przygotowanego poziomu. Woda po poprzednim domowym meczu nie przechodzi na kolejny. Przygotowanie bazowe jest wliczone w obsługę domowego spotkania.");
        var controls=Buttons(box);var target=new HSlider {MinValue=18,MaxValue=TrackState.MaxPrematchMoisture*100,Step=1,Value=Math.Min(TrackState.MaxPrematchMoisture,career!.State.PrematchMoisture)*100,SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(300,35)};
        var value=Text($"{target.Value:0}%",19,Accent);controls.AddChild(target);controls.AddChild(value);target.ValueChanged+=v=>value.Text=$"{v:0}%";
        var presets=Buttons(box);
        foreach(var p in new[]{("Suchszy 27%",27),("Standard 42%",42),("Przyczepny 50%",50)})
        {var preset=p;presets.AddChild(ActionButton(preset.Item1,()=>target.Value=preset.Item2));}
        box.AddChild(ActionButton("Zatwierdź przygotowanie wilgotności",()=>{career.SetPrematchMoisture(target.Value/100,match);if(match is not null)career.Checkpoint(match);SaveCareer();refresh();},true));
    }
}

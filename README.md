# Speedway Manager 3

Poprowadź własny klub żużlowy. Zbuduj skład, podpisuj kontrakty, przygotuj nawierzchnię i rozegraj mecz bieg po biegu. Możesz oglądać wyścigi albo samemu poprowadzić motocykl. Kariera zaczyna się w 2027 roku i obejmuje awans oraz okno transferowe przed sezonem 2028.

![Motocykl na torze w Speedway Manager 3](docs/wyscig.jpg)

## Jak zagrać na Windows x64

1. Na stronie repozytorium kliknij **Releases**. W sekcji **Assets** pobierz **Speedway-Manager-3-Windows-x64.zip**.
2. W Eksploratorze wybierz **Wyodrębnij wszystkie** i otwórz rozpakowany folder.
3. Kliknij dwukrotnie **Graj.cmd**. Paczka zawiera silnik i środowisko .NET. Pierwsze uruchomienie na nowym profilu otwiera kreator klubu. Kolejne wczytuje lokalną karierę.

Gra korzysta z renderera Godot Forward+ i wymaga zgodnego sterownika graficznego. Zapis kariery Windows znajduje się w `%APPDATA%\SM3\career-2027.json`. Nazwa pliku pozostaje taka sama po przejściu do 2028 roku.

| Klawisz | Działanie podczas jazdy |
| --- | --- |
| ↑ | Gaz |
| ← / → | Sterowanie motocyklem |
| W | Od sezonu 2028 puszczenie sprzęgła na starcie. Poczekaj na podniesienie taśmy. |
| F | Zmiana kamery |

## Uruchomienie ze źródeł

Potrzebujesz Windows x64, .NET SDK 10 x64 i edytora **Godot 4.7.2 .NET, Windows x64**. Rozpakuj edytor tak, aby plik `Godot_v4.7.2-stable_mono_win64.exe` i katalog `GodotSharp` leżały bezpośrednio w `work\Godot`. Kopię tego katalogu znajdziesz również w paczce dla graczy jako `Godot`.

W PowerShell, w katalogu repozytorium, wykonaj:

```powershell
dotnet build .\game3\Speedway.Game3.csproj
& .\work\Godot\Godot_v4.7.2-stable_mono_win64.exe --path .\game3 -- --career
```

Godot dostarcza pakiety NuGet potrzebne do kompilacji. Model symulacji jest w `src/Speedway.Core`, sceny i interfejs w `game3`, a testy w `tests/Speedway.Checks`.

## Testy i wydanie

```powershell
dotnet run --project .\tests\Speedway.Checks -- .
.\scripts\Build-Windows.ps1
```

Skrypt buduje paczkę Windows w `outputs`. Instrukcja utworzenia publicznego repozytorium i publikacji kolejnych wersji znajduje się w [procedurze wydania](docs/publikacja.md).

Tekstury żwiru i panorama nieba pochodzą z Poly Haven (CC0). Autorzy i pliki źródłowe są wymienieni w [credits.json](game3/Assets/credits.json).

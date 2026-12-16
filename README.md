# Żużelek

Poprowadź własny klub żużlowy. Zbuduj skład, podpisuj kontrakty, przygotuj nawierzchnię i rozegraj mecz bieg po biegu. Możesz oglądać wyścigi albo samemu poprowadzić motocykl. Kariera zaczyna się w 2027 roku i obejmuje awans oraz okno transferowe przed sezonem 2028.

![Motocykl na torze w Speedway Manager 3](docs/wyscig.jpg)

## Zatwierdzona baza fizyki jazdy i składania w łuk

**0.14.0-bend** to wersja przyjęta do dalszej pracy nad prowadzeniem motocykli. Pazder, zacznij od tego modelu. [Opis fizyki, testy i zgodność zapisów](docs/Fizyka.md).

## 3.4.1

* Koleiny, nierówna nawierzchnia, mokra szpryca i ślady na bandzie oraz strojach.
* Poprawione obroty silnika i widok zza kierownicy. Po upadku kamera pokazuje zawodnika i motocykl w poślizgu.
* Przy zmianach AI uwzględnia wyniki bieżącego meczu i chroni zawodnika po zwycięstwie lub ze średnią minimum 2 pkt/start.
* Na laptopie z Windows x64 rozpakuj całe archiwum laptopowe i kliknij **START.cmd**. Plik musi pozostać obok folderu **Pliki**. Tryb korzysta z OpenGL i limitu 30 kl./s. Standardowy tryb uruchomisz przez **Pliki/Graj.cmd**.
* Aby zbudować wariant laptopowy ze źródeł, dodaj parametr `-Laptop` do `scripts/Build-Windows.ps1`.

## Żużelek 3.3

**Kariera / mój klub → Kadra i statystyki → Edytuj skład na mecz → Zapisz i przejdź do meczu** prowadzi bezpośrednio do spotkania. W trakcie spotkania wybierz **Wznów mecz**.

W zakładce **Zawodnicy** wyszukaj nazwisko lub klub i otwórz profil. Wybierz tor, żeby porównać atuty w łukach. Specjalizacje są symulowane. Historia odróżnia dane z bazy i wyniki Twojej kariery. Dla wcześniejszych zapisów z 2028 zachowaj archiwum sezonu 2027 w folderze SM3.

[Plan gry ze znajomymi i koszty dla 6 osób](docs/Multiplayer.md) opisuje przyszły tryb sieciowy.

Rozpakuj Zuzelek-3.3-Windows-x64.zip. Uruchom **Graj.cmd**, aby kontynuować karierę, lub **Jazda-3D.cmd**, aby wejść do sparingu. Zapis ze Speedway Manager 3 pozostaje w %APPDATA%/SM3. **M** wycisza dźwięk podczas jazdy.

W tej wersji motocykl ma odsłoniętą ramę, krótkie siodło i oddzielny błotnik. Silnik łączy pięć zestawów próbek z symulacją pracy wydechu, sprzęgła i napędu. Materiał dźwiękowy pochodzi z [nagrania kyles na licencji CC0](https://freesound.org/people/kyles/sounds/450020/).

## Jak zagrać na Windows x64

W wersji 3.3 rozpakuj całą paczkę. **Jazda-3D.cmd** otwiera padok i sparing. Wybierz **Pojedź samodzielnie** albo **Oglądaj bieg**. **Graj.cmd** wczytuje klub i karierę. Przed pierwszym wyścigiem możesz obejrzeć motocykl z bliska, obracając widok prawym przyciskiem myszy i zmieniając odległość rolką.

### Wydanie 3.0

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
| V | Kask lub widok zza motocykla (3.1) |
| M | Wyciszenie lub włączenie dźwięku (3.1) |
| Spacja | Pauza albo wznowienie biegu (3.1) |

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

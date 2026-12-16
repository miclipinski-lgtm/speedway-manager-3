# Zatwierdzona fizyka jazdy i składania w łuk

Punkt odniesienia dla Pazdera i kolejnych zmian to model **0.14.0-bend** z 16 grudnia 2026. Znajdziesz go w historii gałęzi `main` po tytule *Zatwierdzona baza fizyki jazdy i składania w łuk*. Przed zmianami uruchom testy na tej wersji, żeby mieć porównanie.

## Gdzie zmieniać zachowanie

- [BendControl.cs](../src/Speedway.Core/BendControl.cs) zawiera przewidywanie wejścia w łuk, tłumienie ruchu na prostej i reakcję na zamknięcie. `CanCloseInside` sprawdza miejsce, `ReadClosingLine` ocenia położenie przodu i tyłu rywala, a `CoverInside` koryguje gaz i pochylenie. Przy ręcznej jeździe pomoc działa po zwolnieniu kierunku. Aktywne sterowanie gracza ma pierwszeństwo.
- [Racing.cs](../src/Speedway.Core/Racing.cs) prowadzi symulację w 60 krokach na sekundę. `AiLane` planuje linię z uwzględnieniem kolein i rywali. Na początku kroku wszyscy oceniają ten sam układ motocykli. Po powtórce zerują się parametry reakcji.
- [RacingSpace.cs](../src/Speedway.Core/RacingSpace.cs) liczy obrys motocykla i zawodnika, kontakt oraz miejsce przy bandzie. Przy zmianach pochylenia sprawdź też wygląd w kamerze pościgowej.
- [CareerData.cs](../src/Speedway.Core/CareerData.cs) wczytuje zapisy z 0.13.1-lines-and-playoffs oraz 0.14.0-bend-test. Rozegrane biegi zachowują wyniki. Przed zapisem nowym klientem zachowaj kopię na wypadek powrotu do starego.

## Jak odtworzyć test

Po kompilacji z README uruchom w PowerShellu w katalogu repozytorium. Użyj osobnego okna, żeby izolacja profilu dotyczyła tylko testu.

```powershell
$env:APPDATA = Join-Path $PWD 'work/qa-physics'
$godot = Join-Path $PWD 'work/Godot/Godot_v4.7.2-stable_mono_win64_console.exe'
foreach ($test in '--handling-checks','--race-core-checks','--line-balance-checks','--incident-balance-checks','--ride-camera-checks','--manager-smoke') {
    & $godot --headless --path game3 -- $test
    if ($LASTEXITCODE) { throw $test }
}
```

[HandlingChecks.cs](../game3/HandlingChecks.cs) porównuje reakcję na zamknięcie i wolną linię, sprawdza pierwszeństwo sterowania, a następnie symuluje 48 biegów na czterech torach. Opcjonalnie skopiuj swój zapis do `work/qa-physics/SM3/career-2027.json` przed testem. Test wznowi mecz, sprawdzi odczyt po biegu i dogra go w pamięci. Do ręcznego testu użyj osobnej kopii o nazwie `career-test.json` w tym samym profilu i uruchom `& $godot --path game3 -- --career --handling-test`.

Wyniki porównuj dla tych samych torów i ziaren losowych. `perMinute` liczy zmiany znaku przechyłu powyżej 0,14 radiana po obu stronach w przeliczeniu na minutę jazdy zawodnika w środku prostej. Kontroluj też wyprzedzenia, kontakty, upadki i czas zwycięzcy. Materiał filmowy jest ilustracją. Do strojenia zachowania używaj symulacji i testów.

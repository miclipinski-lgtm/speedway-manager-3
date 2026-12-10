# Publikacja na GitHubie

Polecenia wykonuj w PowerShell w głównym katalogu projektu. Komputer wydawcy potrzebuje Git, GitHub CLI oraz narzędzi opisanych w README. Na komputerze gracza wystarczy rozpakowany ZIP.

## Pierwsze wydanie

1. Zaloguj się do właścicielskiego konta poleceniem `gh auth login --hostname github.com --web --git-protocol https`. Potwierdź konto przez `gh api user --jq .login`.
2. Sprawdź `git status --short`. Publikuj zatwierdzone źródła z gałęzi `main`. Folder roboczy, zapisy kariery i paczki dystrybucyjne są wyłączone z Git.
3. Uruchom poniższe polecenie. Skrypt tworzy publiczne repozytorium o nazwie **speedway-manager-3**, wysyła zatwierdzone pliki i dołącza ZIP do wydania. Na końcu wypisuje adres dla graczy.

```powershell
.\scripts\Publish-GitHub.ps1 -Tag v3.0.0
```

## Następne wydania

Zatwierdź zmiany w Git, wykonaj testy z README i uruchom skrypt z nowym tagiem, np. `v3.0.1`. Każde wydanie ma własny ZIP zbudowany z bieżącej wersji. Pobierz go z sekcji **Releases**, rozpakuj do nowego folderu i uruchom **Graj.cmd**. Zapis istniejącego gracza jest przechowywany osobno w jego profilu Windows.

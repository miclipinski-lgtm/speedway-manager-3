# Żużelek | Domowy multiplayer dla 2–6 osób

To plan rozwoju po wersji 3.3. Gra w tej wersji działa lokalnie. Poniższe przyciski i funkcje sieciowe trzeba dopiero dodać.

## Pierwszy wieczór ze znajomym

Proponuję prywatny sparing. Twój komputer prowadzi wyścig, a Ty też jedziesz. Kolega dołącza z własnego komputera. Dwa wolne pola można obsadzić AI lub zostawić puste. Sparing nie zapisuje wyników, kontuzji ani wydatków do kariery.

1. Przygotuję dwie identyczne kopie gry do testu, przyciski **Graj ze znajomymi → Utwórz pokój / Dołącz** i sprawdzanie zgodności wersji. Na jednym komputerze sprawdzę połączenie dwóch uruchomionych gier.
2. U siebie rozpakujesz paczkę i prześlesz koledze tę samą wersję. W jednym domu wystarczy wspólna sieć lokalna i adres LAN gospodarza. Jeśli gracie z różnych domów, wykonacie krok 3.
3. Zainstalujcie [Tailscale na Windows](https://tailscale.com/download/windows). Załóż oddzielną sieć prywatną do gry, korzystając z konta osobistego. Przygotuję regułę ograniczającą połączenia gości do komputera gospodarza i portu gry UDP 27015. Zatwierdzisz regułę w panelu, usuwając domyślny szeroki dostęp, i zaprosisz kolegę na jego własne konto. Każdy loguje się sam. Nie trzeba udostępniać hasła ani otwierać portu w routerze.
4. Uruchomisz pokój. Jeżeli Windows wymaga zgody, zatwierdzisz dostęp dla gry ograniczony do tej sieci i portu. W grze wybierzesz tor, warunki i liczbę biegów. Skopiujesz zaproszenie z adresem gospodarza i jednorazowym kodem sesji. Prześlesz je prywatnie.
5. Kolega wklei zaproszenie, wybierze zawodnika i pole. Oboje klikniecie **Gotowy**. Strzałka w górę to gaz, W zwalnia sprzęgło. Gospodarz losuje czas taśmy. Falstarty i wykluczenia rozstrzyga wspólna symulacja.
6. Rozegrajcie 10 biegów, zamieńcie się rolami gospodarza i sprawdźcie start, atak przy krawężniku, styk motocykli i finisz. Przekażecie mi raport opóźnień z gry oraz opis sytuacji, w której obraz się rozjechał. Po sesji zamykasz pokój. Dostęp do sieci możesz cofnąć osobno.

## Co zbuduję i jak to odbierzemy

| Etap | Moja praca | Wasza część i warunek zaliczenia |
|---|---|---|
| 1. Dwie osoby w LAN | Rozszerzę RaceSimulation.Step z jednego sterowanego zawodnika do osobnego zestawu poleceń dla każdego motocykla. Zachowam dotychczasową ścieżkę kariery i testy. Dodam pokój, wybór pól, blokadę duplikatów i rewanż. | Sprawdzicie dwa komputery. Na obu ta sama kolejność, czasy i wykluczenia w 10 kolejnych biegach. |
| 2. Dwa domy | Dodam pomiar opóźnienia, synchronizację zegarów, korektę pozycji, diagnostykę i instrukcję połączenia. | Instalacja, logowanie i zgody na Waszych komputerach. Porównacie starty po zamianie hosta. Cel testowy to ping poniżej 80 ms i brak widocznych skoków przy zwykłej jeździe. |
| 3. Sześć osób | Dodam pięciu klientów, kamerę widza, klasyfikację, harmonogram, ponowne dołączenie między biegami i symulowanych klientów do prób obciążeniowych. | Zaprosisz pięciu znajomych. Próba 30 minut i 12 biegów bez rozbieżności wyników. Każdy jedzie 8 razy. |
| 4. Szóstka na torze | Dodam osobny sparing z sześcioma polami, kontrolę szerokości startu, sześć kolorów, kolizje, kamery, dźwięk i niezależną punktację. | Zdecydujecie, czy chcecie ten wariant. Przetestujecie pierwszy łuk na wąskim i szerokim torze. Obowiązkowo sprawdzimy też, czy tryb ligowy zachował cztery pola. |

**Przykład rotacji dla sześciu osób.** W pierwszym biegu oglądają A i B, w drugim C i D, w trzecim E i F. W kolejnych trójkach zmieniamy pary widzów i pola startowe. Nikt nie czeka dwóch biegów z rzędu. Przy sześciu motocyklach jednocześnie wszyscy jadą w każdym biegu, a wyniki pozostają poza ligą.

## Jak ograniczymy opóźnienia

- [Godot ENet przez UDP](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html). Gospodarz liczy fizykę, stan toru, taśmę, upadki, powtórki i wyniki. Klient przesyła tylko sterowanie przypisanego motocykla. Odrzucamy nieaktualne i nadmiarowe polecenia.
- Na początek proponuję 60 kroków symulacji na sekundę, 30 paczek sterowania i 20 aktualizacji pozycji. Własny motocykl reaguje od razu, a klient później koryguje jego pozycję. Ruch rywali wygładzamy z buforem 80–120 ms. Start, restart i wynik wymagają potwierdzenia odbioru.
- Przed startem mierzymy czas podróży pakietów, synchronizujemy zegary i planujemy wspólny moment pokazania taśmy. Reakcję W oceniamy na osi czasu gospodarza z ograniczoną korektą opóźnienia dla obu stron. Sprawdzę próby tuż przed i tuż po starcie przy symulowanym opóźnieniu 30, 80 i 150 ms oraz utracie 1–3% pakietów.
- Przy rozłączeniu zawodnika sterowanie przejmuje AI do końca biegu. Wyjście gospodarza kończy sesję. Jeśli połączenie przez przekaźnik ma wysoki ping, najpierw sprawdzimy kabel zamiast Wi-Fi i zmianę gospodarza. Wynajęty serwer rozważałabym dopiero po tych próbach.

## Koszty dla sześciu osób

Zakładam prywatną rozgrywkę, sześć istniejących komputerów, internet bez limitu oraz brak płatnego serwera. [Tailscale Personal](https://tailscale.com/pricing) obejmuje do sześciu użytkowników za 0 USD, łącznie z gospodarzem. Siódmy użytkownik lub zastosowanie komercyjne wymagają ponownego sprawdzenia warunków.

| Czas gry | Gospodarz | Każdy z pięciu gości | Razem |
|---|---:|---:|---:|
| 1 godzina | 0,36 zł | 0,36 zł | 2,16 zł |
| Wieczór 2 h | 0,72 zł | 0,72 zł | 4,32 zł |
| 8 wieczorów po 2 h | 5,76 zł | 5,76 zł | 34,56 zł |

To model zużycia prądu przy 300 W na zestaw z monitorem i 1,20 zł/kWh. Własny koszt policzysz mnożąc moc w kW przez czas i cenę kWh z rachunku. Przy 200–450 W za godzinę całej szóstki wychodzi 1,44–3,24 zł. Gospodarz płaci tylko za swój komputer. Koszty zakupu sprzętu, pracy programistycznej i obecnego abonamentu internetowego są poza kalkulacją. Dodatkowy koszt hostingu i licencji sieciowej w tym wariancie wynosi 0 zł miesięcznie.

**Ruch sieciowy dla sześciu jadących.** Zakładam 500 bajtów na aktualizację całego toru z motocyklami i 100 bajtów na sterowanie z narzutem. Przy pięciu klientach wychodzi 500 × 20 × 5 = 50 000 B/s wysyłania oraz 100 × 30 × 5 = 15 000 B/s odbioru u gospodarza. To około 0,40 Mb/s w górę i 0,12 Mb/s w dół, łącznie 234 MB/h u gospodarza oraz 46,8 MB/h u każdego gościa. Na 16 h to odpowiednio 3,74 GB i 0,75 GB. Zaplanowałabym co najmniej dwukrotny zapas. Rozmowa głosowa i pobranie gry są osobno. To szacunki do sprawdzenia w prototypie, szczególnie przy przesyłaniu zmian nawierzchni.

**Pierwsza decyzja po testach.** Jeśli dziesięć biegów we dwójkę daje identyczne wyniki i uczciwy start, przechodzimy do sześciu osób. Jeśli nie, najpierw poprawiam synchronizację. Nie kupuj serwera przed tym testem.

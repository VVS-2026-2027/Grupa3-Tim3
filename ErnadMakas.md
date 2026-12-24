# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ernad Makaš
* **Broj indeksa:** 19814
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `UnclaimedOrderChecker.ExecuteAsync()`

---

## 0. Proširenje metode

Originalna metoda nije sadržavala algoritam preračunavanja, koji zadatak traži. Dodan je obračun naknade za čuvanje nepreuzetih narudžbi (5% iznosa po punom danu kašnjenja, najviše 50%), sa dodatnim if iskazom, a interval čekanja je postao opcionalni parametar konstruktora (zadano 24 h) radi testiranja petlje. Metoda se kompajlira i postojeći testovi iz prvog dijela prolaze.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** 46af67d

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `9` | `[iz alata]` | Roslyn broji dva operatora && u lambdama upita, a ne broji granu izuzetka. |
| **Broj linija koda (LOC)** | - | `[broj]` | - |
| **Indeks održavanja (MI)** | - | `[broj]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[broj]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
 ![KontrolniGraf (CFG)](dodatak_izvjestaju/Ernad/Ernad_KontrolniGraf0.png)
![Code Metrics](dodatak_izvjestaju/Ernad/Ernad_CodeMetrics.png)

n = 17, e = 24, V(G) = e − n + 2 = 9 (8 čvorova odluke + 1).

| # | Putanja | Opis |
| :-: | :--- | :--- |
| P1 | 1→17 | token otkazan prije početka |
| P2 | 1→2→3→9→10→14→16→1→17 | nema narudžbi |
| P3 | 1→2→15→16→1→17 | izuzetak |
| P4 | 1→2→3→4→3→9→10→14→16→1→17 | narudžba bez osobe (provjeriti izvodljivost) |
| P5 | 1→2→3→4→5→6→8→3→9→10→14→16→1→17 | naknada ispod 50% |
| P6 | 1→2→3→4→5→6→7→8→3→9→10→14→16→1→17 | naknada ograničena |
| P7 | 1→2→3→9→10→11→10→14→16→1→17 | korisnik ne postoji |
| P8 | 1→2→3→9→10→11→12→10→14→16→1→17 | korisnik već zaključan |
| P9 | 1→2→3→9→10→11→12→13→10→14→16→1→17 | deaktivacija |

Putanje su bazni skup; stvarni testovi prolaze i kroz prvu petlju prije druge.

### 1.3. Diskusija kvaliteta koda

`[najviše 3 rečenice, nakon mjerenja: V(G), MI, coupling; više odgovornosti (podsjetnici, naknada, deaktivacija); zavisnost od DateTime.Now i baze]`

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `[hash]`

### 2.1. Primijenjene tehnike i pokrivenost

| Tehnika testiranja | Primjenjiva? | Obrazloženje | Testovi |
| :--- | :---: | :--- | :---: |
| Statement coverage | Da | sve izvodljive naredbe | TC02–TC10 |
| Branch coverage | Da | obje grane svake odluke i catch | TC01–TC10 |
| Condition coverage | Da | user != null && !user.LockoutEnabled | TC08–TC10 |
| MCDC coverage | Da | isti uslov, N+1 = 3 testa | TC08, TC09, TC10 |
| Loop coverage | Da | while 0/1/2; foreach 0/1/više | TC01, TC02, TC04, TC07, TC11 |
| Data flow coverage | Da | dani → stopa → UkupnaNaknada | TC06, TC07 |
| Path coverage | Ne | petlje daju beskonačan broj putanja; pokriven bazni skup | TC01–TC10 |

### 2.2. Dizajnirani testni slučajevi

Narudžba ima iznos 30 KM.

| ID | Metoda | Ulaz | Očekivano | Putanja |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | TC01_OtkazanTokenPrijePocetka_PetljaSeNeIzvrsava | otkazan token | nema poruka | P1 |
| TC-02 | TC02_PraznaBaza_NemaPorukaNiNaknade | prazna baza | naknada 0 | P2 |
| TC-03 | TC03_EmailBacaIzuzetak_KorisnikNijeDeaktiviran | email baca izuzetak | nije zaključan | P3 |
| TC-04 | TC04_KasniDvaDana_Naknada10PostoIDeaktivacija | 48 h | 3 KM, deaktivacija | P5, P9 |
| TC-05 | TC05_KasniDvadesetDana_NaknadaOgranicenaNa50Posto | 480 h | 15 KM | P6 |
| TC-06 | TC06_GraniceStope | 12, 240, 264 h | 0, 15, 15 KM | 6→7, 6→8 |
| TC-07 | TC07_TriNarudzbe_NaknadeSeSabiraju | 48, 72, 12 h | 7,5 KM, 3 podsjetnika | petlja |
| TC-08 | TC08_NarudzbaBezKorisnika_NemaDeaktivacije | nepoznat korisnik | nema deaktivacije | P7 |
| TC-09 | TC09_VecZakljucanKorisnik_NemaDeaktivacije | LockoutEnabled = true | nema deaktivacije | P8 |
| TC-10 | TC10_NezakljucanKorisnik_RacunSeZakljucava | 72 h | zaključan | P9 |
| TC-11 | TC11_KratakInterval_PetljaSePonavlja | interval 20 ms | ≥ 2 prolaza | 16→1 |

Napomena: Identity novim korisnicima obično postavlja LockoutEnabled = true, pa se oni nikad ne deaktiviraju (mogući defekt, ponašanje nije mijenjano).

### 2.3. Dokaz izvršavanja i pokrivenosti

![Testovi](dodatak_izvjestaju/Ernad/Testovi.png)
![Pokrivenost](dodatak_izvjestaju/Ernad/CodeCoverage.png)

---

## 3. Code Tuning

**Alat:** BenchmarkDotNet 0.14.0, MemoryDiagnoser, Release, .NET 8, [računar], InMemory baza, 100 i 1000 narudžbi, korisnici već zaključani (mjeri se put čitanja).

| Faza / Tehnika | Commit | Opis | Vrijeme | Memorija | V(G) | MI |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| 0. Baseline | `[hash]` | početno stanje | [ ] | [ ] | [ ] | [ ] |
| 1. EF Core upit | `[hash]` | AsNoTracking i projekcija potrebnih kolona | [ ] | [ ] | [ ] | [ ] |
| 2. Tuning petlje | `[hash]` | N+1 upit i uslov iz petlje zamijenjeni jednim upitom | [ ] | [ ] | [ ] | [ ] |
| 3. Invarijante i akumulator | `[hash]` | vrijeme se čita jednom, zbir ide u lokalnu varijablu | [ ] | [ ] | [ ] | [ ] |

![Benchmark](dodatak_izvjestaju/Ernad/Benchmark.png)

**Commit sa promjenama:** `[hash]`
**Analiza (najviše 4 rečenice):** `[napisati prema izmjerenim vrijednostima]`

---

## 4. Refaktoring

**Finalni commit:** `[hash]`

Stavke checkliste provjeriti na slajdovima predavanja 8-1.

| Br. | Tehnika | Stavka (Predavanje 8-1) | Promjena |
| :-: | :--- | :--- | :--- |
| 1 | Extract Method | Routine Level: Extract a routine | ProvjeriSigurnoAsync, ProvjeriNarudzbeAsync, PosaljiPodsjetnikeAsync, DeaktivirajKorisnikeAsync, IzracunajNaknadu |
| 2 | Replace Magic Number | Data Level: named constant | StopaPoDanu, MaksimalnaStopa, DanaDoDeaktivacije |
| 3 | Substitute Algorithm | Routine Level: simpler algorithm | if ograničenje zamijenjeno sa Math.Min |
| 4 | Rename | Data Level: rename a variable | _context → context, users → korisnici |

| Metrika | Faza 3 | Faza 4 | Δ |
| :--- | :---: | :---: | :---: |
| V(G) glavne metode | [ ] | [ ] | [ ] |
| LOC | [ ] | [ ] | [ ] |
| MI | [ ] | [ ] | [ ] |

![Finalne metrike](dodatak_izvjestaju/Ernad/CodeMetricsFinalno.png)

**Analiza (najviše 3 rečenice):** `[napisati nakon mjerenja]`

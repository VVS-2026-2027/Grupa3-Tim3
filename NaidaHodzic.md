# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Naida [PREZIME]
* **Broj indeksa:** `[INDEKS]`
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `HomeController.VerifyCode(string code)`

---

## 0. Proširenje metode

Originalna metoda je imala dovoljnu kompleksnost (11 prema Code Metrics), ali nije sadržavala petlju ni preračunavanje. Dodana je `foreach` petlja koja broji znakove koji nisu cifre i računanje preostalih sekundi do isteka koda, koje tajmer na stranici sada koristi (ranije se nakon pogrešnog unosa vraćao na 2:00). Postojeće poruke i uslovi nisu mijenjani, a metoda se kompajlira.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `1181863`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `13` | `16` | Razlika +3: alat broji i dva operatora `?.` i jedan `??`, koji u grafu nisu zasebni čvorovi. |
| **Broj linija koda (LOC)** | - | `61 (Source) / 30 (Executable)` | - |
| **Indeks održavanja (MI)** | - | `45` | - |
| **Dubina nasljeđivanja / Coupling** | - | `3 / 11` | Dubina se odnosi na klasu `HomeController`. |

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf](dodatak_izvjestaju/Naida/KontrolniGraf.png)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak_izvjestaju/Naida/CodeMetrics.png)

**Proračun:**

* $n = 26$ čvorova, $e = 37$ grana, $p = 1$
* $V(G) = e - n + 2p = 37 - 26 + 2 = 13$
* $V(G) = $ broj odluka $+ 1 = 12 + 1 = 13$ (čvorovi 2, 6, 7, 8, 10, 13, 14, 15, 17, 19, 20, 23; složeni uslovi su razbijeni na pojedinačne)
* $V(G) = $ broj regija $= 13$ (12 zatvorenih + 1 vanjska)

**Raspisane putanje u kontrolnom grafu:** zbog petlje broj putanja nije ograničen, pa je dat bazni skup od 13 linearno nezavisnih putanja i svih 13 je izvodljivo.

| # | Putanja (čvorovi) | Opis | Test |
| :-: | :--- | :--- | :---: |
| P1 | 1→2→4→5→6→9→26 | nema nijednog podatka | TC01 |
| P2 | 1→2→3→5→6→9→26 | nedostaje sačuvani kod | TC02 |
| P3 | 1→2→4→5→6→7→9→26 | nedostaje vrijeme | TC03 |
| P4 | 1→2→3→5→6→7→8→9→26 | nedostaje email | TC04 |
| P5 | 1→2→3→5→6→7→8→10→11→26 | kod istekao | TC05 |
| P6 | 1→2→3→5→6→7→8→10→12→13→(14→15→13)×6→17→18→19→20→21→22→26 | ispravan kod, email se potvrđuje | TC06 |
| P7 | 1→2→3→5→6→7→8→10→12→13→(14→15→13)×6→17→18→19→22→26 | ispravan kod, korisnik ne postoji | TC07 |
| P8 | 1→2→3→5→6→7→8→10→12→13→(14→15→13)×6→17→18→19→20→22→26 | ispravan kod, email već potvrđen | TC08 |
| P9 | 1→2→3→5→6→7→8→10→12→13→17→23→25→26 | prazan unos | TC09 |
| P10 | 1→2→3→5→6→7→8→10→12→13→14→15→13→17→23→25→26 | jedna cifra, pogrešan kod | TC11 |
| P11 | 1→2→3→5→6→7→8→10→12→13→14→16→13→17→23→24→25→26 | znak ispod 0 | TC14 |
| P12 | 1→2→3→5→6→7→8→10→12→13→14→15→16→13→17→23→24→25→26 | znak iznad 9 | TC15 |
| P13 | 1→2→3→5→6→7→8→10→12→13→(14→15→16→13)×100→17→23→24→25→26 | više neispravnih znakova | TC13 |

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** V(G) = 13 (16 prema alatu) prelazi preporučenu granicu 10, a MI = 45 je ispod prosjeka klase (56), pa je za pokrivanje baznih putanja potreban veći broj testova. Metoda miješa čitanje podataka iz TempData, provjeru isteka, provjeru unosa i potvrdu korisnika. Testiranje otežava direktna zavisnost od `DateTime.UtcNow`, `TempData` i `UserManager`-a.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `a1340e1` (19 testova; regresijski testovi svih verzija: `47470fe`)

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | Izvršavaju se sve naredbe metode. | TC01, TC05, TC06, TC14 |
| **Branch (Decision) coverage** | Da | Prolaze se obje grane svake odluke iz grafa; alat prijavljuje 95,83% zbog dvije neizvodljive grane koje dodaje kompajler (vidjeti 2.3). | TC01–TC10, TC14–TC16, TC19 |
| **Condition coverage** | Da | Svaki pojedinačni uslov ima ishod T i F. | TC02–TC04, TC06–TC08, TC14–TC16 |
| **MCDC coverage** | Da | Tri složena uslova, N + 1 testova za svaki: nedostajući podaci (4), korisnik (3), znak (3). | TC02–TC04 i TC06; TC06–TC08; TC14–TC16 |
| **Loop coverage** | Da | 0, 1, 2, 6 i 100 prolaza; n−1, n, n+1 nisu primjenjivi jer dužina unosa nema gornju granicu. | TC09, TC11, TC12, TC06, TC13 |
| **Data flow coverage** | Da | Def-use parovi za `invalidCharacters` i `codeTime`. | TC09, TC17, TC18 |
| **Path coverage** | Ne | Petlja daje neograničen broj putanja; pokriven je cijeli bazni skup od 13 putanja. | TC01–TC09, TC11, TC13–TC15 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

Ako nije drugačije navedeno, sačuvani kod je `123456` i tek je generisan.

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_NemaPodataka_VracaGresku` | prazan TempData | poruka „Please register again“, 0 s | P1 |
| **TC-02** | `TC02_NedostajeSacuvaniKod_VracaGresku` | bez sačuvanog koda | ista poruka kao TC-01 | P2, MC/DC (T,–,–) |
| **TC-03** | `TC03_NedostajeVrijeme_VracaGresku` | bez vremena | ista poruka kao TC-01 | P3, MC/DC (F,T,–) |
| **TC-04** | `TC04_NedostajeEmail_VracaGresku` | bez emaila | ista poruka kao TC-01 | P4, MC/DC (F,F,T) |
| **TC-05** | `TC05_KodStarijiOdDvijeMinute_VracaIstekao` | kod star 121 s | „Code expired“, 0 s | P5, 10→11 |
| **TC-06** | `TC06_IspravanKod_PotvrdjujeEmail` | `123456`, nepotvrđen korisnik | `VerificationSuccess`, email potvrđen, 1 ažuriranje | P6, MC/DC (F,F,F) i (T,T) |
| **TC-07** | `TC07_KorisnikNePostoji_NemaAzuriranja` | `123456`, korisnik ne postoji | `VerificationSuccess`, 0 ažuriranja | P7, MC/DC (F,–) |
| **TC-08** | `TC08_KorisnikVecPotvrdjen_NemaAzuriranja` | `123456`, potvrđen korisnik | `VerificationSuccess`, 0 ažuriranja | P8, MC/DC (T,F) |
| **TC-09** | `TC09_PrazanKod_PetljaNulaProlaza` | prazan tekst | pogrešan kod, bez Hint-a | P9, petlja 0 |
| **TC-10** | `TC10_KodNull_PetljaNulaProlaza` | `null` | pogrešan kod, bez Hint-a | P9, grana `??` |
| **TC-11** | `TC11_JednaCifra_PetljaJedanProlaz` | `1` | pogrešan kod | P10, petlja 1 |
| **TC-12** | `TC12_DvijeCifre_PetljaDvaProlaza` | `12` | pogrešan kod | petlja 2, 13→14→15→13 |
| **TC-13** | `TC13_DugUnos_PetljaMnogoProlaza` | 100 × `x` | Hint: 100 neispravnih | P13, petlja 100 |
| **TC-14** | `TC14_ZnakIspodNule_BrojiSeKaoNeispravan` | `/` | Hint: 1 neispravan | P11, MC/DC (T,–) |
| **TC-15** | `TC15_ZnakIznadDevet_BrojiSeKaoNeispravan` | `:` | Hint: 1 neispravan | P12, MC/DC (F,T) |
| **TC-16** | `TC16_GranicneCifre_NisuNeispravne` | `09` | pogrešan kod, bez Hint-a | 14→15→13, MC/DC (F,F) |
| **TC-17** | `TC17_MjesovitUnos_BrojNeispravnihSeSabira` | `12a-4 ` | Hint: 3 neispravna | 12→16→23→24, tok invalidCharacters |
| **TC-18** | `TC18_PogresanKod_RacunaPreostaloVrijeme` | `000000`, kod star 50 s | preostalo oko 70 s | 3→7→10→25, tok codeTime |
| **TC-19** | `TC19_KodPredIstekom_JosVrijedi` | `123456`, kod star 115 s | `VerificationSuccess` | P6, 10→12 |

### 2.3. Dokaz izvršavanja i pokrivenosti

![Testovi](dodatak_izvjestaju/Naida/Testovi.png)

![Pokrivenost po metodama](dodatak_izvjestaju/Naida/CodeCoverageMetrike.png)

![Pokrivenost metode 1/2](dodatak_izvjestaju/Naida/CodeCoverage.png)

![Pokrivenost metode 2/2](dodatak_izvjestaju/Naida/CodeCoverage2.png)

Za metodu `VerifyCode` postignuto je 100% pokrivenosti linija i 95,83% pokrivenosti grana (46 od 48, coverlet + ReportGenerator). Dvije nepokrivene grane su na liniji 233: `codeTime` je tipa `DateTime?`, pa kompajler dodaje provjeru na `null`, a taj slučaj je već odbijen u uslovu na liniji 225 i zato je neizvodljiv.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`, Release, 100.000 poziva zagrijavanja i 15 × 100.000 mjerenih poziva po scenariju; prikazan je medijan.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Prikazan je scenarij sa pogrešnim kodom, a u zagradi scenarij sa ispravnim kodom.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (B) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `1181863` | Početno stanje metode | `0,419 (0,380)` | `224 (384)` | `16` | `45` |
| **1. Tuning logičkih izraza: prestani testirati kad je odgovor poznat** | `55461f6` | Ispravan kod se provjerava prije petlje, pa se petlja tada preskače (`VerifyCode1`). | `0,414 (0,387)` | `224 (384)` | `16` | `45` |
| **2. Tuning petlji: minimiziranje rada unutar petlje** | `914e100` | Dva poređenja znaka zamijenjena su jednim, `(uint)(c - '0') > 9` (`VerifyCode2`). | `0,420 (0,384)` | `224 (384)` | `15` | `45` |
| **3. Tuning specifičan za .NET i eliminacija ponovljenog podizraza** | `a031d8f` | `TempData.Peek` zamjenjuje čitanje i `Keep`, datum se ne pretvara u tekst i nazad, a proteklo vrijeme se računa jednom (`VerifyCode3`). | `0,129 (0,124)` | `160 (320)` | `16` | `45` |

![Rezultati benchmarka](dodatak_izvjestaju/Naida/Benchmark.png)

Kompletni rezultati: [BenchmarkRezultati.md](dodatak_izvjestaju/Naida/BenchmarkRezultati.md)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `a031d8f` (benchmark: `e5dc099`)

**Kratka analiza (maksimalno 4 rečenice):** Tuning 1 i 2 nisu dali mjerljivo ubrzanje (0,419 → 0,414 → 0,420 µs), jer unos ima samo šest znakova, pa petlja čini zanemariv dio vremena. Tuning 3 je smanjio vrijeme za oko 69% (0,420 → 0,129 µs) i memoriju za oko 29% (224 → 160 B), jer se datum više ne pretvara u tekst i nazad, a `TempData` se čita bez dodatnih `Keep` poziva. V(G) je u fazi 2 pao na 15 jer su dva poređenja spojena u jedno, a u fazi 3 se vratio na 16 zbog dodatnog uslova za tip sačuvanog datuma. MI je ostao 45 jer su obim i struktura metode gotovo isti, pa brži kod ovdje nije ujedno i čitljiviji.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `47470fe`

Refaktorisana verzija je `VerifyCode4`, nastala iz `VerifyCode3`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level, stavka 1: *Extract a routine* (slajd 24); razlog: *A routine is too long* (slajd 5) | Izdvojene su `ReadCodeTime`, `CountInvalidCharacters`, `IncorrectCode` i `ConfirmEmailAsync`. |
| **2.** | Decompose Conditional | Statement Level, stavka 2: *Move a complex boolean expression into a well-named boolean function* (slajd 21) | Uslovi za istek i cifru su u `IsCodeExpired` i `IsDigit`. |
| **3.** | Replace Magic Number | Data Level, stavka 1: *Replace a magic number with a named constant* (slajd 18) | Broj 120 i tekstovi poruka su konstante (`CodeValiditySeconds`, `IncorrectCodeMessage`...). |
| **4.** | Return Early | Statement Level, stavka 5: *Return as soon as you know the answer* (slajd 21) | Pogrešan kod i nepostojeći korisnik odmah završavaju metodu, bez ugniježđenih `if` blokova. |
| **5.** | Uklanjanje dupliranog koda | Routine Level, stavka 1: *Extract a routine* (slajd 24); razlog: *Code is duplicated* (slajd 4) | Postavljanje poruke i vremena, ponovljeno tri puta, sada je u `VerificationError`. |
| **6.** | Introduce Variable | Data Level, stavka 5: *Introduce an intermediate variable* (slajd 18) | Izraz za preostalo vrijeme ima ime `remainingSeconds`. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `16` | `8` | `-8` |
| **Broj linija koda (LOC executable)** | `29` | `10` | `-19` |
| **Indeks održavanja (MI)** | `45` | `59` | `+14` |

**Screenshot finalnog stanja Code Metrics alata:**
![Metrike nakon refaktoringa](dodatak_izvjestaju/Naida/CodeMetricsFinalno.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** Regresijski testovi prolaze nad svih pet verzija, a brzina i memorija su ostale na nivou faze 3 (0,122 µs, 160 B). Kompleksnost glavne metode je pala sa 16 na 8, a MI je porastao sa 45 na 59, jer svaka pomoćna metoda ima jednu odgovornost. Zbir kompleksnosti glavne i pomoćnih metoda je 23, jer refaktoring raspoređuje grananja u manje metode, a ne briše ih.

# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Haris Tucaković
* **Broj indeksa:** `19590`
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `HomeController.SearchResults()`

---

## 0. Proširenje metode

Prije proširenja metoda je imala ručni McCabe 13, ali nije imala petlju ni preračunavanje rezultata. Dodao sam `foreach` za minimum, maksimum i zbir cijena te izračun prosjeka nakon petlje. Prazna pretraga zadržava postojeću poruku, a filteri rade kao prije.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `1f11dab`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 17 | 21 (Roslyn CLI) | Roslyn broji još tri `\|\|` i jedan `&&` u predikatima upita. |
| **Broj linija koda (LOC)** | - | 79 izvornih / 42 izvršne | - |
| **Indeks održavanja (MI)** | - | 39 | - |
| **Dubina nasljeđivanja / Coupling** | - | 3 (klasa) / 16 (metoda) | - |

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):** Ručni crtež treba priložiti. [Digitalni CFG](dodatak_izvjestaju/Haris_Tucakovic/KontrolniGraf.svg)
* **Screenshot IDE Code Metrics alata:** IDE snimak treba priložiti. [Roslyn CLI izlaz](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/roslyn-baseline.log)
* **Raspisane putanje u kontrolnom grafu:** $V(G) = E - N + 2 = 45 - 30 + 2 = 17$. [Oblici putanja i 17 nezavisnih putanja](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/putanje.md)

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** Za baznu pokrivenost toka akcije treba 17 nezavisnih putanja. Uz MI 39, cjenovni filter i računanje statistike imaju smisla kao zasebne metode.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `d7a5e0c`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | / | `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts`, `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` |
| **Branch (Decision) coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_PriceSequence_ReturnsExpectedStatistics`, `SearchResults_NoMatches_OmitsPriceStatistics` |
| **Condition coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` |
| **MCDC coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` |
| **Loop coverage** | Da | / | `SearchResults_NoMatches_OmitsPriceStatistics`, `SearchResults_PriceSequence_ReturnsExpectedStatistics` |
| **Data flow coverage** | Da | / | `SearchResults_PriceSequence_ReturnsExpectedStatistics`, `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |
| **Path coverage** | Ne | Broj prolaza petlje zavisi od broja rezultata. Izvršeno je 17 nezavisnih putanja. | TC-01 do TC-03 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch` | 13 kombinacija filtera, jedan proizvod cijene 20 | ID 1, sve četiri vrijednosti 20 | P01–P13 |
| **TC-02** | `SearchResults_NoMatches_OmitsPriceStatistics` | Prazna baza ili upit bez pogodaka | Prazna lista, statistika `null` | P14 |
| **TC-03** | `SearchResults_PriceSequence_ReturnsExpectedStatistics` | 1, 2 ili 4 proizvoda, različite i jednake cijene | Za 10 i 20, min. 10, maks. 20, prosjek 15, zbir 30 | P01, P15–P17, četiri prolaza kroz 21–26 |
| **TC-04** | `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` | Boje red/yellow, raspon 10–20 USD | ID-jevi 1, 2 i 4, min. 10, maks. 20, prosjek 50/3, zbir 50 | 7→8→9, 12→13→14→15→16→17, tri prolaza kroz 21–26 |
| **TC-05** | `SearchResults_LegacyPriceFormats_PreserveProductSelection` | Rubni unosi, npr. `2USD0` i `10--20` | Isti ID-jevi kao u baselineu i izvorni unos u `ViewData` | 13–19 |

[Matrice uslova, MC/DC i toka podataka](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/matrice.md) · [White-box testovi](Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/HarisTest/Projekat2/HomeControllerSearchStatisticsTests.cs)

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**

Na baselineu su prošla 63 slučaja. Coverlet za `SearchResults` bilježi 100% linija i 42/42 grane. [VSTest TRX](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/pretraga.trx) · [Cobertura XML](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/coverage.cobertura.xml)

![VSTest nakon integracije](dodatak_izvjestaju/Haris_Tucakovic/Testovi.png)

![Pokrivenost metode u ReportGeneratoru](dodatak_izvjestaju/Haris_Tucakovic/CodeCoverage.png)

[Završni build, testovi i provjera MVC rute](dodatak_izvjestaju/Haris_Tucakovic/ZavrsnaProvjera.log)

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`, 600 zagrijavajućih poziva i 7 × 1200 mjerenih poziva po scenariju u Release konfiguraciji na EF Core InMemory. [Svi scenariji, sirovi rezultati i pokretač](dodatak_izvjestaju/Haris_Tucakovic/03-tuning/mjerenje.md)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Medijani su za poziv bez filtera i za cjenovni raspon u zagradi, oba nad katalogom od 16 proizvoda. Verzije `SearchResults1`, `SearchResults2` i `SearchResults3` dostupne su u navedenim commitovima.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `1f11dab` | Početno stanje metode | 62,502 (119,143) µs | 54.914,5 (63.609,2) B | 21 | 39 |
| **1. Upit bez praćenja** | `c39d182` | Čita rezultate pomoću `AsNoTracking()`. | 40,501 (90,430) µs | 41.013,2 (50.474,9) B | 21 | 40 |
| **2. Parsiranje pomoću spanova** | `7801aeb` | Parsira tipične cijene pomoću `ReadOnlySpan<char>`. | 40,943 (90,146) µs | 41.013,2 (50.306,9) B | 21 | 39 |
| **3. Kompilirani upit** | `0228d23` | Izvršava upit bez filtera preko unaprijed kompiliranog delegata. | 37,532 (88,930) µs | 39.349,2 (50.306,9) B | 22 | 38 |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `0228d23`

**Kratka analiza (maksimalno 4 rečenice):** Na 256 proizvoda upit bez praćenja smanjio je medijan sa 489,295 na 127,512 µs. Span je kod raspona uštedio 168 B po pozivu, uz preklapanje izmjerenih vremena. Kompilirani upit skratio je pretragu bez filtera na InMemory provideru. Dodatna odluka u fazi 3 podigla je McCabe sa 21 na 22 i spustila MI sa 39 na 38.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `ef9324f`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract a routine | Nivo metode, stavka 1 (slajd 24) | Izdvojeni su cjenovni filter i računanje statistike. |
| **2.** | Return as soon as you know the answer | Nivo iskaza, stavka 5 (slajd 21) | Neaktivan filter odmah vraća postojeći upit, a prazna lista statistiku `null`. |
| **3.** | Rename a variable with a clearer or more informative name | Nivo podataka, stavka 2 (slajd 18) | `filteredProducts` označava upit koji se dopunjava. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 22 | 11 | −11 |
| **Broj linija koda (LOC)** | 83 izvorne | 44 izvorne | −39 |
| **Indeks održavanja (MI)** | 38 | 47 | +9 |

**Screenshot finalnog stanja Code Metrics alata:** IDE snimak treba priložiti. [Roslyn CLI izlaz nakon refaktoringa](dodatak_izvjestaju/Haris_Tucakovic/04-refaktoring/roslyn.log)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `SearchResults3` je kraća jer su cjenovni filter i statistika izdvojeni. Pomoćne metode imaju McCabe 8 i 5, a ponašanje pretrage potvrđuju regresijski testovi.

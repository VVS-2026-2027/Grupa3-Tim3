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

* **Rukom nacrtan kontrolni graf (CFG):** Ručni crtež treba priložiti. [Digitalni CFG](dodatak_izvjestaju/Haris/KontrolniGraf.svg)
* **Screenshot IDE Code Metrics alata:** IDE snimak treba priložiti. [Roslyn, odjeljak Baseline](dodatak_izvjestaju/Haris/CodeMetrics.log)
* **Raspisane putanje u kontrolnom grafu:** Graf normalnog toka ima 30 čvorova, 45 grana i jednu povezanu komponentu. Zato je $V(G) = E - N + 2 = 45 - 30 + 2 = 17$, odnosno 16 odluka plus 1.

Tekst, vrsta, boja, kategorija i cijena obrađuju se redom prije učitavanja rezultata u čvoru 20. Liste vrste i boje mogu biti `null`, prazne ili popunjene. Cijena ima sedam ishoda, od praznog unosa do valjanog raspona. Petlja potom prolazi kroz 21–26 za svaki rezultat. Nakon posljednjeg prolaza ide 21→27→29→30, a za praznu listu 21→27→28→30.

**Izvodive nezavisne putanje (17).** Ostali filteri su `null`. Proizvod cijene 20 ima naziv `Target`, vrstu `Rose`, boju `Red` i kategoriju `Bouquet`. Vektori prolaza kroz grane imaju rang 17. [Izvor CFG-a](Implementacija/Cvjecara_Latica/AlatiHaris/KontrolniGraf.dot) · [Provjera putanja](Implementacija/Cvjecara_Latica/AlatiHaris/provjeri_cfg.py)

| Putanja | Ulaz i cijene rezultata | Čvorovi |
| --- | --- | --- |
| P01 | Svi filteri null; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P02 | query=Target; [20] | 1 → 2 → 3 → 4 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P03 | flowerTypes=[]; [20] | 1 → 2 → 4 → 5 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P04 | flowerTypes=[rose]; [20] | 1 → 2 → 4 → 5 → 6 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P05 | colors=[]; [20] | 1 → 2 → 4 → 7 → 8 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P06 | colors=[red]; [20] | 1 → 2 → 4 → 7 → 8 → 9 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P07 | category=bouquet; [20] | 1 → 2 → 4 → 7 → 10 → 11 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P08 | price=bad; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 18 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P09 | price=20; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 18 → 19 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P10 | price=10-20-30; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 14 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P11 | price=bad-20; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 14 → 15 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P12 | price=10-bad; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 14 → 15 → 16 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P13 | price=10-20; [20] | 1 → 2 → 4 → 7 → 10 → 12 → 13 → 14 → 15 → 16 → 17 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P14 | Nema proizvoda | 1 → 2 → 4 → 7 → 10 → 12 → 20 → 21 → 27 → 28 → 30 |
| P15 | [10,20] | 1 → 2 → 4 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 22 → 24 → 25 → 26 → 21 → 27 → 29 → 30 |
| P16 | [20,10] | 1 → 2 → 4 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 22 → 23 → 24 → 26 → 21 → 27 → 29 → 30 |
| P17 | [20,20] | 1 → 2 → 4 → 7 → 10 → 12 → 20 → 21 → 22 → 23 → 24 → 25 → 26 → 21 → 22 → 24 → 26 → 21 → 27 → 29 → 30 |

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

[White-box testovi](Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/HarisTest/Projekat2/HomeControllerSearchStatisticsTests.cs)

**Uslovi i MC/DC**

`–` označava operand koji kratki spoj preskače u C# toku akcije. Oznake P su iz sekcije 1.2. P01–P13 izvršava `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, P14 izvršava `SearchResults_NoMatches_OmitsPriceStatistics`, a P15–P17 izvršava `SearchResults_PriceSequence_ReturnsExpectedStatistics`. CSV s četiri proizvoda provjerava i selektivnost filtera kroz očekivane ID-jeve.

| Odluka | Uslovi s odlukom | MC/DC parovi |
| --- | --- | --- |
| Vrsta, 4 → 5 | P01 `F,– → F`, P03 `T,F → F`, P04 `T,T → T` | P04/P01 za provjeru null, P04/P03 za sadržaj |
| Boja, 7 → 8 | P01 `F,– → F`, P05 `T,F → F`, P06 `T,T → T` | P06/P01 za provjeru null, P06/P05 za sadržaj |
| Raspon, 14 → 15 → 16 | P10 `F,–,– → F`, P11 `T,F,– → F`, P12 `T,T,F → F`, P13 `T,T,T → T` | P13/P10 za broj dijelova, P13/P11 za minimum, P13/P12 za maksimum |

Za tekstualni OR svaki par posmatra isti proizvod: `QueryName` i `QueryColor` koriste proizvod **1**, `QueryDescription` proizvod **2**, a `QueryFlowerType` proizvod **3**. U svakom je odabran upit koji se podudara samo u odgovarajućem polju tog proizvoda. Drugi član svakog para je `QueryNoMatch`, za koji su sva četiri uslova logički lažna. Na SQL Serveru je predmet provjere rezultat predikata, a C# redoslijed kratkog spoja ostaje dio toka unutar akcije za njene neposredne odluke.

Cjenovni AND: za cijenu 20, `10-20 USD` daje `T,T`, `30-10` daje lažnu donju granicu, a za cijenu 30 i `10-20 USD` gornja je lažna uz istinitu donju. Granice 10 i 20 provjerava `PriceInclusiveRange`.

**Tok podataka (def-use)**

| Podatak | Definicija i upotreba | Dokaz |
| --- | --- | --- |
| `products` | Početni `DbSet` i ponovno vezivanje nakon aktivnih filtera, upotreba u idućem filtru i na `ToList()` | P01, P02, P04, P06, P07, P09, P13 i CSV `CombinedFilters` |
| `min`, `max`, `exact` | Postavlja ih `TryParse`. Predikat koristi vrijednosti na uspješnoj grani; neuspjeh preskače predikat | P08–P13 i CSV s valjanim, nevaljanim i obrnutim rasponom |
| `minimum`, `maximum` | Početne vrijednosti i ažuriranja ulaze u sljedeći uslov i nepraznu statistiku | P15–P17 i slučaj s četiri proizvoda |
| `total`, `results.Count` | Zbir prethodnog prolaza ulazi u sljedeći; broj proizvoda određuje ima li statistike i nazivnik prosjeka | P14–P17 i `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**

Na baselineu su prošla 63 slučaja. Coverlet za `SearchResults` bilježi 100% linija i 42/42 grane. [VSTest TRX](dodatak_izvjestaju/Haris/Pretraga.trx) · [Cobertura XML](dodatak_izvjestaju/Haris/CodeCoverage.cobertura.xml)

![VSTest nakon integracije](dodatak_izvjestaju/Haris/Testovi.png)

![Pokrivenost metode u ReportGeneratoru](dodatak_izvjestaju/Haris/CodeCoverage.png)

U svakoj od tri faze tuninga prošla su 63 testa pretrage. Nakon integracije Release build je prošao sa 0 grešaka, a kompletan suite imao je 688 prolaza i jedan preskočen test. Prošlo je svih 187 Harisovih testova, a sva tri lokalna HTTP zahtjeva vratila su 200. Izvorni zapis provjere je u commitu `3e1ef06`.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`, 600 zagrijavajućih poziva i 7 × 1200 mjerenih poziva po scenariju u Release konfiguraciji na EF Core InMemory. [Svi scenariji, sirovi rezultati i pokretač](dodatak_izvjestaju/Haris/BenchmarkRezultati.md)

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

**Screenshot finalnog stanja Code Metrics alata:** IDE snimak treba priložiti. [Roslyn, odjeljak Refaktoring](dodatak_izvjestaju/Haris/CodeMetrics.log)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `SearchResults3` je kraća jer su cjenovni filter i statistika izdvojeni. Pomoćne metode imaju McCabe 8 i 5, a ponašanje pretrage potvrđuju regresijski testovi.

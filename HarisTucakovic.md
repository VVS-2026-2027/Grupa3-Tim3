# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Haris Tucaković
* **Broj indeksa:** `19590`
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `HomeController.SearchResults()`

---

## 0. Proširenje metode

Prvobitna metoda imala je ručni McCabe 13. Da bi metoda sadržavala petlju i preračunavanje rezultata, dodao sam `foreach` za računanje najniže i najviše cijene te zbira, a nakon petlje računam prosjek. Statistika se prikazuje samo kada pretraga vrati proizvode.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `1f11dab`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 17 | 21 | Visual Studio broji tri operatora `\|\|` u tekstualnom predikatu i jedan `&&` u predikatu raspona cijena. U ručnom grafu predikati su dio čvorova koji sastavljaju upit. |
| **Broj linija koda (LOC)** | – | 78 izvornih / 40 izvršnih | – |
| **Indeks održavanja (MI)** | – | 40 | – |
| **Dubina nasljeđivanja / Class Coupling** | – | 3 / 16 | Dubina se odnosi na `HomeController`, a Coupling na metodu `SearchResults`. |

### 1.2. Kontrolni graf i IDE Code Metrics

![Rukom nacrtan kontrolni graf za HomeController.SearchResults](dodatak_izvjestaju/Haris/KontrolniGraf.png)

![Visual Studio Code Metrics s označenom metodom SearchResults](dodatak_izvjestaju/Haris/CodeMetrics.png)

Graf normalnog toka ima 30 čvorova, 45 grana i jednu povezanu komponentu. Ručni McCabe iznosi $V(G) = E - N + 2P = 45 - 30 + 2 \cdot 1 = 17$, što odgovara broju od 16 odluka uvećanom za 1.

Svih 17 putanja u tabeli je izvodivo i linearno nezavisno. Filteri koji nisu navedeni imaju vrijednost `null`. Proizvod cijene 20 u slučajevima s jednim rezultatom ima naziv `Target`, vrstu `Rose`, boju `Red` i kategoriju `Bouquet`.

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

Visoka ciklomatska kompleksnost i MI 40 odražavaju više odgovornosti u jednoj metodi. Cjenovni filter i računanje statistike mogu se izdvojiti u zasebne metode radi lakšeg razumijevanja toka pretrage.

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
| **TC-06** | `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` | CSV slučajevi za tekst, cijenu i kombinovane filtere | Očekivani ID-jevi i vrijednosti filtera u `ViewData` | Predikati u čvorovima 3, 6, 9, 11, 17 i 19 |

[White-box testovi](Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/HarisTest/Projekat2/HomeControllerSearchStatisticsTests.cs), [testovi pretrage](Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/HarisTest/HomeControllerSearchTests.cs) i [CSV podaci](Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/TestData/Haris/search_results.csv).

**Uslovi i MC/DC**

`–` označava preskočen operand. Kod provjera lista i parsiranja raspona parovi ispod koriste maskirajući MC/DC. Kada je raniji uslov lažan, kasniji operandi ne utiču na odluku.

| Odluka | Uslovi s odlukom | MC/DC parovi |
| --- | --- | --- |
| Vrsta, 4 → 5 | P01 `F,– → F`, P03 `T,F → F`, P04 `T,T → T` | P04/P01 za provjeru null, P04/P03 za sadržaj |
| Boja, 7 → 8 | P01 `F,– → F`, P05 `T,F → F`, P06 `T,T → T` | P06/P01 za provjeru null, P06/P05 za sadržaj |
| Raspon, 14 → 15 → 16 | P10 `F,–,– → F`, P11 `T,F,– → F`, P12 `T,T,F → F`, P13 `T,T,T → T` | P13/P10 za broj dijelova, P13/P11 za minimum, P13/P12 za maksimum |

Za tekstualni OR, `QueryName` i `QueryColor` mijenjaju po jedan uslov za proizvod 1, `QueryDescription` za proizvod 2, a `QueryFlowerType` za proizvod 3. Svaki slučaj se poredi s `QueryNoMatch` za isti proizvod, gdje su sva četiri uslova lažna.

CSV slučaj `PriceSinglePointRange` koristi raspon `20-20`. Uslovi su A (`cijena >= 20`) i B (`cijena <= 20`).

| Cijena | Logičke vrijednosti A, B | Odluka |
| :--- | :---: | :---: |
| 10 | F, T | F |
| 20 | T, T | T |
| 30 | T, F | F |

Par 10 i 20 pokazuje uticaj A, a par 20 i 30 uticaj B. Pri C# kratkom spoju za cijenu 10 operandi se izvrše kao `F,–`. Drugo poređenje je logički tačno iako se preskače. Kod SQL prevoda provjerava se ishod predikata, jer redoslijed evaluacije određuje baza.

**Tok podataka (def-use)**

| Podatak | Definicija i upotreba | Dokaz |
| --- | --- | --- |
| `products` | Početni `DbSet` i ponovno vezivanje nakon aktivnih filtera, upotreba u idućem filtru i na `ToList()` | P01, P02, P04, P06, P07, P09, P13 i CSV `CombinedFilters` |
| `min`, `max`, `exact` | Postavlja ih `TryParse`. Predikat koristi vrijednosti na uspješnoj grani; neuspjeh preskače predikat | P08–P13 i CSV s valjanim, nevaljanim i obrnutim rasponom |
| `minimum`, `maximum` | Početne vrijednosti i ažuriranja ulaze u sljedeći uslov i nepraznu statistiku | P15–P17 i slučaj s četiri proizvoda |
| `total`, `results.Count` | Zbir prethodnog prolaza ulazi u sljedeći; broj proizvoda određuje ima li statistike i nazivnik prosjeka | P14–P17 i `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |

### 2.3. Dokaz izvršavanja i pokrivenosti

Coverlet je za početni `SearchResults` zabilježio 100% linija i 42/42 grane.

![VSTest s ukupno 187 prolaznih Harisovih testova](dodatak_izvjestaju/Haris/Testovi.png)

![Pokrivenost metode u ReportGeneratoru](dodatak_izvjestaju/Haris/CodeCoverage.png)

Na commitu `1591bab` prošla su sva 63 testna slučaja pretrage. Testovi porede prikazane proizvode, filtere i statistiku svih pet verzija. Ruta `/Home/SearchResults` koristi `SearchResults4`.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`, 600 zagrijavajućih poziva i 7 × 1200 mjerenih poziva po scenariju u Release konfiguraciji na EF Core InMemory. [Rezultati svih scenarija i pokretanje benchmarka](dodatak_izvjestaju/Haris/BenchmarkRezultati.md)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Prikazani su medijani za pretragu bez filtera i, u zagradi, za cjenovni raspon nad istih 16 proizvoda. Commitovi označavaju uvođenje pojedinih faza. Benchmark svih pet verzija ponovljen je na `1591bab`, a kompleksnost i MI očitani su sa snimaka iz Visual Studija.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `1f11dab` | `SearchResults` s proračunom statistike. | 61,258 (113,732) µs | 54.914,5 (63.609,2) B | 21 | 40 |
| **1. Upit bez praćenja** | `c39d182` | `SearchResults1` čita rezultate pomoću `AsNoTracking()`. | 41,536 (89,738) µs | 41.013,2 (50.474,9) B | 21 | 40 |
| **2. Parsiranje pomoću spanova** | `7801aeb` | `SearchResults2` koristi `ReadOnlySpan<char>` za tipične cijene. | 42,356 (84,624) µs | 41.013,2 (50.594,9) B | 21 | 39 |
| **3. Kompilirani upit** | `0228d23` | `SearchResults3` koristi kompilirani upit bez aktivnih filtera. | 35,966 (86,323) µs | 39.349,2 (50.306,9) B | 22 | 38 |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `0228d23`

Isključivanje praćenja smanjilo je medijan bez filtera za 256 proizvoda sa 463,455 na 128,462 µs uz isti McCabe i MI. Parsiranje pomoću spanova ubrzalo je pretragu po rasponu za 16 proizvoda uz 120 B više alokacije po pozivu, a MI je pao sa 40 na 39 uz isti McCabe. Kompilirani upit smanjio je medijan bez filtera za 16 proizvoda sa 42,356 na 35,966 µs. Odabir između kompiliranog i običnog upita povećao je McCabe sa 21 na 22, a MI je pao sa 39 na 38.

---

## 4. Refaktoring

**Commit refaktoringa** `ef9324f`. Na commitu `1591bab` verzije su dostupne zajedno kao metode parcijalne klase `HomeController`, a refaktorisana metoda je `SearchResults4`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract a routine | Nivo metode, stavka 1 (slajd 24) | Izdvojeni su cjenovni filter i računanje statistike. |
| **2.** | Return as soon as you know the answer | Nivo iskaza, stavka 5 (slajd 21) | Neaktivan filter odmah vraća postojeći upit, a prazna lista statistiku `null`. |
| **3.** | Rename a variable with a clearer or more informative name | Nivo podataka, stavka 2 (slajd 18) | `filteredProducts` označava upit koji se dopunjava. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Verzija ili promjena | Indeks održavanja (MI) | Ciklomatska kompleksnost ($V(G)$) | Class Coupling | Izvorne linije | Izvršne linije |
| :--- | ---: | ---: | ---: | ---: | ---: |
| `SearchResults` | 40 | 21 | 16 | 78 | 40 |
| `SearchResults1` | 40 | 21 | 17 | 78 | 40 |
| `SearchResults2` | 39 | 21 | 20 | 80 | 42 |
| `SearchResults3` | 38 | 22 | 24 | 84 | 45 |
| `SearchResults4` | 47 | 11 | 21 | 45 | 25 |
| **Ukupna promjena (0 → 4)** | +7 | −10 | +5 | −33 | −15 |
| **Refaktoring (3 → 4)** | +9 | −11 | −3 | −39 | −20 |

![Visual Studio Code Metrics s označenom metodom SearchResults4](dodatak_izvjestaju/Haris/CodeMetricsFinalno.png)

### 4.3. Zaključak o refaktoringu

Izdvojene metode `ApplyPriceFilter` i `CalculateSearchPriceStatistics` imaju McCabe 8 i 5, pa se 21 odluka iz faze 3 u finalnoj verziji raspoređuje između akcije i dviju pomoćnih metoda prema formuli $(11-1) + (8-1) + (5-1) = 21$. Obje faze koriste i postojeći `TryParseSearchPrice`, čiji je McCabe 3. Za pretragu bez filtera nad 16 proizvoda medijan poslije refaktoringa iznosi 35,386 µs prema 35,966 µs u fazi 3, a regresijski testovi potvrđuju isto ponašanje.

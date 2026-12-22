# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Haris Tucaković
* **Broj indeksa:** [Unijeti broj indeksa]
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `HomeController.SearchResults()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira.

Postojeća metoda ima ručni McCabe 13 i sastavlja upit s filterima. Proširio sam je jednom `foreach` petljom koja računa minimum, maksimum i zbir prikazanih cijena, dok se prosjek dobija dijeljenjem zbira brojem rezultata. Prazna lista zadržava postojeću poruku, a rezultati s proizvodima prikazuju četiri vrijednosti u USD. [Izlaz kompilacije i testova](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/build-i-testovi.log)

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `1f11daba900d09ca1c9405dd5bff330325b742fa`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 17 | 21 (Roslyn CLI) | Roslyn broji i četiri logička operatora u predikatima upita. |
| **Broj linija koda (LOC)** | - | 79 izvornih / 42 izvršne | - |
| **Indeks održavanja (MI)** | - | 39 | - |
| **Dubina nasljeđivanja / Coupling** | - | 3 (klasa) / 16 (metoda) | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):**
  [Numerisani graf za ručno precrtavanje](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/cfg.svg). [Ručni crtež treba priložiti.]
* **Screenshot IDE Code Metrics alata:**
  [Roslyn CLI izlaz](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/roslyn-baseline.log). [IDE snimak treba priložiti.]
* **Raspisane putanje u kontrolom grafu:** [Proračun, oblici putanja i 17 nezavisnih putanja](dodatak_izvjestaju/Haris_Tucakovic/01-mccabe/putanje.md)

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** Baza putanja za graf toka akcije ima 17 nezavisnih putanja. Indeks održavanja 39 prati metodu koja na jednom mjestu gradi upit, računa statistiku i priprema pogled. Cjenovni filter i izračun statistike su kandidati za izdvajanje.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `d7a5e0c`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | / | `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData`, `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |
| **Branch (Decision) coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_PriceSequence_ReturnsExpectedStatistics`, `SearchResults_NoMatches_OmitsPriceStatistics` |
| **Condition coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` |
| **MCDC coverage** | Da | / | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, `SearchResults_CsvFilters_ReturnsExpectedProductsAndViewData` |
| **Loop coverage** | Da | / | `SearchResults_NoMatches_OmitsPriceStatistics`, `SearchResults_PriceSequence_ReturnsExpectedStatistics` |
| **Data flow coverage** | Da | / | `SearchResults_PriceSequence_ReturnsExpectedStatistics`, `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts`, `SearchResults_LegacyPriceFormats_PreserveProductSelection` |
| **Path coverage** | Ne | Iscrpna pokrivenost ima proizvoljan broj prolaza petlje u modelu; pokriveno je 17 izvodivih nezavisnih putanja. | Testovi iz redova TC-01 do TC-03. |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch` | Trinaest izolovanih kombinacija filtera nad jednim proizvodom cijene 20. | ID 1; minimum, maksimum, prosjek i zbir su 20. | P01–P13 |
| **TC-02** | `SearchResults_NoMatches_OmitsPriceStatistics` | Prazna baza ili `query=Not found` u popunjenoj bazi. | Prazna lista; statistika je `null`. | P14; varijanta s aktivnim čvorovima 2–3 |
| **TC-03** | `SearchResults_PriceSequence_ReturnsExpectedStatistics` | 1, 2 ili 4 proizvoda; rastuće, opadajuće, jednake i decimalne cijene. | Četiri provjerene vrijednosti, npr. za 10 i 20 očekuje se 10, 20, 15 i 30. | P01, P15–P17 i četiri prolaza kroz 21–26. |
| **TC-04** | `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` | Boje red/yellow i raspon 10–20 USD. | ID-jevi 1, 2 i 4; minimum 10, maksimum 20, zbir 50, prosjek 50/3. | 7 → 8 → 9, 12 → 13 → 14 → 15 → 16 → 17, tri prolaza kroz 21–26. |
| **TC-05** | `SearchResults_LegacyPriceFormats_PreserveProductSelection` | `2USD0`, `USD20USD`, `+20 USD `, `10-2USD0 USD`, `10--20` i `20 usd`. | Isti ID-jevi kao u baselineu i izvorni unos u ViewData. | Valjan i nevaljan raspon ili tačna cijena na čvorovima 13–19. |

[Matrice uslova, MC/DC i def-use](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/matrice.md)

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  [VSTest izlaz](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/pretraga.log) · [TRX s 63 prolaza](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/pretraga.trx) · [Cobertura XML](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/coverage.cobertura.xml)

![ReportGenerator prikaz pokrivenosti](dodatak_izvjestaju/Haris_Tucakovic/02-testovi/reportgenerator.png)

Red `SearchResults` prikazuje 100% linija i 42/42 instrumentirane grane. [Screenshot grafičkog Test Runnera treba priložiti ako ga nastavnik zahtijeva uz CLI izlaz.]

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`, 600 zagrijavajućih poziva i 7 × 1200 mjerenih poziva po scenariju.


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `1f11dab` | Početna proširena metoda. | 62.502 / 119.143 | 54914.5 / 63609.2 | 21 | 39 |
| **1. Upit bez praćenja** | `c39d182` | Dodaje `AsNoTracking()` za čitanje rezultata. | 40.501 / 90.430 | 41013.2 / 50474.9 | 21 | 40 |
| **2. Parsiranje s pomoću spanova** | `7801aeb` | Tipične cijene parsira pomoću `ReadOnlySpan<char>`. | 40.943 / 90.146 | 41013.2 / 50306.9 | 21 | 39 |
| **3. Kompilirani upit** | `0228d23` | Upit bez aktivnih filtera izvršava preko kompiliranog delegata. | 37.532 / 88.930 | 39349.2 / 50306.9 | 22 | 38 |

Vrijednosti prije kose crte pripadaju pretrazi bez filtera, a poslije crte cjenovnom rasponu. Oba scenarija koriste katalog od 16 proizvoda. [Metodologija, svi scenariji i sirovi rezultati](dodatak_izvjestaju/Haris_Tucakovic/03-tuning/mjerenje.md)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `0228d23`
 **Kratka analiza (maksimalno 4 rečenice):** Upit bez praćenja dao je najveću uštedu u katalogu od 256 proizvoda, s 489.295 na 127.512 µs i sa 468109.2 na 227155.4 B po pozivu. Span je kod raspona smanjio alokacije za 168 B po pozivu, uz preklapanje raspona izmjerenih vremena. Kompilirani upit dodatno je smanjio vrijeme i alokacije za pretragu bez filtera na InMemory provideru. Dodatna odluka za kompilirani upit povećala je McCabe s 21 na 22 i snizila MI glavne metode s 39 na 38.

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `ef9324f`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract a routine | Slajd 24, refaktoring na nivou metode | Izdvojeni su primjena cjenovnog filtera i računanje statistike. |
| **2.** | Return as soon as you know the answer | Slajd 21, refaktoring na nivou iskaza | Neaktivan ili neispravan cjenovni filter vraća postojeći upit, a prazna lista odmah vraća odsustvo statistike. |
| **3.** | Rename a variable with a clearer or more informative name | Slajd 18, refaktoring na nivou podataka | `filteredProducts` označava upit koji se dopunjava, a `unfilteredProducts` početni upit. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 22 | 11 | −11 |
| **Broj linija koda (LOC)** | 83 izvorne | 44 izvorne | −39 |
| **Indeks održavanja (MI)** | 38 | 47 | +9 |

 **Screenshot finalnog stanja Code Metrics alata:**
  [Završni Roslyn CLI izlaz](dodatak_izvjestaju/Haris_Tucakovic/04-refaktoring/roslyn.log). [Završni IDE snimak treba priložiti.]

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** U `SearchResults3` ostali su sastavljanje upita, učitavanje rezultata i priprema pogleda. Izdvojeni cjenovni filter ima McCabe 8, a računanje statistike 5, tako da su odluke raspoređene u metode koje se mogu zasebno pročitati. Završna regresija je prošla uz jedan prethodno preskočeni test.

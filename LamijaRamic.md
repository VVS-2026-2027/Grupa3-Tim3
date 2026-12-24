# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Lamija Ramić
* **Broj indeksa:** `19663`
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `CartsController.SubmitOrder()`


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Originalna metoda `SubmitOrder` nije sadržavala nijednu petlju, jer se ukupna cijena računala LINQ metodom `Sum`, a kada se složeni uslov validacije datuma posmatra kao jedna odluka, njena kompleksnost je bila manja od 7. Zato je `Sum` zamijenjen `foreach` petljom koja preskače stavke bez proizvoda i stavke sa količinom ≤ 0, a dodan je i količinski popust od 5% za 10 i više komada kao algoritam preračunavanja. Ostatak metode (validacija datuma isporuke i obrada promo koda) nije mijenjan, metoda se kompajlira i svi postojeći testovi iz prvog dijela projekta prolaze.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `08351d1`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `12` | `16` | `Razlika +4: alat (Roslyn) broji i operator ?. kod userId (+1), operator ?? kod ProductQuantity ?? 1 (+1) i dva && unutar lambde u FirstOrDefault (+2), koji nisu zasebni čvorovi kontrolnog grafa.` |
| **Broj linija koda (LOC)** | - | `92 (Source) / 42 (Executable)` | - |
| **Indeks održavanja (MI)** | - | `40` | - |
| **Dubina nasljeđivanja / Coupling** | - | `3 / 26` | - |

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):**
  ![Kontrolni graf (CFG)](dodatak_izvjestaju/Lamija/KontrolniGraf.png)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak_izvjestaju/Lamija/CodeMetrics.png)

**Proračun:**

* broj čvorova $n = 22$, broj grana $e = 32$, povezane komponente $p = 1$
* $V(G) = e - n + 2p = 32 - 22 + 2 \cdot 1 = 12$
* $V(G) = $ broj binarnih odluka $+ 1 = 11 + 1 = 12$ (čvorovi odluke: 2, 3, 4, 6, 8, 9, 10, 12, 13, 14, 17; složeni uslov datuma `A || B || C` razbijen je na tri čvora 8, 9, 10)
* $V(G) = $ broj regija $= 12$

* **Raspisane putanje u kontrolnom grafu:**

Zbog petlje broj putanja nije konačan, pa se koristi **bazni skup od 12 linearno nezavisnih putanja** (broj putanja = V(G)). Od 12 putanja, **11 je izvodljivo**:

| # | Putanja (čvorovi) | Opis |
| :-: | :--- | :--- |
| P1 | 1→2→3→4→5→2→6→8→9→10→12→21→22 | jedna ispravna stavka, < 10 komada, validan datum, bez promo koda |
| P2 | 1→2→6→8→9→10→12→21→22 | prazna korpa |
| P3 | 1→2→3→2→6→8→9→10→12→21→22 | stavka bez proizvoda (**neizvodljiva**) |
| P4 | 1→2→3→4→2→6→8→9→10→12→21→22 | stavka sa količinom 0 |
| P5 | 1→2→3→4→5→2→6→7→8→9→10→12→21→22 | 10 i više komada – količinski popust |
| P6 | 1→2→3→4→5→2→6→8→11→22 | isporuka manje od 2 dana unaprijed |
| P7 | 1→2→3→4→5→2→6→8→9→11→22 | isporuka prije 09:00 |
| P8 | 1→2→3→4→5→2→6→8→9→10→11→22 | isporuka u 17:00 ili kasnije |
| P9 | 1→2→3→4→5→2→6→8→9→10→12→13→20→21→22 | nepostojeći ili iskorišten promo kod |
| P10 | 1→2→3→4→5→2→6→8→9→10→12→13→14→15→17→19→21→22 | procentualni popust |
| P11 | 1→2→3→4→5→2→6→8→9→10→12→13→14→16→17→19→21→22 | fiksni popust manji od cijene |
| P12 | 1→2→3→4→5→2→6→8→9→10→12→13→14→16→17→18→19→21→22 | fiksni popust veći od cijene – cijena 0 |

**Neizvodljiva putanja (1):** P3 koristi granu `3→2` (`item.Product == null`). Svaka stavka korpe ima obavezan strani ključ na proizvod, a `Include(c => c.Product)` stavku bez postojećeg proizvoda uopće ne vraća iz baze, pa `item.Product` unutar petlje nikada nije `null`. To potvrđuje i Code Coverage, gdje je linija `continue;` ispod tog uslova jedina neizvršena linija metode.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** `V(G) = 12 (16 prema alatu) prelazi preporučenu granicu od 10, a MI = 40 je među najnižim u CartsController-u (prosjek klase je 55), pa je za pokrivanje baznih putanja potrebno najmanje 12 testova, a metoda je teža za razumijevanje i održavanje. Metoda miješa više odgovornosti: računanje cijene korpe, validaciju datuma isporuke, primjenu promo koda i pripremu podataka za prikaz. Testabilnost otežava direktna zavisnost od DbContext-a, DateTime.Today, korisničkog konteksta i TempData-e.`

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `27156bc` (screenshotovi pokrivenosti: `f98baef`)

Testovi se nalaze u `Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/LamijaTest/Projekat2/SubmitOrderWhiteBoxTests.cs` (23 testa).

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `Izvršene su sve izvodljive naredbe (98.5% linija); jedina neizvršena naredba je continue iza item.Product == null, koja je nedostižna (vidjeti 1.2).` | `TC01`, `TC04`, `TC05`, `TC07`, `TC13`, `TC14`, `TC16` |
| **Branch (Decision) coverage** | `Da` | `Postignuto 100% grana prema alatu za pokrivenost; pokriveno 11 od 12 baznih putanja (P3 je neizvodljiva).` | `TC01`–`TC09`, `TC13`–`TC16`, `TC21`, `TC23` |
| **Condition coverage** | `Da` | `Primijenjeno na složeni uslov datuma (3 uslova) i na uslove u pretrazi popusta (vlasnik koda, iskorišten kod).` | `TC07`–`TC12`, `TC17`, `TC18` |
| **MCDC coverage** | `Da` | `Primijenjeno na uslov A ∥ B ∥ C (A: manje od 2 dana, B: prije 9h, C: 17h ili kasnije), N + 1 = 4 testa.` | `TC07`, `TC08`, `TC09`, `TC10` |
| **Loop coverage** | `Da` | `Po strategiji za jednostavnu petlju (Predavanje 8): 0, 1, 2 i m (15) prolaza; slučajevi n−1, n i n+1 nisu primjenjivi jer korpa nema gornju granicu broja stavki, pa je umjesto toga testiran prag količinskog popusta (9 i 10 komada).` | `TC02`, `TC01`, `TC19`, `TC20`, `TC05`, `TC06` |
| **Data flow coverage** | `Da` | `Def-use parovi za total (def u petlji → redef kod količinskog i promo popusta → use u ViewBag.Total i TempData) i ukupnoKomada (def u petlji → use u uslovu >= 10).` | `TC05`, `TC06`, `TC22` |
| **Path coverage** | `Ne` | `Petlja daje beskonačan broj putanja; umjesto toga pokriven je bazni skup od 12 putanja (11 izvodljivih).` | `TC01`–`TC05`, `TC07`–`TC09`, `TC13`–`TC16` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

Validan datum u testovima je danas + 3 dana u 10:00, a korisnik je `korisnik-1`.

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_JednaStavkaValidanDatumBezKoda_VracaConfirmOrder` | 1 stavka 10 KM × 1, validan datum, bez koda | `ConfirmOrder`, total 10 | P1 |
| **TC-02** | `TC02_PraznaKorpa_UkupnoNula` | prazna korpa | `ConfirmOrder`, total 0 | P2, petlja 0 prolaza |
| **TC-03** | `TC03_StavkaBezProizvoda_NeUlaziUCijenu` | stavka sa nepostojećim proizvodom | `ConfirmOrder`, total 0 | P3 (neizvodljiva) |
| **TC-04** | `TC04_KolicinaNula_StavkaSePreskace` | 10 KM × 0 | `ConfirmOrder`, total 0 | P4, 4 → 2 |
| **TC-05** | `TC05_TacnoDesetKomada_KolicinskiPopust` | 2 KM × 10 | total 19 | P5, 6 → 7, granica 10 |
| **TC-06** | `TC06_DevetKomada_BezKolicinskogPopusta` | 2 KM × 9 | total 18 | 6 → 8, granica 9 |
| **TC-07** | `TC07_IsporukaZaJedanDan_VracaPlaceOrder` | danas + 1 dan u 10:00 | `PlaceOrder`, greška u ModelState, total 10 | P6, MC/DC (T,F,F) |
| **TC-08** | `TC08_IsporukaU0859_VracaPlaceOrder` | danas + 3 dana u 08:59 | `PlaceOrder`, greška u ModelState | P7, MC/DC (F,T,F) |
| **TC-09** | `TC09_IsporukaU1700_VracaPlaceOrder` | danas + 3 dana u 17:00 | `PlaceOrder`, greška u ModelState | P8, MC/DC (F,F,T) |
| **TC-10** | `TC10_IsporukaU0900_VracaConfirmOrder` | danas + 3 dana u 09:00 | `ConfirmOrder`, ModelState validan | MC/DC (F,F,F), granica 9:00 |
| **TC-11** | `TC11_IsporukaU1659_VracaConfirmOrder` | danas + 3 dana u 16:59 | `ConfirmOrder` | uslov C = false, granica |
| **TC-12** | `TC12_IsporukaZaTacnoDvaDana_VracaConfirmOrder` | danas + 2 dana u 10:00 | `ConfirmOrder` | uslov A = false, granica |
| **TC-13** | `TC13_NepostojeciKod_PopustNijePrimijenjen` | 50 KM, kod „NEPOSTOJI“ | `DiscountApplied` = false, total 50 | P9, 13 → 20 |
| **TC-14** | `TC14_ProcentualniPopust_UmanjujeCijenu` | 50 KM, kod 20% | total 40, kod iskorišten | P10, 14 → 15 |
| **TC-15** | `TC15_FiksniPopustManjiOdCijene_UmanjujeCijenu` | 50 KM, kod −15 KM | total 35, kod iskorišten | P11, 14 → 16, 17 → 19 |
| **TC-16** | `TC16_FiksniPopustVeciOdCijene_CijenaNula` | 50 KM, kod −80 KM | total 0, kod iskorišten | P12, 17 → 18 |
| **TC-17** | `TC17_KodDrugogKorisnika_PopustNijePrimijenjen` | kod pripada korisnik-2 | popust nije primijenjen, kod nije iskorišten | uslov PersonID == userId = false |
| **TC-18** | `TC18_VecIskoristenKod_PopustNijePrimijenjen` | kod sa IsUsed = true | popust nije primijenjen | uslov !IsUsed = false |
| **TC-19** | `TC19_DvijeStavke_CijeneSeSabiraju` | 10 KM × 1 i 5 KM × 2 | total 20 | petlja 2 prolaza |
| **TC-20** | `TC20_PetnaestStavki_KolicinskiPopust` | 15 stavki po 1 KM | total 14.25 | petlja više prolaza, 6 → 7 |
| **TC-21** | `TC21_KolicinaNull_RacunaSeKaoJedan` | 10 KM, količina null | total 10 | `??` grana null |
| **TC-22** | `TC22_KolicinskiIProcentualniPopust_TokVarijableTotal` | 2 KM × 10, kod 10% | total 17.1, OriginalTotal 19, SavedAmount 1.9 | data flow za total (P5 + P10) |
| **TC-23** | `TC23_KorisnikBezId_PraznaKorpaUkupnoNula` | korisnik bez identifikatora | `ConfirmOrder`, total 0 | `?.` grana null |

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:** (Code Coverage: coverlet + ReportGenerator)

![Testovi](dodatak_izvjestaju/Lamija/Testovi.png)

![Pokrivenost klase](dodatak_izvjestaju/Lamija/CodeCoverageKlasa.png)

![Pokrivenost metode 1/3](dodatak_izvjestaju/Lamija/CodeCoverage.png)
![Pokrivenost metode 2/3](dodatak_izvjestaju/Lamija/CodeCoverage2.png)
![Pokrivenost metode 3/3](dodatak_izvjestaju/Lamija/CodeCoverage3.png)

Za metodu `SubmitOrder` postignuto je 100% pokrivenosti grana i 98.5% pokrivenosti linija; jedina nepokrivena linija (251) je neizvodljiva grana P3.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `BenchmarkDotNet 0.14.0 (MemoryDiagnoser, Release build, .NET 8, Apple M3), InMemory baza sa 100 i 1000 stavki u korpi, validan datum, bez promo koda`

Verzije metode se nalaze u `CartsController_SubmitOrder1.cs`, `CartsController_SubmitOrder2.cs` i `CartsController_SubmitOrder3.cs`, a benchmark u projektu `Cvjecara_Latica.Benchmark`. Svih 11 regresijskih scenarija iz `SubmitOrderVarijanteTests.cs` prolazi nad svakom verzijom, pa tuning nije promijenio ponašanje metode. Kompletni rezultati su u [BenchmarkRezultati.md](dodatak_izvjestaju/Lamija/BenchmarkRezultati.md).

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Vrijednosti su za korpu sa 1000 stavki (u zagradi: 100 stavki).

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `08351d1` | `Početno stanje metode SubmitOrder` | `664.11 (70.54)` | `1656.55 (174.35)` | `16` | `40` |
| **1. Tuning petlji – minimiziranje rada unutar petlje** | `27d8c42` | `foreach zamijenjen for petljom sa brojem stavki izdvojenim izvan uslova, a svojstva stavke se čitaju jednom u lokalne varijable (SubmitOrder1).` | `648.98 (72.55)` | `1656.55 (174.35)` | `16` | `39` |
| **2. Tuning specifičan za .NET (EF Core)** | `97f94ba` | `Umjesto Include cijelog entiteta koristi se AsNoTracking i projekcija samo cijene i količine, a provjera postojanja proizvoda je prebačena u upit (SubmitOrder2).` | `625.32 (70.18)` | `1492.44 (160.13)` | `16` | `39` |
| **3. Tuning logičkih izraza – uređivanje testova i eliminacija ponovljenog podizraza** | `4a8a2a9` | `Testovi su uređeni po cijeni (jeftina poređenja sata prije poziva DateTime.Today), a ponovljeni podizraz originalTotal - total se računa samo jednom (SubmitOrder3).` | `626.28 (72.58)` | `1492.44 (160.13)` | `16` | `39` |


### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `4a8a2a9` (benchmark projekat: `0db32d6`)

**Kratka analiza (maksimalno 4 rečenice):** `Tuning petlje je smanjio vrijeme za samo 2.3% (664.11 → 648.98 μs), što je unutar greške mjerenja (±12.5 μs), a memorija se nije promijenila, jer JIT kompajler već optimizuje foreach nad List<T>, a vrijeme metode određuje upit nad bazom, a ne petlja. Najveći efekat je dao tuning specifičan za EF Core: vrijeme je palo za 5.8% (664.11 → 625.32 μs), a alocirana memorija za 9.9% (1656.55 → 1492.44 KB), jer se ne materijalizuju cijeli entiteti proizvoda i ne prate se promjene nad njima. Tuning logičkih izraza nije dodatno ubrzao metodu (626.28 μs, isto kao faza 2), jer poređenje sata traje nanosekunde u odnosu na mikrosekunde upita, pa ima smisla samo kod čestih poziva sa neispravnim datumom; benchmark je pokrenut dva puta i oba puta je pokazao isti redoslijed faza. McCabe metrika je u svim fazama ostala 16, jer tuning nije uklonio nijednu odluku (u fazi 2 provjera proizvoda je samo premještena iz if-a u upit), a MI je pao sa 40 na 39 zbog nešto dužeg koda sa dodatnim lokalnim varijablama.`

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `95cb0eb`

Refaktorisana verzija je `SubmitOrder4` u `CartsController_SubmitOrder4.cs`, nastala iz `SubmitOrder3`.

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level, stavka 1: *Extract a routine* (slajd 24); razlog: *A routine is too long* (slajd 5) | Računanje cijene korpe, primjena promo koda i punjenje ViewBag-a izdvojeni su u metode `IzracunajUkupnoKorpe`, `PrimijeniPromoKod` i `PopuniPodatkeZaPotvrdu`, pa glavna metoda samo poziva korake redom. |
| **2.** | Decompose Conditional | Statement Level, stavka 2: *Move a complex boolean expression into a well-named boolean function* (slajd 21) | Složeni uslov validacije datuma premješten je u metodu `JeDatumIsporukeValidan(datumIsporuke)`. |
| **3.** | Replace Magic Number | Data Level, stavka 1: *Replace a magic number with a named constant* (slajd 18) | Brojevi 2, 9, 17, 10 i 0.95 te tekstovi poruka zamijenjeni su konstantama `MinDanaDoIsporuke`, `PocetakRadnogVremena`, `KrajRadnogVremena`, `PragKolicinskogPopusta`, `FaktorKolicinskogPopusta`, `PorukaNevalidanDatum` i `PorukaNevazeciKod`. |
| **4.** | Return Early | Statement Level, stavka 5: *Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements* (slajd 21) | `PrimijeniPromoKod` odmah vraća cijenu kada popust ne postoji, umjesto ugniježđenog if-else bloka. |
| **5.** | Replace Expression with Method | Data Level, stavka 4: *Replace an expression with a routine* (slajd 18) | Izraz koji računa iznos popusta zavisno od tipa (procenat ili fiksni iznos) izdvojen je u metodu `IznosPopusta(popust, total)`. |
| **6.** | Introduce Variable | Data Level, stavka 5: *Introduce an intermediate variable* (slajd 18) | Uvedene su posredne varijable `uRadnomVremenu`, `noviTotal` i `usteda` čiji nazivi opisuju namjenu izraza. |
| **7.** | Substitute Algorithm | Routine Level, stavka 4: *Substitute a simple algorithm for a complex algorithm* (slajd 24) | `if (total < 0) total = 0;` zamijenjen je sa `Math.Max(0, ...)`, a količinski popust ternarnim izrazom. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `16` | `4` | `-12` |
| **Broj linija koda (LOC executable)** | `45` | `9` | `-36` |
| **Indeks održavanja (MI)** | `39` | `62` | `+23` |

**Screenshot finalnog stanja Code Metrics alata:**
![Metrike nakon refaktoringa](dodatak_izvjestaju/Lamija/CodeMetrics.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `Refaktoring nije mijenjao vanjsko ponašanje, jer svih 11 regresijskih scenarija prolazi i nad SubmitOrder4, a performanse su ostale na nivou faze 2 i 3 (621.40 μs, 1492.43 KB za 1000 stavki). Kompleksnost glavne metode je pala sa 16 na 4, a MI je porastao sa 39 na 62, jer je logika razdvojena u male metode sa jednom odgovornošću koje se mogu zasebno razumjeti i testirati. Ukupna kompleksnost glavne i pomoćnih metoda (4 + 6 + 3 + 4 + 2 + 1 = 20) ostaje slična, jer refaktoring raspoređuje grananja, a ne briše ih.`

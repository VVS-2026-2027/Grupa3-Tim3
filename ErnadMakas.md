# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ernad Makaš
* **Broj indeksa:** `19814`
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `UnclaimedOrderChecker.ExecuteAsync()`

> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Originalna metoda nije sadržavala algoritam preračunavanja, koji zadatak traži. Dodan je obračun naknade za čuvanje nepreuzetih narudžbi (5% iznosa po punom danu kašnjenja, najviše 50%), sa dodatnim if iskazom, a interval čekanja je postao opcionalni parametar konstruktora (zadano 24 h) radi testiranja petlje. Metoda se kompajlira i postojeći testovi iz prvog dijela prolaze.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `46af67d`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `9` | `10` | `Roslyn broji dva operatora && u lambdama upita (+2), a ne broji granu izuzetka koja je nacrtana u CFG-u (−1).` |
| **Broj linija koda (LOC)** | - | `66 (Source) / 31 (Executable)` | - |
| **Indeks održavanja (MI)** | - | `45` | - |
| **Dubina nasljeđivanja / Coupling** | - | `2 / 26` | `Depth of Inheritance je na nivou klase UnclaimedOrderChecker (2), a Class Coupling za ExecuteAsync je 26.` |

### 1.2. Kontrolni graf i IDE Code Metrics

* **Rukom nacrtan kontrolni graf (CFG):**
  ![KontrolniGraf (CFG)](dodatak_izvjestaju/Ernad/Ernad_KontrolniGraf0.PNG)
* **Screenshot IDE Code Metrics alata:**
  ![Code Metrics](dodatak_izvjestaju/Ernad/Ernad_CodeMetrics.PNG)


**Proračun:**

* broj čvorova $n = 17$, broj grana $e = 24$, povezane komponente $p = 1$
* $V(G) = e - n + 2p = 24 - 17 + 2 \cdot 1 = 9$
* $V(G) = $ broj binarnih odluka $+ 1 = 8 + 1 = 9$

| # | Putanja (čvorovi) | Opis |
| :-: | :--- | :--- |
| P1 | 1→17 | token otkazan prije početka |
| P2 | 1→2→3→9→10→14→16→1→17 | nema narudžbi |
| P3 | 1→2→15→16→1→17 | izuzetak |
| P4 | 1→2→3→4→3→9→10→14→16→1→17 | narudžba bez osobe (neizvodljiva) |
| P5 | 1→2→3→4→5→6→8→3→9→10→14→16→1→17 | naknada ispod 50% |
| P6 | 1→2→3→4→5→6→7→8→3→9→10→14→16→1→17 | naknada ograničena |
| P7 | 1→2→3→9→10→11→10→14→16→1→17 | korisnik ne postoji |
| P8 | 1→2→3→9→10→11→12→10→14→16→1→17 | korisnik već zaključan |
| P9 | 1→2→3→9→10→11→12→13→10→14→16→1→17 | deaktivacija |

Putanje su bazni skup; stvarni testovi prolaze i kroz prvu petlju prije druge.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice):** `Metoda ExecuteAsync ima V(G) = 10 prema Code Metrics-u (9 ručno) i MI = 45 uz Class Coupling = 26, što ukazuje na umjereno visoku složenost i zavisnost od više servisa. Unutar jedne metode miješaju se slanje podsjetnika, obračun naknade za kašnjenje i deaktivacija korisničkih računa. Direktna zavisnost od DateTime.Now, EF Core konteksta i beskonačne petlje dodatno otežava izolovano testiranje.`

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `94cfda8`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `Izvršene su sve izvodljive naredbe unutar petlje, obračuna naknade i deaktivacije.` | `TC02`–`TC10` |
| **Branch (Decision) coverage** | `Da` | `Pokrivene su obje grane svih izvodljivih odluka (uključujući otkazivanje tokena i catch blok); ishod person == null je neizvodljiv jer Include ne vraća narudžbu bez povezane osobe.` | `TC01`–`TC10` |
| **Condition coverage** | `Da` | `Testirani su pojedinačni uslovi u user != null && !user.LockoutEnabled.` | `TC08`–`TC10` |
| **MCDC coverage** | `Da` | `Primijenjeno na uslov user != null && !user.LockoutEnabled (N + 1 = 3 testa).` | `TC08`, `TC09`, `TC10` |
| **Loop coverage** | `Da` | `Pokriveni su 0, 1 i više prolaza za while petlju i foreach petlje nad narudžbama/korisnicima.` | `TC01`, `TC02`, `TC04`, `TC07`, `TC11` |
| **Data flow coverage** | `Da` | `Praćen def-use lanac za varijable dani → stopa → UkupnaNaknada.` | `TC06`, `TC07` |
| **Path coverage** | `Ne` | `Petlje daju beskonačan broj putanja; umjesto toga pokriven je bazni skup putanja.` | `TC01`–`TC10` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

Narudžba ima iznos 30 KM.

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_OtkazanTokenPrijePocetka_PetljaSeNeIzvrsava` | otkazan token | nema poruka | P1 |
| **TC-02** | `TC02_PraznaBaza_NemaPorukaNiNaknade` | prazna baza | naknada 0 | P2 |
| **TC-03** | `TC03_EmailBacaIzuzetak_KorisnikNijeDeaktiviran` | email baca izuzetak | nije zaključan | P3 |
| **TC-04** | `TC04_KasniDvaDana_Naknada10PostoIDeaktivacija` | 48 h | 3 KM, deaktivacija | P5, P9 |
| **TC-05** | `TC05_KasniDvadesetDana_NaknadaOgranicenaNa50Posto` | 480 h | 15 KM | P6 |
| **TC-06** | `TC06_GraniceStope` | 12, 240, 264 h | 0, 15, 15 KM | 6→7, 6→8 |
| **TC-07** | `TC07_TriNarudzbe_NaknadeSeSabiraju` | 48, 72, 12 h | 7,5 KM, 3 podsjetnika | petlja |
| **TC-08** | `TC08_NarudzbaBezKorisnika_NemaDeaktivacije` | nepoznat korisnik | nema deaktivacije | P7 |
| **TC-09** | `TC09_VecZakljucanKorisnik_NemaDeaktivacije` | LockoutEnabled = true | nema deaktivacije | P8 |
| **TC-10** | `TC10_NezakljucanKorisnik_RacunSeZakljucava` | 72 h | zaključan | P9 |
| **TC-11** | `TC11_KratakInterval_PetljaSePonavlja` | interval 20 ms | ≥ 2 prolaza | 16→1 |

Napomena: Identity novim korisnicima obično postavlja LockoutEnabled = true, pa se oni nikad ne deaktiviraju (mogući defekt, ponašanje nije mijenjano).

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata:**

![Testovi](dodatak_izvjestaju/Ernad/Testovi.PNG)

![Pokrivenost klase](dodatak_izvjestaju/Ernad/CodeCoverage1.PNG)

![Pokrivenost metode 1/2](dodatak_izvjestaju/Ernad/CodeCoverage2.PNG)

![Pokrivenost metode 2/2](dodatak_izvjestaju/Ernad/CodeCoverage3.PNG)


---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** `BenchmarkDotNet 0.14.0 (MemoryDiagnoser, Release build, .NET 8, Intel Core i3-10100F, Windows 10), InMemory baza, 100 i 1000 narudžbi, korisnici već zaključani (mjeri se put čitanja)`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Verzije metode su `ExecuteAsync1`, `ExecuteAsync2` i `ExecuteAsync3`, a svaka naredna sadrži i prethodne izmjene. Vrijednosti su za 1000 narudžbi (u zagradi: 100 narudžbi).

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$) | Alocirana memorija (KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `46af67d` | `Početno stanje metode ExecuteAsync.` | `13514.4 (1201.2)` | `7392.90 (792.75)` | `10` | `45` |
| **1. EF Core upit** | `cc075e6` | `AsNoTracking i projekcija potrebnih kolona za smanjenje alokacija.` | `150810.5 (5728.5)` | `248422.15 (3804.39)` | `10` | `45` |
| **2. Tuning petlje** | `f5797a1` | `N+1 upit i uslov iz petlje zamijenjeni jednim upitom.` | `1897.5 (342.7)` | `2345.02 (290.64)` | `9` | `46` |
| **3. Invarijante i akumulator** | `d01da80` | `Vrijeme se čita jednom, a zbir naknade ide u lokalnu varijablu.` | `1774.1 (326.7)` | `2344.57 (290.23)` | `9` | `45` |

![Benchmark](dodatak_izvjestaju/Ernad/Benchmark.PNG)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `d01da80`

**Kratka analiza (maksimalno 4 rečenice):** `Prva tehnika je sama pogoršala metodu (oko 11 puta sporije i 33.6 puta više memorije za 1000 narudžbi), jer se uz AsNoTracking korisnici više ne prate, pa FindAsync za svakog izvršava poseban upit (N+1). Druga tehnika to zamjenjuje jednim upitom i daje oko 7 puta kraće vrijeme i 68% manje memorije od baseline-a, a treća vrijeme smanjuje za još 6.5% (1897.5 → 1774.1 μs) uz gotovo istu memoriju. V(G) je pao sa 10 na 9 jer je iz petlje uklonjen složeni uslov, dok je MI ostao praktično isti (45 → 46 → 45) jer je metoda i dalje jedna cjelina. Korisnici su u mjerenju već zaključani, pa put deaktivacije nije mjeren i dio dobitka dolazi od toga što ih upit iz verzije 2 uopće ne učitava.`

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `46595bc`

### 4.1. Pregled refaktoring koraka po checklisti

Refaktorisana verzija je `ExecuteAsync4`, nastala iz `ExecuteAsync3`.

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level, stavka 1: *Extract a routine* (slajd 24) | Izdvajanje u `ProvjeriSigurnoAsync`, `ProvjeriNarudzbeAsync`, `PosaljiPodsjetnikeAsync`, `DeaktivirajKorisnikeAsync` i `IzracunajNaknadu`. |
| **2.** | Replace Magic Number | Data Level, stavka 1: *Replace a magic number with a named constant* (slajd 18) | Uvođenje konstanti `StopaPoDanu`, `MaksimalnaStopa` i `DanaDoDeaktivacije`. |
| **3.** | Substitute Algorithm | Routine Level, stavka 4: *Substitute a simple algorithm for a complex algorithm* (slajd 24) | Ograničenje stope zamijenjeno sa `Math.Min`. |
| **4.** | Rename | Data Level: *Rename a variable* | Preimenovanje `_context` → `context` i `users` → `korisnici`. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `9` | `2` | `-7` |
| **Broj linija koda (LOC executable)** | `31` | `3` | `-28` |
| **Indeks održavanja (MI)** | `45` | `79` | `+34` |

**Screenshot finalnog stanja Code Metrics alata:**
![Metrike nakon refaktoringa](dodatak_izvjestaju/Ernad/CodeMetricsFinalno.PNG)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice):** `Glavnoj metodi je V(G) pao sa 9 na 2, MI porastao sa 45 na 79, a Class Coupling pao sa 23 na 3, jer je logika razdvojena u male metode sa jasnim nazivima. Izdvojene metode imaju V(G) najviše 4 i MI najmanje 61, pa se grananja nisu izgubila nego su raspoređena po odgovornostima. Performanse su ostale na nivou faze 3 (1723.0 μs i 2344.85 KB za 1000 narudžbi) i regresijski testovi prolaze nad sve četiri verzije.`

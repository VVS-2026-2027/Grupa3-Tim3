# Izvještaj – Projektni zadatak III (Verifikacija i validacija softvera)

* **Tim / Grupa:** Tim 3 / Grupa 3
* **Članovi tima:**

| Ime i prezime | Broj indeksa | GitHub korisničko ime |
| :--- | :---: | :--- |
| Lamija Ramić | 19663 | LaRamicc |
| Naida Hodžić | [broj] | [korisničko ime] |
| Adel Dervić | [broj] | [korisničko ime] |
| Haris Tucaković | [broj] | haristucakovic |
| Ernad Makas | [broj] | [korisničko ime] |

* **Testirana aplikacija:** [naziv] – [link]
* **Testiny projekat:** [link]




---

## 0. Opis aplikacije

**Kratki opis (maksimalno 4 rečenice):** `[Šta aplikacija radi i ko su njeni korisnici.]`

### 0.1. Testirane funkcionalnosti

Za svaku funkcionalnost kreirati GitHub issue sa labelom `funkcionalnost`.

| Funkcionalnost | GitHub issue | Pokrivena testovima (Testiny ID) |
| :--- | :---: | :--- |
| `[npr. Prijava korisnika]` | `[#1]` | `[npr. TC-1, TC-2]` |
| `[...]` | `[#2]` | `[...]` |
| `[...]` | `[#3]` | `[...]` |

---

## 1. Funkcionalno black-box testiranje (Testiny)

* **Link na test plan:** [link]
* **Link na test run:** [link]

### 1.1. Testni slučajevi

| Testiny ID | Naziv testnog slučaja | Tehnika black-box testiranja | Funkcionalnost (GitHub issue) | Rezultat izvršavanja | Prijavljeni bug |
| :---: | :--- | :--- | :---: | :---: | :---: |
| `[TC-1]` | `[naziv]` | `[npr. EC klase / BVA / tabela odlučivanja / prelaz stanja / use case]` | `[#1]` | `[Passed/Failed]` | `[#4 / -]` |
| `[TC-2]` | `[naziv]` | `[...]` | `[...]` | `[...]` | `[...]` |
| `[TC-3]` | `[naziv]` | `[...]` | `[...]` | `[...]` | `[...]` |
| `[TC-4]` | `[naziv]` | `[...]` | `[...]` | `[...]` | `[...]` |
| `[TC-5]` | `[naziv]` | `[...]` | `[...]` | `[...]` | `[...]` |
| `[...]` | `[...]` | `[...]` | `[...]` | `[...]` | `[...]` |

### 1.2. Primjena tehnika

Za svaku primijenjenu tehniku navesti identifikovane klase, granične vrijednosti, uslove ili stanja i testni slučaj koji ih pokriva.

| Tehnika | Funkcionalnost | Klase / granice / uslovi / stanja | Testiny ID |
| :--- | :--- | :--- | :---: |
| `[npr. EC klase]` | `[npr. Registracija – lozinka]` | `[npr. validna: 8–20 znakova; nevalidne: <8, >20]` | `[TC-3]` |
| `[...]` | `[...]` | `[...]` | `[...]` |

### 1.3. Prijavljeni bugovi

Bugovi se prijavljuju iz neuspjelog rezultata test runa u Testinyju (kreiranje GitHub issuea), sa labelom `bug`.

| GitHub issue | Naslov | Ozbiljnost | Testiny ID |
| :---: | :--- | :---: | :---: |
| `[#4]` | `[naslov]` | `[Kritična/Visoka/Srednja/Niska]` | `[TC-2]` |
| `[#5]` | `[naslov]` | `[...]` | `[...]` |

### 1.4. Dokaz izvršavanja
**Screenshot pregleda test runa u Testinyju:**
  `(slika)`

---

## 2. Automatizacija testova

### 2.1. Selenium IDE

* **Putanja do .side fajla:** `[npr. /selenium-ide/projekat.side]`

| Testiny ID | Naziv testa u Selenium IDE | Rezultat izvršavanja |
| :---: | :--- | :---: |
| `[TC-1]` | `[TC-1 Prijava validnim podacima]` | `[Passed/Failed]` |
| `[...]` | `[...]` | `[...]` |

**Screenshot izvršavanja test suitea:**
  `(slika)`

### 2.2. NUnit Selenium

* **Putanja do NUnit projekta:** `[npr. /nunit/ProjekatIII.Tests]`
* **Commit hash sa implementiranim testovima:** `[unijeti hash]`

| Testiny ID | Naziv test metode (Klasa.Metoda) | Rezultat izvršavanja |
| :---: | :--- | :---: |
| `[TC-1]` | `[LoginTests.Login_ValidniPodaci_PrikazujeKorisnika]` | `[Passed/Failed]` |
| `[...]` | `[...]` | `[...]` |

### 2.3. Primijenjeni dizajn paterni

| Patern | Klasa / klase u kodu | Uloga u projektu (1 rečenica) |
| :--- | :--- | :--- |
| **Page Object Model** | `[npr. LoginPage, CartPage]` | `[...]` |
| **Singleton** | `[npr. DriverManager]` | `[...]` |

### 2.4. Dokaz izvršavanja
**Screenshot Test Explorera (svi NUnit testovi):**
  `(slika)`

### 2.5. Diskusija
 **Kratka analiza (maksimalno 3 rečenice):** `[Poređenje Selenium IDE i NUnit Selenium pristupa: održavanje, stabilnost, čitljivost.]`

---

## 3. API testiranje (Postman)

* **Putanja do kolekcije:** `[npr. /postman/kolekcija.json]`
* **GitHub Actions workflow:** `[npr. /.github/workflows/api-testovi.yml]`
* **Link na uspješan workflow run:** [link]
* **Komanda za lokalno izvršavanje:** `[npr. postman collection run ./postman/kolekcija.json -e ./postman/environment.json]`

### 3.1. Pregled API testova

| Request | HTTP metoda | Endpoint | Funkcionalnost (GitHub issue) | Šta testovi provjeravaju |
| :--- | :---: | :--- | :---: | :--- |
| `[npr. Login]` | `[POST]` | `[/api/login]` | `[#1]` | `[npr. status 200, token u odgovoru, vrijeme < 500 ms]` |
| `[...]` | `[...]` | `[...]` | `[...]` | `[...]` |

### 3.2. Dokaz izvršavanja
**Screenshot rezultata workflow runa (tab Actions):**
  `(slika)`

---

## 4. Load testiranje

* **Alat:** `[naziv]`


### 4.1. Konfiguracija testa

| Parametar | Vrijednost |
| :--- | :--- |
| **Testirani URL / scenarij** | `[...]` |
| **Broj virtuelnih korisnika (max)** | `[broj]` |
| **Ramp-up** | `[npr. 0 → 20 korisnika za 1 min]` |
| **Trajanje testa** | `[npr. 3 min]` |

### 4.2. Rezultati

| Metrika | Vrijednost |
| :--- | :---: |
| **Prosječno vrijeme odziva** | `[ms]` |
| **Maksimalno vrijeme odziva** | `[ms]` |
| **Propusnost (zahtjeva/s)** | `[broj]` |
| **Procenat neuspjelih zahtjeva** | `[%]` |

**Grafovi (vrijeme odziva i broj korisnika kroz vrijeme):**
  `(slika)`

### 4.3. Analiza rezultata
 **Kratka analiza (maksimalno 4 rečenice):** `[Kako se aplikacija ponaša s porastom opterećenja, gdje počinje degradacija i šta to govori o aplikaciji.]`



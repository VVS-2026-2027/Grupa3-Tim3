# Kontrolni graf i putanje proširenog baselinea

[Graf sa numerisanim čvorovima](cfg.svg) · [Izvor grafa i popis grana](cfg.dot)

**Proračun.** Za normalne završetke akcije graf ima 30 čvorova, 45 grana i jednu povezanu komponentu. Zato je `V(G) = E − N + 2P = 45 − 30 + 2 = 17`. Provjera brojanjem daje 16 odluka plus 1. Tu ulazi osam `if`/ `else if` odluka, četiri dodatna čvora kratkog spoja, ulaz/izlaz iz `foreach`, dvije odluke za ekstreme i ternarni izraz za praznu listu. Izuzetke providera i implicitno rukovanje enumeratorom kompajlera graf posmatra izvan normalnog toka akcije.

Čvor 20 materijalizira upit. Tekstualni predikat ima četiri alternativna polja s tri `||`, a predikat raspona ima jedan `&&`. Roslyn broji i ta četiri operatora, pa daje 21. Na SQL Serveru redoslijed evaluacije predikata određuje baza. Njihovu logiku prikazuju odvojeni primjeri u CSV-u: podudaranje pojedinačnih tekstualnih polja i cijene ispod, unutar i iznad raspona.

## Struktura izvršavanja

1. Tekst, vrsta, boja i kategorija obrađuju se uzastopno. Kod vrste i boje svaki blok ima tri ishoda: lista ne postoji, postoji prazna ili postoji s elementima.
2. Cijena ima sedam izlaza prema čvoru 20: prazna, ispravna ili neispravna tačna cijena, raspon s pogrešnim brojem dijelova, neispravna donja granica, neispravna gornja granica ili valjan raspon.
3. Nakon čvora 20 putanja ima oblik `21 → [22 … 26 → 21]ᵏ → 27 → (28 ili 29) → 30`, gdje je `k` broj rezultata. Za `k=0` slijedi 28, a za `k>0` slijedi 29. Prva konačna cijena postavlja oba ekstrema. U kasnijim prolazima jedna cijena može sniziti minimum, povisiti maksimum ili ostaviti oba ista. Time je moguće opisati porodice putanja bez nabrajanja svih dužina petlje.

## Izvodive nezavisne putanje

Svaki red prikazuje konkretan ulaz i redoslijed čvorova. Ostali filteri su `null`. Proizvod pojedinačne cijene 20 ima naziv `Target`, vrstu `Rose`, boju `Red` i kategoriju `Bouquet`. Broj prolaza po svakoj grani formira jedan vektor po putanji. Rang tih 17 vektora je 17, provjeren racionalnom Gaussovom eliminacijom. [Skripta za provjeru](provjeri_cfg.py) · [Izlaz](provjera-cfg.log)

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

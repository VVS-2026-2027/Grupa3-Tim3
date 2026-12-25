# Kontrolni graf i putanje proširenog baselinea

[Graf sa numerisanim čvorovima](KontrolniGraf.svg) · [Izvor grafa i popis grana](alati/KontrolniGraf.dot)

**Proračun.** Za normalne završetke akcije graf ima 30 čvorova, 45 grana i jednu povezanu komponentu. Zato je `V(G) = E − N + 2P = 45 − 30 + 2 = 17`. Provjera brojanjem daje 16 odluka plus 1. Tu ulazi osam `if`/ `else if` odluka, četiri dodatna čvora kratkog spoja, ulaz/izlaz iz `foreach`, dvije odluke za ekstreme i ternarni izraz za praznu listu. Izuzetke providera i implicitno rukovanje enumeratorom kompajlera graf posmatra izvan normalnog toka akcije.

Čvor 20 materijalizira upit. Tekstualni predikat ima četiri alternativna polja s tri `||`, a predikat raspona ima jedan `&&`. Roslyn broji i ta četiri operatora, pa daje 21. Na SQL Serveru redoslijed evaluacije predikata određuje baza. Njihovu logiku prikazuju odvojeni primjeri u CSV-u: podudaranje pojedinačnih tekstualnih polja i cijene ispod, unutar i iznad raspona.

## Struktura izvršavanja

1. Tekst, vrsta, boja i kategorija obrađuju se uzastopno. Kod vrste i boje svaki blok ima tri ishoda: lista ne postoji, postoji prazna ili postoji s elementima.
2. Cijena ima sedam izlaza prema čvoru 20: prazna, ispravna ili neispravna tačna cijena, raspon s pogrešnim brojem dijelova, neispravna donja granica, neispravna gornja granica ili valjan raspon.
3. Nakon čvora 20 putanja ima oblik `21 → [22 … 26 → 21]ᵏ → 27 → (28 ili 29) → 30`, gdje je `k` broj rezultata. Za `k=0` slijedi 28, a za `k>0` slijedi 29. Prva konačna cijena postavlja oba ekstrema. U kasnijim prolazima jedna cijena može sniziti minimum, povisiti maksimum ili ostaviti oba ista. Time je moguće opisati porodice putanja bez nabrajanja svih dužina petlje.

## Izvodive nezavisne putanje

Svaki red prikazuje konkretan ulaz i redoslijed čvorova. Ostali filteri su `null`. Proizvod pojedinačne cijene 20 ima naziv `Target`, vrstu `Rose`, boju `Red` i kategoriju `Bouquet`. Broj prolaza po svakoj grani formira jedan vektor po putanji. Rang tih 17 vektora je 17, provjeren racionalnom Gaussovom eliminacijom. [Skripta za provjeru](alati/provjeri_cfg.py)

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

## White-box matrice za `SearchResults`

`–` označava operand koji kratki spoj preskače u C# toku akcije. Oznake P odgovaraju [nezavisnim putanjama](#izvodive-nezavisne-putanje). P01–P13 izvršava `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, P14 izvršava `SearchResults_NoMatches_OmitsPriceStatistics`, a P15–P17 izvršava `SearchResults_PriceSequence_ReturnsExpectedStatistics`. CSV s četiri proizvoda provjerava i selektivnost filtera kroz očekivane ID-jeve.

| Odluka | Uslovi s odlukom | MC/DC parovi |
| --- | --- | --- |
| Vrsta, 4 → 5 | P01 `F,– → F`, P03 `T,F → F`, P04 `T,T → T` | P04/P01 za provjeru null, P04/P03 za sadržaj |
| Boja, 7 → 8 | P01 `F,– → F`, P05 `T,F → F`, P06 `T,T → T` | P06/P01 za provjeru null, P06/P05 za sadržaj |
| Raspon, 14 → 15 → 16 | P10 `F,–,– → F`, P11 `T,F,– → F`, P12 `T,T,F → F`, P13 `T,T,T → T` | P13/P10 za broj dijelova, P13/P11 za minimum, P13/P12 za maksimum |

Za tekstualni OR svaki par posmatra isti proizvod: `QueryName` i `QueryColor` koriste proizvod **1**, `QueryDescription` proizvod **2**, a `QueryFlowerType` proizvod **3**. U svakom je odabran upit koji se podudara samo u odgovarajućem polju tog proizvoda. Drugi član svakog para je `QueryNoMatch`, za koji su sva četiri uslova logički lažna. Na SQL Serveru je predmet provjere rezultat predikata, a C# redoslijed kratkog spoja ostaje dio toka unutar akcije za njene neposredne odluke.

Cjenovni AND: za cijenu 20, `10-20 USD` daje `T,T`, `30-10` daje lažnu donju granicu, a za cijenu 30 i `10-20 USD` gornja je lažna uz istinitu donju. Granice 10 i 20 provjerava `PriceInclusiveRange`.

### Def-use

| Podatak | Definicija i upotreba | Dokaz |
| --- | --- | --- |
| `products` | Početni `DbSet` i ponovno vezivanje nakon aktivnih filtera, upotreba u idućem filtru i na `ToList()` | P01, P02, P04, P06, P07, P09, P13 i CSV `CombinedFilters` |
| `min`, `max`, `exact` | Postavlja ih `TryParse`. Predikat koristi vrijednosti na uspješnoj grani; neuspjeh preskače predikat | P08–P13 i CSV s valjanim, nevaljanim i obrnutim rasponom |
| `minimum`, `maximum` | Početne vrijednosti i ažuriranja ulaze u sljedeći uslov i nepraznu statistiku | P15–P17 i slučaj s četiri proizvoda |
| `total`, `results.Count` | Zbir prethodnog prolaza ulazi u sljedeći; broj proizvoda određuje ima li statistike i nazivnik prosjeka | P14–P17 i `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |

Coverlet prikazuje grane instrumentiranog .NET koda, uključujući grane na dinamičkim pozivima `ViewBag`. Cobertura rezultat za samu metodu ima 100% linija i 100% grana. Predikati izvršeni kroz EF, nezavisne putanje i def-use veze dokumentovani su ulazima i očekivanim izlazima.

# White-box matrice za `SearchResults`

`–` označava operand koji kratki spoj preskače u C# toku akcije. Oznake P odgovaraju [nezavisnim putanjama](../01-mccabe/putanje.md). P01–P13 izvršava `SearchResults_IndependentFilterPaths_ReturnTheSameSingleMatch`, P14 izvršava `SearchResults_NoMatches_OmitsPriceStatistics`, a P15–P17 izvršava `SearchResults_PriceSequence_ReturnsExpectedStatistics`. CSV s četiri proizvoda provjerava i selektivnost filtera kroz očekivane ID-jeve.

| Odluka | Uslovi s odlukom | MC/DC parovi |
| --- | --- | --- |
| Vrsta, 4 → 5 | P01 `F,– → F`, P03 `T,F → F`, P04 `T,T → T` | P04/P01 za provjeru null, P04/P03 za sadržaj |
| Boja, 7 → 8 | P01 `F,– → F`, P05 `T,F → F`, P06 `T,T → T` | P06/P01 za provjeru null, P06/P05 za sadržaj |
| Raspon, 14 → 15 → 16 | P10 `F,–,– → F`, P11 `T,F,– → F`, P12 `T,T,F → F`, P13 `T,T,T → T` | P13/P10 za broj dijelova, P13/P11 za minimum, P13/P12 za maksimum |

Za tekstualni OR svaki par posmatra isti proizvod: `QueryName` i `QueryColor` koriste proizvod **1**, `QueryDescription` proizvod **2**, a `QueryFlowerType` proizvod **3**. U svakom je odabran upit koji se podudara samo u odgovarajućem polju tog proizvoda. Drugi član svakog para je `QueryNoMatch`, za koji su sva četiri uslova logički lažna. Na SQL Serveru je predmet provjere rezultat predikata, a C# redoslijed kratkog spoja ostaje dio toka unutar akcije za njene neposredne odluke.

Cjenovni AND: za cijenu 20, `10-20 USD` daje `T,T`, `30-10` daje lažnu donju granicu, a za cijenu 30 i `10-20 USD` gornja je lažna uz istinitu donju. Granice 10 i 20 provjerava `PriceInclusiveRange`.

## Def-use

| Podatak | Definicija i upotreba | Dokaz |
| --- | --- | --- |
| `products` | Početni `DbSet` i ponovno vezivanje nakon aktivnih filtera, upotreba u idućem filtru i na `ToList()` | P01, P02, P04, P06, P07, P09, P13 i CSV `CombinedFilters` |
| `min`, `max`, `exact` | Postavlja ih `TryParse`. Predikat koristi vrijednosti na uspješnoj grani; neuspjeh preskače predikat | P08–P13 i CSV s valjanim, nevaljanim i obrnutim rasponom |
| `minimum`, `maximum` | Početne vrijednosti i ažuriranja ulaze u sljedeći uslov i nepraznu statistiku | P15–P17 i slučaj s četiri proizvoda |
| `total`, `results.Count` | Zbir prethodnog prolaza ulazi u sljedeći; broj proizvoda određuje ima li statistike i nazivnik prosjeka | P14–P17 i `SearchResults_CombinedFilters_SummarizesOnlyMatchingProducts` |

Coverlet prikazuje grane instrumentiranog .NET koda, uključujući grane na dinamičkim pozivima `ViewBag`. Cobertura rezultat za samu metodu ima 100% linija i 100% grana. Predikati izvršeni kroz EF, nezavisne putanje i def-use veze dokumentovani su ulazima i očekivanim izlazima.

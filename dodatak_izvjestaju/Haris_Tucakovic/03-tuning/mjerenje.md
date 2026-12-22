# Mjerenje vremena i alocirane memorije

Benchmark zove javnu akciju `HomeController.SearchResults` u sinhronom ciklusu na EF Core InMemory 8.0.14. Svaki poziv koristi novi `ApplicationDbContext` i kontroler. Vrijeme obuhvata kreiranje, upit, izračun, pripremu `ViewResult` i oslobađanje konteksta. Alokacije su razlika `GC.GetAllocatedBytesForCurrentThread()` prije i poslije serije. Generisanje podataka, konzolni izlaz i Razor renderovanje su izvan mjerenja.

Za svaki scenarij pokretač pripremi 16 ili 256 proizvoda, izvrši 600 zagrijavajućih poziva, pa 7 serija po 1200 poziva. U tabelama su medijani 7 serija, u mikrosekundama i bajtovima po pozivu. CSV zadržava sve serije i broj pronađenih proizvoda. Mjereno je u konfiguraciji Release na Arch Linux x64, na procesoru Intel Core i5-12500H, s izvršavanjem vezanim za logički CPU 0. Završni prolaz koristi `DOTNET_TieredCompilation=0` zbog varijacija u prvom prolazu.

| Verzija | Commit | Sirovi podaci | Roslyn | Regresija |
| --- | --- | --- | --- | --- |
| Prošireni baseline | `1f11dab` | [CSV](baseline.csv) | [izlaz](../01-mccabe/roslyn-baseline.log) | [solution](../01-mccabe/build-i-testovi.log), [MVC](../01-mccabe/http.log) |
| 1 · Bez praćenja | `c39d182` | [CSV](t1.csv) | [izlaz](t1-roslyn.log) | [VSTest](t1-testovi.log) |
| 2 · Span | `7801aeb` | [CSV](t2.csv) | [izlaz](t2-roslyn.log) | [VSTest](t2-testovi.log) |
| 3 · Kompilirani upit | `0228d23` | [CSV](t3.csv) | [izlaz](t3-roslyn.log) | [VSTest](t3-testovi.log) |
| Refaktoring | `ef9324f` | [CSV](../04-refaktoring/final.csv) | [izlaz](../04-refaktoring/roslyn.log) | [solution](../04-refaktoring/solution.log), [MVC](../04-refaktoring/http.log) |

Za historijski commit izdvoji njegov kod u poseban direktorij pomoću `git archive`, pa pokretaču proslijedi apsolutnu putanju do arhivske aplikacije kao MSBuild svojstvo `SearchAppProject`. Opcija `--http` pokreće testnu MVC postavku i provjerava rutu i sadržaj Razor prikaza kroz tri lokalna HTTP zahtjeva.

```bash
dotnet build dodatak_izvjestaju/Haris_Tucakovic/03-tuning/benchmark/Benchmark.csproj \
  -c Release -p:SearchAppProject="/putanja/do/arhivske/Cvjecara_Latica.csproj"
DOTNET_TieredCompilation=0 taskset -c 0 dotnet \
  dodatak_izvjestaju/Haris_Tucakovic/03-tuning/benchmark/bin/Release/net8.0/Benchmark.dll
```

`AsNoTracking` je namijenjen postojećoj MVC akciji koja čita u svježem kontekstu po zahtjevu. Ako drugi poziv unaprijed učita entitete i zatim ih izmijeni u istom kontekstu, praćeni i ne-praćeni upit imaju različitu semantiku. Rezultati mjerenja odnose se na aplikacijski proces s InMemory providerom. Utjecaj SQL Servera, transporta i SQL plana ostaje za testnu SQL instancu.

Roslyn pokretač je u [`01-mccabe/roslyn`](../01-mccabe/roslyn). Argumenti su direktorij aplikacije izgrađene u Release konfiguraciji, putanja do `Microsoft.NETCore.App.Ref/.../ref/net8.0` i putanja do `Microsoft.AspNetCore.App.Ref/.../ref/net8.0`. Korišten je SDK 11.0.101 s referencama 8.0.34. Za tuning se prikazuje numerisana metoda koja sadrži obradu, a pomoćni parser je posebno u Roslyn izlazu.

## Medijani po scenariju

Svaka ćelija prikazuje µs/poziv i B/poziv. Rasponi pojedinačnih mjerenja ostaju u CSV datotekama.

| Scenarij | Pronađeno | Baseline | T1 | T2 | T3 | Refaktoring |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Bez filtera, 16 proizvoda | 16 | 62.502 / 54914.5 | 40.501 / 41013.2 | 40.943 / 41013.2 | 37.532 / 39349.2 | 37.296 / 39373.2 |
| Bez filtera, 256 proizvoda | 256 | 489.295 / 468109.2 | 127.512 / 227155.4 | 127.972 / 227155.4 | 121.253 / 225491.4 | 122.380 / 225515.4 |
| Raspon, 16 proizvoda | 15 | 119.143 / 63609.2 | 90.430 / 50474.9 | 90.146 / 50306.9 | 88.930 / 50306.9 | 87.165 / 50306.9 |
| Kombinovani filteri, 256 proizvoda | 50 | 322.049 / 187691.3 | 233.489 / 140112.3 | 232.144 / 140239.6 | 230.432 / 139936.3 | 231.200 / 139936.3 |
| Prazan rezultat, 16 proizvoda | 0 | 84.537 / 41496.5 | 88.644 / 41777.6 | 87.724 / 41777.6 | 86.744 / 41777.3 | 86.244 / 41802.3 |

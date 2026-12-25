# Benchmark rezultati

[175 pojedinačnih mjerenja](BenchmarkMjerenja.csv) · [Roslyn metrike po fazama](CodeMetrics.log)

## Uslovi i ponavljanje mjerenja

Runtime: 8.0.34; OS: Arch Linux. Korišten je EF Core InMemory 8.0.14, Release konfiguracija, Intel Core i5-12500H, logički CPU 0 i `DOTNET_TieredCompilation=0`. Za svaki scenarij izvršeno je 600 zagrijavajućih poziva i 7 serija po 1200 mjerenih poziva. CSV čuva svih sedam serija po fazi i scenariju, a tabela prikazuje medijane.

Svaki poziv uključuje kreiranje i oslobađanje konteksta, upit, izračun i pripremu `ViewResult`. Vrijeme je mjereno pomoću `Stopwatch`, a alokacije pomoću `GC.GetAllocatedBytesForCurrentThread()`. Priprema podataka, ispis i Razor renderovanje su izvan mjerenja. Rezultati se odnose na InMemory provider.

Za pojedinu fazu izdvoji commit naveden u CSV-u u zaseban direktorij pomoću `git archive`. U naredbi zamijeni putanju do aplikacije iz te kopije. Bez parametra `SearchAppProject` pokretač koristi trenutnu aplikaciju.

```bash
dotnet build Implementacija/Cvjecara_Latica/Cvjecara_Latica.BenchmarkHaris/Cvjecara_Latica.BenchmarkHaris.csproj \
  -c Release -p:SearchAppProject="/putanja/do/arhivske/Cvjecara_Latica.csproj"
DOTNET_TieredCompilation=0 taskset -c 0 dotnet \
  Implementacija/Cvjecara_Latica/Cvjecara_Latica.BenchmarkHaris/bin/Release/net8.0/Cvjecara_Latica.BenchmarkHaris.dll
```

Za statičke metrike pokreni [Probe.csproj]../../Implementacija/Cvjecara_Latica/AlatiHaris/CodeMetrics/Probe.csproj s .NET SDK-om 11.0.101. Argumenti su direktorij aplikacije izgrađene u Release konfiguraciji te net8.0 referentni direktoriji paketa `Microsoft.NETCore.App.Ref` i `Microsoft.AspNetCore.App.Ref`, oba verzije 8.0.34. Metrike tuninga pripadaju numerisanim metodama koje sadrže obradu.

## Medijani po scenariju

Svaka ćelija prikazuje µs/poziv i B/poziv. Rasponi pojedinačnih mjerenja ostaju u CSV-u.

| Scenarij | Pronađeno | Baseline | T1 | T2 | T3 | Refaktoring |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Bez filtera, 16 proizvoda | 16 | 62.502 / 54914.5 | 40.501 / 41013.2 | 40.943 / 41013.2 | 37.532 / 39349.2 | 37.296 / 39373.2 |
| Bez filtera, 256 proizvoda | 256 | 489.295 / 468109.2 | 127.512 / 227155.4 | 127.972 / 227155.4 | 121.253 / 225491.4 | 122.380 / 225515.4 |
| Raspon, 16 proizvoda | 15 | 119.143 / 63609.2 | 90.430 / 50474.9 | 90.146 / 50306.9 | 88.930 / 50306.9 | 87.165 / 50306.9 |
| Kombinovani filteri, 256 proizvoda | 50 | 322.049 / 187691.3 | 233.489 / 140112.3 | 232.144 / 140239.6 | 230.432 / 139936.3 | 231.200 / 139936.3 |
| Prazan rezultat, 16 proizvoda | 0 | 84.537 / 41496.5 | 88.644 / 41777.6 | 87.724 / 41777.6 | 86.744 / 41777.3 | 86.244 / 41802.3 |

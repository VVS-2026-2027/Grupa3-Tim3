# Benchmark rezultati

Mjerenje svih pet verzija je ponovljeno na commitu `1591bab` u Release konfiguraciji, na .NET 8.0.34 i EF Core InMemory. Za svaki scenarij izvršeno je 600 zagrijavajućih poziva i sedam serija po 1.200 mjerenih poziva. Vrijednosti u tabeli su medijani u µs i B po pozivu.

| Scenarij | Pronađeno | Baseline | T1 | T2 | T3 | Refaktoring |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Bez filtera, 16 proizvoda | 16 | 61.258 / 54914.5 | 41.536 / 41013.2 | 42.356 / 41013.2 | 35.966 / 39349.2 | 35.386 / 39373.2 |
| Bez filtera, 256 proizvoda | 256 | 463.455 / 468109.2 | 128.462 / 227155.4 | 120.175 / 227154.9 | 117.235 / 225491.4 | 114.103 / 225515.4 |
| Raspon, 16 proizvoda | 15 | 113.732 / 63609.2 | 89.738 / 50474.9 | 84.624 / 50594.9 | 86.323 / 50306.9 | 84.088 / 50306.9 |
| Kombinovani filteri, 256 proizvoda | 50 | 313.185 / 187402.6 | 228.489 / 140111.8 | 220.843 / 140336.3 | 224.789 / 140017.1 | 222.428 / 140224.3 |
| Prazan rezultat, 16 proizvoda | 0 | 80.856 / 41208.4 | 86.183 / 41777.6 | 84.118 / 42066.0 | 84.917 / 41777.3 | 83.632 / 41801.3 |

Iz korijena repozitorija pokreni isti [benchmark projekat](../../Implementacija/Cvjecara_Latica/Cvjecara_Latica.BenchmarkHaris/Cvjecara_Latica.BenchmarkHaris.csproj) za verzije 0 do 4.

```bash
projekt=Implementacija/Cvjecara_Latica/Cvjecara_Latica.BenchmarkHaris/Cvjecara_Latica.BenchmarkHaris.csproj
dotnet build "$projekt" -c Release
for verzija in 0 1 2 3 4; do
  DOTNET_TieredCompilation=0 taskset -c 0 dotnet run --project "$projekt" -c Release --no-build -- "$verzija"
done
```

[Roslyn izlaz](CodeMetrics.log) dobija se iz [Probe.csproj](../../Implementacija/Cvjecara_Latica/AlatiHaris/CodeMetrics/Probe.csproj) uz SDK 11.0.101. Argumenti su direktorij aplikacije izgrađene u Release konfiguraciji i net8.0 direktoriji paketa `Microsoft.NETCore.App.Ref` i `Microsoft.AspNetCore.App.Ref`, oba verzije 8.0.34.

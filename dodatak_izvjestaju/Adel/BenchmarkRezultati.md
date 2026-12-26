# Benchmark rezultati - `CartsController.SubmitOrderFinal`

Mjerenje pet verzija je ponovljeno u Release konfiguraciji, u radnom stablu zasnovanom na commitu `9abc29a`, 26.12.2026. Benchmark koristi EF Core InMemory i mockiran e-mail servis. Okruzenje: .NET SDK 11.0.100, runtime .NET 8.0.11, OS build 10.0.26300.0, 16 logickih procesora.

Scenariji: karticno placanje s 1, 5 i 20 stavki; placanje pouzecem s 5 stavki; prazna korpa. Ukupan iznos odgovara seediranim proizvodima (6, 40, 310, 40 i 0). Za svaku varijantu i scenario izvrseno je 600 zagrijavajucih poziva i sedam rundi po 1.200 mjerenih poziva. Svaka celija prikazuje medijanu i MAD (medijanu apsolutnih odstupanja) prosjeka po rundi. Vrijeme je u mikrosekundama po pozivu; alokacija je u bajtima po pozivu. Kreiranje baze, seediranje i kreiranje kontrolera nisu ukljuceni u mjereni interval.

## Vrijeme (us/poziv; medijana +/- MAD)

| Scenario | Baseline | T1 | T2 | T3 | Refaktoring |
| --- | ---: | ---: | ---: | ---: | ---: |
| Kartica, 1 stavka | 290.0 +/- 25.4 | 256.5 +/- 0.6 | 261.3 +/- 2.4 | 256.7 +/- 1.6 | 258.6 +/- 4.9 |
| Kartica, 5 stavki | 345.4 +/- 8.8 | 316.9 +/- 1.3 | 321.1 +/- 3.9 | 329.6 +/- 7.7 | 325.5 +/- 2.0 |
| Kartica, 20 stavki | 583.4 +/- 3.3 | 544.1 +/- 1.2 | 546.7 +/- 6.8 | 542.8 +/- 5.1 | 549.8 +/- 3.0 |
| Pouzece, 5 stavki | 336.5 +/- 5.4 | 321.0 +/- 0.8 | 325.8 +/- 8.1 | 317.3 +/- 3.2 | 318.8 +/- 1.7 |
| Prazna korpa | 73.9 +/- 1.7 | 73.0 +/- 0.4 | 72.7 +/- 0.9 | 77.3 +/- 2.0 | 71.9 +/- 1.0 |

## Alocirana memorija (B/poziv; medijana +/- MAD)

| Scenario | Baseline | T1 | T2 | T3 | Refaktoring |
| --- | ---: | ---: | ---: | ---: | ---: |
| Kartica, 1 stavka | 76867 +/- 9 | 74874 +/- 1 | 75042 +/- 1 | 75114 +/- 0 | 75346 +/- 1 |
| Kartica, 5 stavki | 122556 +/- 3 | 116372 +/- 1 | 116949 +/- 1 | 116922 +/- 1 | 117156 +/- 0 |
| Kartica, 20 stavki | 301951 +/- 1 | 280051 +/- 1 | 281708 +/- 1 | 281323 +/- 2 | 281556 +/- 1 |
| Pouzece, 5 stavki | 122564 +/- 1 | 116389 +/- 1 | 116965 +/- 2 | 116938 +/- 0 | 117173 +/- 0 |
| Prazna korpa | 29675 +/- 0 | 29675 +/- 1 | 29672 +/- 1 | 29673 +/- 1 | 29675 +/- 1 |

T1-T3 su `SubmitOrderFinal1`-`SubmitOrderFinal3`. Kod kartice s 5 stavki, T1 je oko 8,3% brzi i alocira oko 5,0% manje memorije od baselinea. Kod kartice s 20 stavki, T3 je najbrzi (542,8 us), dok T1 ima najmanju alokaciju (280.051 B). Kod prazne korpe razlike u vremenu su male i ne treba ih tumaciti kao znacajno ubrzanje. MAD prikazuje tipicno odstupanje izmedju rundi; medijana smanjuje uticaj pojedinacnih pauza racunara.

Mjerenje poziva koristi `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`. Rezultati su orijentacijski: InMemory baza ne predstavlja SQL Server, mockirani e-mail ne mjeri mrezni servis, a vrijeme zavisi od racunara i JIT-a. Build je zavrsio uz NU1902 upozorenja za MailKit i MimeKit.

Pokretanje iz korijena repozitorija:

```powershell
dotnet run -c Release --project .\Implementacija\Cvjecara_Latica\Cvjecara_Latica.BenchmarkAdel\Cvjecara_Latica.BenchmarkAdel.csproj
```


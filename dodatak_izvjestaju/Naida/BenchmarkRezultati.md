# Rezultati benchmarka – VerifyCode

* **Okruženje:** .NET 8.0.34, Microsoft Windows 10.0.26300, Release konfiguracija
* **Alat:** `Stopwatch` i `GC.GetAllocatedBytesForCurrentThread()`
* **Mjerenje:** 100.000 poziva zagrijavanja, zatim 15 serija x 100.000 poziva; prikazan je medijan
* **Pokretanje:** `dotnet run -c Release --project Cvjecara_Latica.BenchmarkNaida`

| Ispravan kod | µs/poziv | B/poziv |
| :--- | ---: | ---: |
| VerifyCode (baseline) | 0.380 | 384 |
| VerifyCode1 | 0.387 | 384 |
| VerifyCode2 | 0.384 | 384 |
| VerifyCode3 | 0.124 | 320 |
| VerifyCode4 | 0.126 | 320 |

| Pogrešan kod | µs/poziv | B/poziv |
| :--- | ---: | ---: |
| VerifyCode (baseline) | 0.419 | 224 |
| VerifyCode1 | 0.414 | 224 |
| VerifyCode2 | 0.420 | 224 |
| VerifyCode3 | 0.129 | 160 |
| VerifyCode4 | 0.122 | 160 |

| Neispravni znakovi (12a-4x) | µs/poziv | B/poziv |
| :--- | ---: | ---: |
| VerifyCode (baseline) | 0.498 | 352 |
| VerifyCode1 | 0.500 | 352 |
| VerifyCode2 | 0.501 | 352 |
| VerifyCode3 | 0.196 | 288 |
| VerifyCode4 | 0.192 | 288 |
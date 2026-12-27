# Izvjestaj - Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Adel Dervic
* **Tim / Grupa:** Tim 3 / Grupa 3
* **Analizirana metoda:** `CartsController.SubmitOrderFinal()`
* **Grana:** `projekat-2`

> Napomena: osnovna metoda prima ukupan iznos narudzbe kao ulazni parametar; ne racuna ga ponovo. Analiza obracuna zato opisuje mapiranje nacina placanja i formiranje podataka za potvrdu.

## 0. Odabir metode i uslovi zadatka

`SubmitOrderFinal` zavrsava narudzbu prijavljenog korisnika: ucitava korpu, validira broj kartice i model, formira uplatu i narudzbu, salje e-mail potvrdu i pravi zapise `ProductOrder`. Metoda sadrzi uslovne odluke i petlju te zadovoljava trazeni prag ciklomatske kompleksnosti. Osnovna metoda nije prosirivana vjestackim granama.

## 1. McCabe metrika i kontrolni graf

### 1.1. Rucni proracun

Odluke u osnovnoj metodi:

1. `cartItems.Any()` - uslov za praznu korpu;
2. `paymentTypeString == "Card"`;
3. `string.IsNullOrWhiteSpace(BankAccount)` - drugi operand kratkog spoja `&&`;
4. `!ModelState.IsValid`;
5. izbor `paymentTypeString == "Delivery"`;
6. `user != null`;
7. ternarni izbor oznake placanja u e-mailu;
8. `foreach` kroz stavke korpe.

Prema `V(G) = broj odluka + 1`, rucna ciklomatska kompleksnost iznosi **9**. Kratkospojni `&&` tretiran je kao dodatna binarna odluka, u skladu s granama kontrolnog grafa. Ekvivalentno, uz 8 predikatnih cvorova, `V(G)=E-N+2P=9`, gdje je `P=1`.

![Kontrolni graf metode SubmitOrderFinal](dodatak_izvjestaju/Adel/KontrolniGraf.jpeg)

Tok grafa: ulaz, ucitavanje korpe, provjera prazne korpe, validacija kartice i modela, izbor placanja, cuvanje uplate i narudzbe, provjera korisnika i slanje e-maila, praznjenje korpe, petlja za `ProductOrder` zapise i izlaz `OrderSuccess`. Svaka odluka ima true i false granu; petlja ima povratnu i izlaznu granu.

### 1.2. Code Metrics i kvalitet

| Verzija | Rucni McCabe | Visual Studio McCabe | MI | Napomena |
| --- | ---: | ---: | ---: | --- |
| `SubmitOrderFinal` | 9 | nije ocitan | nije ocitan | Baseline; osnovna metoda |
| `SubmitOrderFinal1` | 9 | nije ocitan | nije ocitan | Grupisanje upisa u bazu |
| `SubmitOrderFinal2` | 10 | nije ocitan | nije ocitan | `StringBuilder` petlja i `Count` za materijaliziranu listu |
| `SubmitOrderFinal3` | 10 | nije ocitan | nije ocitan | Unaprijed dimenzionirana lista i `AddRange` |
| `SubmitOrderFinalRefactored` | 5 | nije ocitan | nije ocitan | Dio odluka izdvojen u pomocne metode |

Fajl `dodatak_izvjestaju/Adel/CodeCoverageMetode.png` trenutno prikazuje ReportGenerator tabelu pokrivenosti i kompleksnosti, a ne Visual Studio Code Metrics. Zato njegove vrijednosti nisu unesene kao MI, LOC ili coupling. Za stvarno poredjenje treba preuzeti te metrike iz Visual Studio Analyze > Calculate Code Metrics za iste metode i zamijeniti sliku. Refaktorisana glavna metoda ima rucni McCabe 5, ali odluke su premjestene u pomocne metode; za ukupnu odrzivost treba gledati i njihove metrike.

### 1.3. Diskusija

Vrijednost 9 prelazi minimum 7 i ukazuje na vise nezavisnih tokova koje treba pokriti testovima. Glavni uzroci su prazna korpa, validacija kartice, `ModelState`, izbor tipa placanja, postojanje korisnika i petlja za proizvode. Ekstrakcija pomocnih metoda poboljsava citljivost glavne akcije, ali ne uklanja slozenost iz cijelog procesa.

## 2. White-box testiranje

Testovi su u `Implementacija/Cvjecara_Latica/Cvjecara_Latica.Tests/AdelTest/SubmitOrderFinalWhiteBoxTests.cs`; regresijski testovi varijanti su u `SubmitOrderFinalVariantsTests.cs`. Ispred svakog unit testa nalazi se komentar s white-box tehnikom i konkretnim slucajem.

| Tehnika | Primjena |
| --- | --- |
| Statement coverage | Prazna korpa, nevalidan model i uspjesna obrada s/bez korisnika |
| Branch/decision coverage | Prazna/neprazna korpa, kartica/dostava, validan/nevalidan model, korisnik postoji/ne postoji |
| Condition coverage | Oba operanda uslova za karticu testirana su kroz true/false ishode |
| MC/DC | Kartica s praznim i popunjenim brojem izoluje uticaj provjere broja; dostava pokriva prvi operand kao false |
| Loop coverage | 1, 2 i 5 stavki; nula iteracija nije dostizna u `foreach` jer prazna korpa ranije izlazi |
| Data-flow coverage | Prate se `userId`, `BankAccount`, `selectedPaymentType`, `total` i `ProductQuantity` od definicije do upotrebe |
| Path coverage | Potpun skup putanja nije konacan zbog petlje; testirane su reprezentativne putanje P1-P10 navedene u testovima |

### 2.1.1. Pregled konkretnih testnih slucajeva

Tabela povezuje reprezentativne putanje kontrolnog grafa s imenima testova i ocekivanim ishodima. Testovi su u `SubmitOrderFinalWhiteBoxTests.cs`; regresijski testovi koji porede implementacije su u `SubmitOrderFinalVariantsTests.cs`.

| ID | Testna metoda | Ulaz / uslov | Ocekivani izlaz i provjera | Putanja / grana |
| --- | --- | --- | --- | --- |
| TC-01 | `SubmitOrderFinal_EmptyCart_RedirectsToIndexAndSavesNothing` | Prazna korpa | Redirect na `Index`; nema Payment/Order zapisa ni e-maila | P1: D1=true |
| TC-02 | `SubmitOrderFinal_CardWithoutCardNumber_ReturnsConfirmOrderViewWithError` | Card; broj kartice je null, prazan ili samo razmaci | `ConfirmOrder`; greška za `BankAccount`; nema Payment zapisa ni e-maila | P2: D2a=true, D2b=true, D3=true |
| TC-03 | `SubmitOrderFinal_CardWithNumberButInvalidModelState_ReturnsConfirmOrderView` | Card s brojem; ModelState već nevalidan | `ConfirmOrder`; total se vraća u ViewData; nema Payment zapisa | P3: D2a=true, D2b=false, D3=true |
| TC-04 | `SubmitOrderFinal_DeliveryWithInvalidModelState_ReturnsConfirmOrderViewWithFormData` | Delivery; ModelState nevalidan | `ConfirmOrder`; forma i datum su vraćeni; nema e-maila | P4: D2a=false, D3=true |
| TC-05 | `SubmitOrderFinal_DeliveryWithExistingUser_CreatesCashPaymentOrderAndSendsEmail` | Delivery; korisnik postoji; jedna stavka količine 2 | Cash Payment i Order s iznosom 73.5; korpa očišćena; ProductOrder ima količinu 2; šalje se e-mail za pouzeće | P5: D4=true, D5=true, petlja jednom |
| TC-06 | `SubmitOrderFinal_DeliveryWithoutUser_CreatesOrderButSendsNoEmail` | Delivery; korisnik nije u bazi | Narudžba se kreira; e-mail se ne šalje | P6: D4=true, D5=false |
| TC-07 | `SubmitOrderFinal_UnknownPaymentType_IsTreatedAsCreditCard` | `Online`, `card` ili null; korisnik postoji | Postojeći kod tretira vrijednost kao CreditCard; e-mail s oznakom „Credit Card” | P7: D4=false, D5=true |
| TC-08 | `SubmitOrderFinal_UnknownPaymentTypeWithoutUser_CreatesCreditCardPaymentWithoutEmail` | `Online`; korisnik nije u bazi | CreditCard Payment se kreira; e-mail se ne šalje | P8: D4=false, D5=false |
| TC-09 | `SubmitOrderFinal_CardWithNumberAndExistingUser_CreatesCreditCardPaymentAndSendsEmail` | Card s brojem; korisnik postoji; dvije stavke | CreditCard Payment s brojem kartice; dvije ProductOrder stavke; e-mail se šalje | P9: D2a=true, D2b=false, D5=true, petlja dva puta |
| TC-10 | `SubmitOrderFinal_CardWithNumberWithoutUser_CreatesPaymentWithoutEmail` | Card s brojem; korisnik nije u bazi | Payment se kreira s brojem kartice; e-mail se ne šalje | P10: D5=false |
| TC-11 | `SubmitOrderFinal_CartWithNItems_CreatesOneProductOrderPerItem` | 1, 2 ili 5 stavki | Broj ProductOrder zapisa jednak je broju stavki | Petlja: 1, 2 i više iteracija |
| TC-12 | `SubmitOrderFinal_NullQuantity_StoresQuantityOne` | Jedna stavka s `ProductQuantity=null` | ProductOrder količina postaje 1 zbog `?? 1` | Tok podataka kroz tijelo petlje |
| TC-13 | `SubmitOrderFinal_OtherUsersCartItems_AreNotRemoved` | Korpa sadrži i stavku drugog korisnika | Stavka drugog korisnika ostaje; narudžba bilježi samo korisnikovu stavku | Tok podataka `userId` kroz filter korpe |

TC-02 ima tri `DataRow` ulaza; TC-07 ima tri ulaza; TC-11 ima tri broja stavki. To su varijacije istih testnih metoda, ne dodatne zasebne metode.

Regresijski skup `SubmitOrderFinalVariantsTests` pokreće iste četiri reprezentativne putanje nad baselineom, `SubmitOrderFinal1`, `SubmitOrderFinal2`, `SubmitOrderFinal3` i `SubmitOrderFinalRefactored`: kartica s dvije stavke, pouzeće bez korisnika, kartica bez broja i prazna korpa. Za svaku varijantu provjerava se isti rezultat i relevantni zapisi/e-mail.

Putanje P1-P10 predstavljaju odabrane nezavisne tokove kroz glavne odluke; nisu tvrdnja da je iscrpljena svaka kombinacija ulaza. Potpuna path coverage nije praktično konačna zbog petlje. Loop coverage zato posebno provjerava 1, 2 i 5 iteracija; nula iteracija u petlji nije dostižna jer se prazna korpa ranije vraća.

Adelovi white-box i regresijski testovi su pokrenuti uz filter za `SubmitOrderFinalWhiteBoxTests` i `SubmitOrderFinalVariantsTests`: **39 prolaznih, 0 neuspjesnih**, oko 2,7 sekundi. Snimak: ![Rezultat pokretanja Adelovih testova](dodatak_izvjestaju/Adel/Testovi.png).

Coverage summary u `CodeCoverage.png` obuhvata cijeli `CartsController`: 46,3% line i 41,4% branch coverage. Method table u `CodeCoverageMetode.png` prikazuje baseline `SubmitOrderFinal()` sa 100% line i 97,22% branch coverage; ta slika je coverage/complexity prikaz, ne Visual Studio Code Metrics.

## 3. Code tuning

Benchmark je ponovljen sa pet scenarija: karticno placanje s 1, 5 i 20 stavki, placanje pouzecem s 5 stavki i prazna korpa. Koristeno je 600 zagrijavajucih poziva i sedam rundi po 1.200 poziva. Svaka celija prikazuje medijanu i MAD prosjeka po rundi. Puna metodologija i rezultati nalaze se u [BenchmarkRezultati.md](dodatak_izvjestaju/Adel/BenchmarkRezultati.md).

Za karticno placanje s pet stavki:

| Verzija | Vrijeme (us/poziv; medijana +/- MAD) | Alokacija (B/poziv; medijana +/- MAD) | McCabe rucni |
| --- | ---: | ---: | ---: |
| Baseline | 345.4 +/- 8.8 | 122556 +/- 3 | 9 |
| `SubmitOrderFinal1` | 316.9 +/- 1.3 | 116372 +/- 1 | 9 |
| `SubmitOrderFinal2` | 321.1 +/- 3.9 | 116949 +/- 1 | 10 |
| `SubmitOrderFinal3` | 329.6 +/- 7.7 | 116922 +/- 1 | 10 |
| `SubmitOrderFinalRefactored` | 325.5 +/- 2.0 | 117156 +/- 0 | 5 u glavnoj metodi |

U tom scenariju T1 je oko 8,3% brzi i alocira oko 5,0% manje memorije od baselinea. Rezultati zavise od broja stavki i tipa placanja: za karticu s 20 stavki T3 je najbrzi, dok T1 ima najmanju alokaciju. Razlike kod prazne korpe su male; nijedna varijanta ne pobijedjuje u svim scenarijima.

Mjerenje koristi EF Core InMemory i mockiran e-mail servis. Seediranje baze i kreiranje kontrolera su izvan mjerenog intervala; alokacije se mjere s `GC.GetAllocatedBytesForCurrentThread()`. Rezultati nisu mjerenje SQL Servera ili stvarnog slanja e-maila. Build je zavrsio uz NU1902 upozorenja za MailKit i MimeKit.

## 4. Refaktoring

Primijenjene su sljedece stavke checklist-e:

| Promjena | Stavka checklist-e | Efekat |
| --- | --- | --- |
| Izdvajanje korisnickog ID-a i ucitavanja korpe | Extract Method | Glavna metoda kraca; ponasanje ostaje isto |
| Izdvajanje validacije kartice i pripreme `ConfirmOrder` | Extract Method | Razdvaja validaciju od upisa narudzbe |
| Izdvajanje kreiranja Payment/Order/ProductOrder | Extract Method | Pomocne metode imaju jasnije odgovornosti |
| `FinalOrderInfo` za e-mail podatke | Introduce Parameter Object | Smanjuje broj zasebnih argumenata |
| Imenovane konstante za tipove i tekstove placanja | Replace Magic Literal with Constant | Uklanja ponovljene string literale |
| `FinalSendConfirmationEmailAsync` i rani povratak za nepostojeceg korisnika | Extract Method / Return as soon as you know the answer | Glavna akcija jasnije prikazuje tok |

Refaktorisana metoda i pomocne metode nalaze se u `CartsController.SubmitOrderFinalRefactored.cs`. McCabe glavne metode se smanjuje sa 9 na 5 jer su petlja i dio odluka izdvojeni; ukupna slozenost procesa nije jednaka samo toj vrijednosti. MI, LOC i coupling treba dopuniti nakon ocitavanja u Visual Studio Code Metrics.

## 5. Zakljucak i stavke za zavrsnu predaju

Implementirani su testni slucajevi, tri tuning faze, refaktorisana varijanta, prosireni benchmark i kontrolni graf. Benchmark sada koristi realistican ukupan iznos za svaki broj stavki i prikazuje medijanu uz MAD kroz sedam rundi.

Za zavrsnu predaju jos treba dodati stvarni Visual Studio Code Metrics screenshot kao `CodeMetrics.png` i unijeti tacne MI/LOC/coupling vrijednosti za baseline i varijante. Te alatne vrijednosti treba preuzeti iz alata prije predaje; nisu procijenjene. Ostali screenshotovi i benchmark su prisutni u folderu Adel.



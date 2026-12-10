# eKafić – rezervacija mjesta u kafiću

Seminarski rad iz predmeta **Razvoj softvera II** (FIT, Univerzitet „Džemal Bijedić“).

Sistem omogućava korisnicima da putem mobilne aplikacije pregledaju kafiće, vide raspored stolova
i rezervišu slobodan sto u odabranom terminu, dok osoblje kafića putem desktop aplikacije upravlja
kafićima, rasporedom stolova, rezervacijama, korisnicima, referentnim podacima i izvještajima.

## Arhitektura

| Dio | Tehnologija | Opis |
|---|---|---|
| `eKafic.API` | ASP.NET Core 8 (C#) | REST API, JWT autentifikacija, EF Core (SQL Server), sistem preporuke; e-mail poruke objavljuje na RabbitMQ u pozadini (zahtjev ne čeka broker; ako RabbitMQ nije dostupan, slanje se ponavlja nakon 1 s, 2 s, 4 s, 8 s... najviše 30 s) |
| `eKafic.Worker` | .NET 8 (zaseban kontejner) | Preuzima poruke sa RabbitMQ-a i šalje e-mailove (SMTP), uz ponavljanje neuspjelog slanja (1 s, 2 s, 4 s, 8 s) |
| `eKafic.Services` | .NET 8 class library | Entiteti, DbContext, migracije, servisi, state machine rezervacija, seed |
| `eKafic.Model` | .NET 8 class library | DTO, request i search objekti, izuzeci, konstante |
| `UI/ekafic_desktop` | Flutter (Windows) | Administratorska aplikacija sa modulom za izvještavanje (PDF) |
| `UI/ekafic_mobile` | Flutter (Android) | Klijentska aplikacija za rezervacije |
| `UI/ekafic_shared` | Flutter paket | Zajednički modeli, API klijent i widgeti za obje aplikacije |

Servisi u `docker-compose.yml`: **sqlserver**, **rabbitmq**, **mailhog** (testni SMTP server), **api**, **worker**.
API i worker se pokreću tek kada SQL Server i RabbitMQ prođu healthcheck (RabbitMQ: `check_port_connectivity`,
tj. kada AMQP port stvarno prima konekcije).

## Pokretanje

### 1. Konfiguracija

Sve konfiguracijske vrijednosti (konekcija na bazu, JWT ključ, RabbitMQ, SMTP...) nalaze se u datoteci `.env`
u root folderu. U repozitoriju je ta datoteka spakovana u **`.env-tajne.zip`** (šifra: `fit`).

```
Raspakujte .env-tajne.zip u root folder repozitorija (pored docker-compose.yml) → nastaje datoteka .env
```

### 2. Backend (Docker)

```bash
docker compose up --build
```

- API: http://localhost:5000 (Swagger: http://localhost:5000/swagger)
- RabbitMQ Management: http://localhost:15672 (korisnik/lozinka iz `.env`)
- MailHog (pregled poslanih e-mailova, npr. koda za reset lozinke): http://localhost:8025
- Logovi: `docker compose logs api worker`, a dnevne log datoteke se čuvaju u volumenima `apilogs` i `workerlogs`
  (`/app/logs` u kontejnerima) – greške se logiraju sa metodom, putanjom i korisnikom kako bi se problem mogao reproducirati.

Pri prvom pokretanju API automatski primjenjuje migracije i puni bazu testnim podacima
(kafići sa slikama, stolovi, korisnici, rezervacije u svim statusima, recenzije, obavijesti).

### 3. Desktop aplikacija (Windows)

```bash
cd UI/ekafic_desktop
flutter pub get
flutter run -d windows --dart-define=API_BASE_URL=http://localhost:5000
```

### 4. Mobilna aplikacija (Android emulator)

```bash
cd UI/ekafic_mobile
flutter pub get
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5000
```

Adresa API-ja se čita preko `String.fromEnvironment('API_BASE_URL')`; podrazumijevane vrijednosti su
`http://localhost:5000` (desktop) i `http://10.0.2.2:5000` (Android emulator).

### Build za predaju

Skripta pravi oba builda i ZIP arhivu `fit-build-GGGG-MM-DD.zip` (u root folderu) sa putanjama iz uputa
(`ekafic_mobile/build/app/outputs/flutter-apk/app-release.apk` i `ekafic_desktop/build/windows/x64/runner/Release/`):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build-release.ps1
```

Ručno, iz root foldera repozitorija:

```bash
cd UI/ekafic_mobile && flutter clean && flutter build apk --release && cd ../..
cd UI/ekafic_desktop && flutter clean && flutter build windows --release && cd ../..
```

Arhiva se postavlja isključivo u **GitHub Releases** (immutable release, prvo kao draft); `.env` i build fajlovi se ne commitaju.

## Pristupni podaci

| Kontekst | Korisničko ime | Lozinka |
|---|---|---|
| Desktop verzija (Admin) | `desktop` | `test` |
| Mobilna verzija (Korisnik) | `mobile` | `test` |
| Drugi administrator | `admin2` | `test` |
| Radnik kafića (desktop i mobilna) – „Kafić Sarajevo Centar“ | `radnik` | `test` |
| Radnik kafića (desktop i mobilna) – „Book & Coffee“ | `radnik2` | `test` |
| Drugi korisnici (npr.) | `lejla.k`, `emir.b`, `sara.m` | `test` |

Desktop aplikacija dozvoljava prijavu administratorima i radnicima kafića, a mobilna korisnicima (gostima) i radnicima.
Uloge: **Admin** (sve, samo desktop), **Radnik** (raspored i zauzetost stolova svog kafića; na telefonu samo
zauzet/slobodan), **Korisnik** (mobilna aplikacija).

## Glavne funkcionalnosti

**Desktop:** pregled i pretraga rezervacija (filteri: kafić, status, period) sa brojem gostiju po rezervaciji i
ukupnim brojem gostiju za odabrane filtere, i njihova obrada
(potvrda, odbijanje uz razlog, otkazivanje, završavanje, audit historija); broj novih zahtjeva na čekanju se
prikazuje u bočnom meniju i lista se sama osvježava (provjera svakih 30 sekundi), CRUD kafića (slika, galerija,
lokacija na karti, radno vrijeme, pogodnosti), raspored stolova po zonama (prevlačenje stolova),
korisnici (uređivanje, deaktivacija, promjena lozinke, dodjela uloge Radnik i kafića u kojem radi), referentni podaci (gradovi, države, zone,
oblici stola, pogodnosti, razlozi otkazivanja), tri PDF izvještaja (preuzimanje i štampa; zauzetost sadrži broj
gostiju, a popunjenost stolova uključuje i goste bez rezervacije koje evidentiraju radnici) i sekcija *Sistem preporuke* (tačnost aktivnog ML modela, historija treniranja, ručno treniranje).

**Desktop – radnik kafića:** vidi samo raspored stolova svog kafića; označava sto kao zauzet ili slobodan
(gosti bez rezervacije), mijenja raspored (prevlačenje), broj mjesta, zonu i oblik stola. Zauzet sto se ne može
rezervisati za termine koji počinju u naredna 2 sata, a svaka promjena se upisuje u tabelu `ZauzetostiStolova`.

**Mobilna – radnik kafića:** nakon prijave vidi samo stolove svog kafića po zonama i dodirom ih označava
zauzetim ili slobodnim (lista se automatski osvježava svakih 30 sekundi). Administracija je samo u desktop aplikaciji.

**Mobilna:** registracija, prijava, reset lozinke šestocifrenim kodom poslanim e-mailom (važi 15 minuta, poništava se
nakon 5 pogrešnih unosa), pregled i pretraga kafića,
detalji kafića (master-details, uključujući slične kafiće prema ML modelu), omiljeni kafići, rezervacija stola na
rasporedu uz broj gostiju (1–20) i provjeru dostupnosti,
analiza gužve na detaljima kafića (kada je obično najviše, a kada najmanje ljudi, popunjenost po satima za
svaki dan – na osnovu rezervacija i zauzetosti stolova u zadnjih 8 sedmica), pregled i otkazivanje rezervacija
(predstojeće: najnovije poslani zahtjev na vrhu; historija: najskorija posjeta na vrhu),
recenzije nakon posjete, personalizovane preporuke sa objašnjenjem (ML model), in-app obavijesti
sa automatskim osvježavanjem, uređivanje profila i slike.

## Poslovna logika rezervacije

Statusi: `NaCekanju → Potvrdjena → Zavrsena`, `NaCekanju → Odbijena`, `NaCekanju/Potvrdjena → Otkazana`.
Prelazi i pravila su centralizovani u `eKafic.Services/StateMachine/RezervacijaStateMachine.cs`.
Server provjerava preklapanje termina (za sto i za korisnika, u serializable transakciji), kapacitet stola,
radno vrijeme kafića, trajanje (30 min – 6 h), otkazivanje najkasnije 2 sata prije termina, a svaka promjena
statusa se upisuje u audit tabelu `RezervacijeHistorija` i šalje obavijest korisniku (in-app + e-mail).
Pozadinski servis u API-ju šalje podsjetnike 2 sata prije termina i automatski odbija neobrađene zahtjeve.

Sva vremena se u bazi čuvaju u UTC-u (`DateTime.UtcNow`); API ih vraća sa oznakom zone, a aplikacije ih prikazuju
u lokalnom vremenu. Radno vrijeme kafića i datumi u filterima su u lokalnom vremenu (vremenska zona `TZ` iz `.env`).

Brisanje je onemogućeno (uz poruku o razlogu i onemogućeno dugme u aplikaciji) kada zapis koriste drugi podaci:
kafić sa rezervacijama ili radnicima, sto sa rezervacijama, referentni podatak koji se koristi. Umjesto brisanja
kafić ili sto se deaktivira. Greške validacije sa servera vraćaju se po polju i prikazuju ispod odgovarajuće kontrole.

## Struktura koda

- `eKafic.API/Controllers` – po jedan kontroler u datoteci; kontroleri samo pozivaju servise (kontroler → servis → DbContext).
- `eKafic.Services/Services`, `Interfaces`, `Helpers` – po jedna klasa/interfejs u datoteci; poslovna pravila rezervacija
  su u `StateMachine/RezervacijaStateMachine.cs`, a sistem preporuke u folderu `Recommender` (model, treniranje, preporuke).
- `eKafic.Model` – DTO/request/search objekti, custom izuzeci (`BusinessException`, `NotFoundException`...), konstante
  (`Roles`, `AppConstants`, `QueueNames`) i `ConfigKeys` (nazivi varijabli iz `.env`).

## Sistem preporuke

Preporuke daje model mašinskog učenja **Matrix Factorization** (kolaborativno filtriranje, ML.NET). Model se trenira
automatski pri pokretanju i svakih 6 sati, a administrator ga može istrenirati i ručno u desktop aplikaciji.
Testni gosti u seed podacima imaju dvije grupe ukusa (mirni kafići za rad i učenje naspram bašta i terasa), pa model
na njima ima šta naučiti: greška modela je oko 38 % manja od predviđanja prosječnom ocjenom.
Opis algoritma, podataka za učenje, evaluacije i objašnjenja: [recommender-dokumentacija.md](recommender-dokumentacija.md).

## Lokalno pokretanje API-ja bez Dockera (opcionalno)

U `.env` promijenite `DB_SERVER=localhost,1433`, `RABBITMQ_HOST=localhost` i `SMTP_HOST=localhost`
(SQL Server, RabbitMQ i MailHog mogu ostati u Dockeru: `docker compose up sqlserver rabbitmq mailhog`),
pa pokrenite `eKafic.API` i `eKafic.Worker` iz Visual Studija.

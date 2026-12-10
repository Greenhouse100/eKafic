# Sistem preporuke – eKafić

Preporuke kafića daje model mašinskog učenja **Matrix Factorization (faktorizacija matrice)**, algoritam
**kolaborativnog filtriranja**. Model uči iz ponašanja svih korisnika: kafić se korisniku preporučuje zato što ga
visoko ocjenjuju gosti sličnog ukusa, a ne na osnovu ručno zadanih pravila ili sortiranja.

Implementacija: `eKafic.Services/Recommender` (`MatrixFactorizationModel`, `InterakcijeBuilder`, `RecommenderService`,
`PreporukaModelService`).

## 1. Algoritam

Ponašanje korisnika se predstavlja matricom ocjena **R** (korisnici × kafići), u kojoj je poznat samo mali dio polja
(kafići s kojima je korisnik imao interakciju). Model tu matricu aproksimira proizvodom dvije manje matrice
latentnih (skrivenih) faktora:

```
r̂(u, k) = μ + p_u · q_k
```

- `μ` – prosječna ocjena svih interakcija,
- `p_u` – vektor od 4 faktora korisnika u (njegov „ukus“),
- `q_k` – vektor od 4 faktora kafića k (osobine kafića koje model sam otkrije iz ponašanja gostiju).

Model uči **odstupanja od prosjeka** (centrirane ocjene `r − μ`): faktori opisuju samo koliko neki gost određeni
kafić voli više ili manje od prosjeka, pa za par o kojem model nema dovoljno informacija predviđanje ostaje blizu
prosjeka. Prosjek `μ` se čuva uz model i dodaje svakom predviđanju.

Faktori se uče **stohastičkim gradijentnim spustom** tako da se minimizira greška na poznatim ocjenama uz
L2 regularizaciju (sprječava prenaučenost):

```
min  Σ (r(u,k) − μ − p_u · q_k)²  +  λ · (‖p_u‖² + ‖q_k‖²)      (zbir ide preko poznatih ocjena)
```

Korišten je `MatrixFactorizationTrainer` iz biblioteke ML.NET (implementacija LIBMF). Hiperparametri su izabrani
pretragom kombinacija (k ∈ {2, 4, 8}, stopa učenja ∈ {0,01; 0,05; 0,1}, iteracije ∈ {20, 50, 100, 200},
λ ∈ {0,01; 0,05; 0,1; 0,3; 0,5}) po najmanjem prosječnom RMSE na testnom skupu, za 8 različitih slučajnih
podjela podataka na trening i test:

| Parametar | Vrijednost |
|---|---|
| Broj latentnih faktora (k) | 4 |
| Broj iteracija | 100 |
| Stopa učenja | 0,1 |
| Regularizacija (λ) | 0,3 |

Pretraga je ponovljena na dva različita punjenja testne baze i oba puta je izabrana kombinacija praktično najbolja
(prosječni RMSE 0,675 naspram najboljih 0,674, odnosno 0,665 naspram 0,664). Kombinacije sa k = 2 i k = 8 uz
λ = 0,3 daju istu grešku, a k = 4 je izabran jer ostavlja prostor za više obrazaca ukusa kada broj korisnika i
kafića poraste. Slabija regularizacija (λ ≤ 0,1) daje veću grešku (npr. 0,747 za λ = 0,1) jer se model na malom
broju ocjena prenauči.

## 2. Podaci za učenje: ocjena korisnik–kafić

Za svaki par korisnik–kafić s kojim postoji interakcija računa se jedna ocjena 1–5 (`InterakcijeBuilder`).
Svi podaci se stvarno upisuju tokom korištenja aplikacije.

| Situacija | Ocjena |
|---|---|
| Korisnik je ostavio recenziju (eksplicitna ocjena) | 0,6 · ukupna + 0,2 · usluga + 0,2 · atmosfera (prosjek njegovih recenzija za kafić), +0,5 ako je kafić u omiljenima |
| Bez recenzije (implicitna ocjena) | 3 + 0,5 za prvu posjetu + 0,25 za svaku sljedeću posjetu (najviše +0,5) + 1,5 ako je kafić u omiljenima + 0,25 po pregledu detalja kafića (najviše +0,5) |

Skala implicitne ocjene je postavljena u odnosu na prosječnu ocjenu (oko 3,5–4): sam pregled je blizu neutralnog
(3,25–3,5), posjeta je umjeren pozitivan signal (3,5–4), a omiljeni kafić jak pozitivan signal (najmanje 4,5). To je
važno jer model uči odstupanja od prosjeka: ocjena ispod prosjeka znači „sviđa mu se manje od drugih kafića“. Npr. novi
korisnik kojem su omiljeni „Book & Coffee“ i „Kafić Sarajevo Centar“ nakon sljedećeg treniranja dobija preporuke
„Zenit Lounge“ i „Urban Corner“ (isti tip kafića).

- **Posjeta** je potvrđena ili završena rezervacija; otkazane i odbijene rezervacije se ne računaju.
- **Pregled** se bilježi pri otvaranju detalja kafića (samo za goste, najviše jednom u 30 minuta).
- Ocjena se ograničava na raspon 1–5.

## 3. Treniranje, evaluacija i upravljanje modelom

1. Interakcije se dijele na **80 % za treniranje i 20 % za test**. Model se trenira na prvom dijelu, a na testnom
   dijelu (ocjene koje model nije vidio) računaju se **RMSE** i **MAE**. Radi poređenja računa se i RMSE
   osnovnog predviđanja koje svakom paru dodjeljuje prosječnu ocjenu – model je koristan samo ako je tačniji od toga.
2. Zatim se **konačni model trenira na svim interakcijama** i postaje aktivan.
3. Model se trenira **automatski** pri pokretanju sistema (ako modela još nema) i ponovo kada je stariji od
   **6 sati**, tako da novi korisnici i nove ocjene ulaze u model. Administrator može pokrenuti treniranje i
   **ručno** u desktop aplikaciji (sekcija *Sistem preporuke*).
4. Svako treniranje se bilježi u historiju: datum, ko je pokrenuo treniranje (administrator ili sistem), broj
   interakcija, korisnika i kafića, hiperparametri, RMSE, MAE, RMSE prosjeka i trajanje. Čuva se samo posljednji
   (aktivni) istrenirani model; ranija treniranja ostaju u historiji sa metrikama.
5. Za treniranje je potrebno najmanje 10 interakcija od barem dva korisnika i za barem dva kafića.

**Rezultat na testnim podacima.** Testni gosti u seed podacima imaju dvije grupe ukusa: jedni uglavnom
rezervišu i bolje ocjenjuju mirne kafiće za rad i učenje, drugi bašte i terase (ali svako povremeno posjeti i
kafić druge grupe). Model to nigdje ne dobija kao podatak, nego obrazac otkriva sam iz interakcija:

| Mjera | Punjenje 1 (80 interakcija) | Punjenje 2 (89 interakcija) |
|---|---|---|
| RMSE modela na testnom skupu | 0,50 | 0,63 |
| MAE modela | 0,36 | 0,46 |
| RMSE predviđanja prosječnom ocjenom | 0,81 | 1,03 |
| Poboljšanje u odnosu na prosjek | 38 % | 39 % |

Datumi testnih rezervacija računaju se od trenutka punjenja baze (radno vrijeme zavisi od dana u sedmici), pa se
podaci i apsolutne vrijednosti razlikuju od jednog punjenja do drugog; trenutne vrijednosti prikazuje desktop
aplikacija. Greška modela je u svim provjerama bila oko 38–39 % manja od greške predviđanja prosjekom, a i u
prosjeku za 8 različitih podjela na trening i test (RMSE 0,675 naspram 0,899, odnosno 0,665 naspram 0,972). Kosinusna sličnost naučenih vektora kafića
jasno razdvaja dvije grupe (npr. „Kafić Sarajevo Centar“ – „Book & Coffee“ 1,00, a „Kafić Sarajevo Centar“ –
„Bašta Neretva“ −1,00), pa korisnik `mobile` (grupa mirnih kafića) na vrhu preporuka dobija mirne kafiće u kojima
još nema rezervaciju.

## 4. Kako nastaje preporuka

1. Kandidati su svi aktivni kafići, osim kafića u kojima korisnik već ima predstojeću rezervaciju.
2. Model za svakog kandidata predviđa ocjenu `r̂(u, k)` (ograničenu na 1–5).
3. Kafići s kojima je korisnik već imao interakciju (posjeta, ocjena, omiljeni ili pregled) rangiraju se za
   0,3 zvjezdice niže, kako bi preporuke otkrivale i nova mjesta. Umanjenje je fiksno, a ne procentualno: novi kafić
   dobija prednost samo kada je predviđen približno jednako dobro kao poznati, a ne kada je osrednji.
4. Korisniku se prikazuje 10 kafića s najvećim rangom (traženi broj se ograničava na 1–20).

## 5. Objašnjenje preporuke

Sličnost dva kafića je **kosinusna sličnost njihovih naučenih vektora faktora** `q_k` – kafići su slični ako ih
gosti ocjenjuju na sličan način.

| Uslov | Objašnjenje (primjer) |
|---|---|
| Među kafićima kojima je korisnik dao ocjenu ≥ 4 postoji kafić sa sličnošću ≥ 0,5 | „Gosti sa sličnim ukusom kao tvoj, kojima se sviđa „Book & Coffee“, visoko ocjenjuju i ovaj kafić. Predviđena ocjena za tebe: 4,4★“ |
| Korisnik je već imao interakciju s kafićem | „Ovaj kafić već poznaješ (posjeta, ocjena, omiljeni ili pregled); model predviđa da bi mu dao ocjenu 4,1★.“ |
| Ostalo | „Model predviđa da bi ovom kafiću dao ocjenu 4,2★, na osnovu tvojih rezervacija, ocjena, omiljenih i pregledanih kafića.“ |

## 6. Slični kafići

Na detaljima kafića prikazuje se do 5 kafića sa najvećom kosinusnom sličnošću vektora faktora, uz objašnjenje
„Gosti kojima se sviđa „X“ slično ocjenjuju i ovaj kafić (sličnost 0,87).“

## 7. Novi korisnik (hladni start)

Korisnik koji još nije bio u podacima za posljednje treniranje nema naučen vektor faktora, pa mu model ne može
predvidjeti ocjene. Do prve rezervacije, ocjene, omiljenog ili pregledanog kafića i sljedećeg treniranja prikazuju
mu se najbolje ocijenjeni kafići (bayesovski izglađen prosjek ocjena), uz objašnjenje da još nema dovoljno
njegovih podataka. Ovo je privremena zamjena, a ne dio ML modela.

## 8. Lista „Popularno“

Tab „Popularno“ je obična lista kafića sortirana po broju rezervacija u posljednjih 7 dana i nije dio sistema
preporuke.

## 9. Korištenje prikupljenih podataka

Svi prikupljeni signali ulaze u ocjenu korisnik–kafić iz koje model uči: rezervacije (posjete), recenzije
(ukupna ocjena, ocjena usluge i ocjena atmosfere), omiljeni kafići i pregledi detalja kafića. Težine i
hiperparametri su konstante u klasama `InterakcijeBuilder`, `MatrixFactorizationModel` i `RecommenderService`,
pa implementacija i ova dokumentacija koriste iste vrijednosti.

import '../api/api_client.dart';

double _toDouble(dynamic v) => v == null ? 0 : (v as num).toDouble();

class PagedResult<T> {
  PagedResult({required this.items, required this.totalCount, required this.page, required this.pageSize});

  final List<T> items;
  final int totalCount;
  final int page;
  final int pageSize;

  int get totalPages => totalCount == 0 ? 1 : ((totalCount + pageSize - 1) ~/ pageSize);

  factory PagedResult.fromJson(Map<String, dynamic> json, T Function(Map<String, dynamic>) fromJson) => PagedResult(
        items: (json['items'] as List).map((e) => fromJson(e as Map<String, dynamic>)).toList(),
        totalCount: json['totalCount'] as int,
        page: json['page'] as int,
        pageSize: json['pageSize'] as int,
      );
}

// ---------------- Enumi (vrijednosti odgovaraju backend enumima) ----------------

enum StatusRezervacije {
  naCekanju(1, 'Na čekanju'),
  potvrdjena(2, 'Potvrđena'),
  odbijena(3, 'Odbijena'),
  otkazana(4, 'Otkazana'),
  zavrsena(5, 'Završena');

  const StatusRezervacije(this.value, this.naziv);
  final int value;
  final String naziv;

  static StatusRezervacije fromValue(int v) => values.firstWhere((e) => e.value == v);
}

enum AkcijaRezervacije {
  potvrdi(1),
  odbij(2),
  otkazi(3),
  zavrsi(4);

  const AkcijaRezervacije(this.value);
  final int value;

  static AkcijaRezervacije fromValue(int v) => values.firstWhere((e) => e.value == v);
}

enum StatusStola {
  slobodan(1),
  zauzet(2),
  premaloMjesta(3),
  neaktivan(4);

  const StatusStola(this.value);
  final int value;

  static StatusStola fromValue(int v) => values.firstWhere((e) => e.value == v);
}

// ---------------- Korisnici ----------------

/// Nazivi uloga (isti kao u seed podacima i [Authorize(Roles = ...)] atributima na API-ju).
class Uloge {
  Uloge._();

  static const admin = 'Admin';
  static const korisnik = 'Korisnik';
  static const radnik = 'Radnik';

  /// Naziv uloge za prikaz korisniku.
  static String naziv(String uloga) => switch (uloga) {
        admin => 'Administrator',
        radnik => 'Radnik',
        _ => 'Korisnik',
      };
}

/// Ko je izvršio promjenu statusa rezervacije (vrijednosti koje vraća API u historiji).
class IzvrsilacPromjene {
  IzvrsilacPromjene._();

  static const administrator = 'Administrator';
  static const sistem = 'Sistem';
}

class Korisnik {
  Korisnik({
    required this.id,
    required this.ime,
    required this.prezime,
    required this.email,
    required this.korisnickoIme,
    this.telefon,
    this.gradId,
    this.gradNaziv,
    required this.aktivan,
    required this.datumRegistracije,
    required this.uloge,
    required this.imaSliku,
    required this.brojRezervacija,
    this.kaficId,
    this.kaficNaziv,
  });

  final int id;
  final String ime;
  final String prezime;
  final String email;
  final String korisnickoIme;
  final String? telefon;
  final int? gradId;
  final String? gradNaziv;
  final bool aktivan;
  final DateTime datumRegistracije;
  final List<String> uloge;
  final bool imaSliku;
  final int brojRezervacija;

  /// Kafić u kojem korisnik radi (samo za ulogu Radnik).
  final int? kaficId;
  final String? kaficNaziv;

  String get imePrezime => '$ime $prezime';
  bool get isAdmin => uloge.contains(Uloge.admin);
  bool get isRadnik => uloge.contains(Uloge.radnik);

  /// Glavna uloga korisnika (korisnik ima jednu ulogu).
  String get uloga => uloge.isEmpty ? Uloge.korisnik : uloge.first;

  factory Korisnik.fromJson(Map<String, dynamic> j) => Korisnik(
        id: j['id'],
        ime: j['ime'],
        prezime: j['prezime'],
        email: j['email'],
        korisnickoIme: j['korisnickoIme'],
        telefon: j['telefon'],
        gradId: j['gradId'],
        gradNaziv: j['gradNaziv'],
        aktivan: j['aktivan'],
        datumRegistracije: parseApiDate(j['datumRegistracije']),
        uloge: (j['uloge'] as List).cast<String>(),
        imaSliku: j['imaSliku'],
        brojRezervacija: j['brojRezervacija'] ?? 0,
        kaficId: j['kaficId'],
        kaficNaziv: j['kaficNaziv'],
      );
}

class LoginResponse {
  LoginResponse({required this.token, required this.korisnik});

  final String token;
  final Korisnik korisnik;

  factory LoginResponse.fromJson(Map<String, dynamic> j) =>
      LoginResponse(token: j['token'], korisnik: Korisnik.fromJson(j['korisnik']));
}

// ---------------- Referentni podaci ----------------

class Lookup {
  Lookup({required this.id, required this.naziv});

  final int id;
  final String naziv;

  factory Lookup.fromJson(Map<String, dynamic> j) => Lookup(id: j['id'], naziv: j['naziv']);

  @override
  bool operator ==(Object other) => other is Lookup && other.id == id;

  @override
  int get hashCode => id.hashCode;
}

class ReferentniPodatak extends Lookup {
  ReferentniPodatak({required super.id, required super.naziv, required this.brojKoristenja});

  final int brojKoristenja;

  factory ReferentniPodatak.fromJson(Map<String, dynamic> j) =>
      ReferentniPodatak(id: j['id'], naziv: j['naziv'], brojKoristenja: j['brojKoristenja'] ?? 0);
}

class Grad extends ReferentniPodatak {
  Grad({required super.id, required super.naziv, required super.brojKoristenja, required this.drzavaId, required this.drzavaNaziv});

  final int drzavaId;
  final String drzavaNaziv;

  factory Grad.fromJson(Map<String, dynamic> j) => Grad(
        id: j['id'],
        naziv: j['naziv'],
        brojKoristenja: j['brojKoristenja'] ?? 0,
        drzavaId: j['drzavaId'],
        drzavaNaziv: j['drzavaNaziv'],
      );
}

// ---------------- Kafići ----------------

class RadnoVrijeme {
  RadnoVrijeme({required this.danUSedmici, required this.otvaraMinuta, required this.zatvaraMinuta, required this.zatvoreno});

  final int danUSedmici;
  int otvaraMinuta;
  int zatvaraMinuta;
  bool zatvoreno;

  factory RadnoVrijeme.fromJson(Map<String, dynamic> j) => RadnoVrijeme(
        danUSedmici: j['danUSedmici'],
        otvaraMinuta: j['otvaraMinuta'],
        zatvaraMinuta: j['zatvaraMinuta'],
        zatvoreno: j['zatvoreno'],
      );

  Map<String, dynamic> toJson() => {
        'danUSedmici': danUSedmici,
        'otvaraMinuta': otvaraMinuta,
        'zatvaraMinuta': zatvaraMinuta,
        'zatvoreno': zatvoreno,
      };
}

class KaficListItem {
  KaficListItem({
    required this.id,
    required this.naziv,
    required this.adresa,
    required this.gradId,
    required this.gradNaziv,
    required this.prosjecnaOcjena,
    required this.brojRecenzija,
    required this.brojStolova,
    required this.slobodnihStolovaSada,
    required this.aktivan,
    required this.imaSliku,
    required this.jeOmiljeni,
    required this.brojRezervacija,
    required this.brojRadnika,
  });

  final int id;
  final String naziv;
  final String adresa;
  final int gradId;
  final String gradNaziv;
  final double prosjecnaOcjena;
  final int brojRecenzija;
  final int brojStolova;
  final int slobodnihStolovaSada;
  final bool aktivan;
  final bool imaSliku;
  bool jeOmiljeni;
  final int brojRezervacija;

  /// Broj radnika dodijeljenih kafiću (kafić s radnicima se ne može obrisati).
  final int brojRadnika;

  factory KaficListItem.fromJson(Map<String, dynamic> j) => KaficListItem(
        id: j['id'],
        naziv: j['naziv'],
        adresa: j['adresa'],
        gradId: j['gradId'],
        gradNaziv: j['gradNaziv'],
        prosjecnaOcjena: _toDouble(j['prosjecnaOcjena']),
        brojRecenzija: j['brojRecenzija'],
        brojStolova: j['brojStolova'],
        slobodnihStolovaSada: j['slobodnihStolovaSada'],
        aktivan: j['aktivan'],
        imaSliku: j['imaSliku'],
        jeOmiljeni: j['jeOmiljeni'] ?? false,
        brojRezervacija: j['brojRezervacija'] ?? 0,
        brojRadnika: j['brojRadnika'] ?? 0,
      );
}

class KaficDetail extends KaficListItem {
  KaficDetail({
    required super.id,
    required super.naziv,
    required super.adresa,
    required super.gradId,
    required super.gradNaziv,
    required super.prosjecnaOcjena,
    required super.brojRecenzija,
    required super.brojStolova,
    required super.slobodnihStolovaSada,
    required super.aktivan,
    required super.imaSliku,
    required super.jeOmiljeni,
    required super.brojRezervacija,
    required super.brojRadnika,
    this.opis,
    required this.telefon,
    this.email,
    required this.latitude,
    required this.longitude,
    required this.radnoVrijeme,
    required this.pogodnosti,
    required this.zone,
    required this.galerijaIds,
  });

  final String? opis;
  final String telefon;
  final String? email;
  final double latitude;
  final double longitude;
  final List<RadnoVrijeme> radnoVrijeme;
  final List<Lookup> pogodnosti;
  final List<Lookup> zone;
  final List<int> galerijaIds;

  factory KaficDetail.fromJson(Map<String, dynamic> j) {
    final b = KaficListItem.fromJson(j);
    return KaficDetail(
      id: b.id,
      naziv: b.naziv,
      adresa: b.adresa,
      gradId: b.gradId,
      gradNaziv: b.gradNaziv,
      prosjecnaOcjena: b.prosjecnaOcjena,
      brojRecenzija: b.brojRecenzija,
      brojStolova: b.brojStolova,
      slobodnihStolovaSada: b.slobodnihStolovaSada,
      aktivan: b.aktivan,
      imaSliku: b.imaSliku,
      jeOmiljeni: b.jeOmiljeni,
      brojRezervacija: b.brojRezervacija,
      brojRadnika: b.brojRadnika,
      opis: j['opis'],
      telefon: j['telefon'],
      email: j['email'],
      latitude: _toDouble(j['latitude']),
      longitude: _toDouble(j['longitude']),
      radnoVrijeme: (j['radnoVrijeme'] as List).map((e) => RadnoVrijeme.fromJson(e)).toList(),
      pogodnosti: (j['pogodnosti'] as List).map((e) => Lookup.fromJson(e)).toList(),
      zone: (j['zone'] as List).map((e) => Lookup.fromJson(e)).toList(),
      galerijaIds: (j['galerijaIds'] as List).cast<int>(),
    );
  }

  /// Radno vrijeme za dati datum ili null ako je kafić tog dana zatvoren.
  RadnoVrijeme? radnoVrijemeZa(DateTime datum) {
    final rv = radnoVrijeme.where((r) => r.danUSedmici == datum.weekday).firstOrNull;
    return rv == null || rv.zatvoreno ? null : rv;
  }
}

// ---------------- Stolovi ----------------

class Sto {
  Sto({
    required this.id,
    required this.kaficId,
    required this.zonaId,
    required this.zonaNaziv,
    required this.oblikStolaId,
    required this.oblikNaziv,
    required this.oznaka,
    required this.brojMjesta,
    required this.pozicijaX,
    required this.pozicijaY,
    required this.aktivan,
    required this.brojBuducihRezervacija,
    this.brojRezervacija = 0,
    this.trenutnoZauzet = false,
    this.zauzetOd,
    this.status,
  });

  final int id;
  final int kaficId;
  int zonaId;
  final String zonaNaziv;
  int oblikStolaId;
  final String oblikNaziv;
  String oznaka;
  int brojMjesta;
  double pozicijaX;
  double pozicijaY;
  bool aktivan;
  final int brojBuducihRezervacija;

  /// Ukupan broj rezervacija stola, uključujući historiju (sto sa rezervacijama se ne može obrisati).
  final int brojRezervacija;

  /// Radnik je označio da je sto trenutno zauzet (gosti bez rezervacije).
  final bool trenutnoZauzet;
  final DateTime? zauzetOd;
  final StatusStola? status;

  bool get okrugli => oblikNaziv.toLowerCase().startsWith('okrug');

  factory Sto.fromJson(Map<String, dynamic> j) => Sto(
        id: j['id'],
        kaficId: j['kaficId'],
        zonaId: j['zonaId'],
        zonaNaziv: j['zonaNaziv'],
        oblikStolaId: j['oblikStolaId'],
        oblikNaziv: j['oblikNaziv'],
        oznaka: j['oznaka'],
        brojMjesta: j['brojMjesta'],
        pozicijaX: _toDouble(j['pozicijaX']),
        pozicijaY: _toDouble(j['pozicijaY']),
        aktivan: j['aktivan'],
        brojBuducihRezervacija: j['brojBuducihRezervacija'] ?? 0,
        brojRezervacija: j['brojRezervacija'] ?? 0,
        trenutnoZauzet: j['trenutnoZauzet'] ?? false,
        zauzetOd: j['zauzetOd'] == null ? null : parseApiDate(j['zauzetOd']),
        status: j['status'] == null ? null : StatusStola.fromValue(j['status']),
      );

  Map<String, dynamic> toUpsertJson() => {
        'kaficId': kaficId,
        'zonaId': zonaId,
        'oblikStolaId': oblikStolaId,
        'oznaka': oznaka,
        'brojMjesta': brojMjesta,
        'pozicijaX': pozicijaX,
        'pozicijaY': pozicijaY,
        'aktivan': aktivan,
      };
}

// ---------------- Rezervacije ----------------

class Rezervacija {
  Rezervacija({
    required this.id,
    required this.sifra,
    required this.korisnikId,
    required this.korisnikImePrezime,
    required this.korisnikEmail,
    required this.kaficId,
    required this.kaficNaziv,
    required this.kaficImaSliku,
    required this.stoId,
    required this.stoOznaka,
    required this.zonaNaziv,
    required this.brojMjestaStola,
    required this.pocetak,
    required this.kraj,
    required this.brojOsoba,
    this.napomena,
    required this.status,
    required this.datumKreiranja,
    this.razlogOdbijanja,
    this.razlogOtkazivanja,
    required this.imaRecenziju,
  });

  final int id;
  final String sifra;
  final int korisnikId;
  final String korisnikImePrezime;
  final String korisnikEmail;
  final int kaficId;
  final String kaficNaziv;
  final bool kaficImaSliku;
  final int stoId;
  final String stoOznaka;
  final String zonaNaziv;
  final int brojMjestaStola;
  final DateTime pocetak;
  final DateTime kraj;
  final int brojOsoba;
  final String? napomena;
  final StatusRezervacije status;
  final DateTime datumKreiranja;
  final String? razlogOdbijanja;
  final String? razlogOtkazivanja;
  final bool imaRecenziju;

  factory Rezervacija.fromJson(Map<String, dynamic> j) => Rezervacija(
        id: j['id'],
        sifra: j['sifra'],
        korisnikId: j['korisnikId'],
        korisnikImePrezime: j['korisnikImePrezime'],
        korisnikEmail: j['korisnikEmail'],
        kaficId: j['kaficId'],
        kaficNaziv: j['kaficNaziv'],
        kaficImaSliku: j['kaficImaSliku'] ?? false,
        stoId: j['stoId'],
        stoOznaka: j['stoOznaka'],
        zonaNaziv: j['zonaNaziv'],
        brojMjestaStola: j['brojMjestaStola'],
        pocetak: parseApiDate(j['pocetak']),
        kraj: parseApiDate(j['kraj']),
        brojOsoba: j['brojOsoba'],
        napomena: j['napomena'],
        status: StatusRezervacije.fromValue(j['status']),
        datumKreiranja: parseApiDate(j['datumKreiranja']),
        razlogOdbijanja: j['razlogOdbijanja'],
        razlogOtkazivanja: j['razlogOtkazivanja'],
        imaRecenziju: j['imaRecenziju'] ?? false,
      );
}

/// Stranica rezervacija za administratora, uz ukupan broj gostiju svih rezervacija koje odgovaraju filteru.
class RezervacijeStranica extends PagedResult<Rezervacija> {
  RezervacijeStranica({
    required super.items,
    required super.totalCount,
    required super.page,
    required super.pageSize,
    required this.ukupnoGostiju,
  });

  final int ukupnoGostiju;

  factory RezervacijeStranica.fromJson(Map<String, dynamic> j) {
    final p = PagedResult.fromJson(j, Rezervacija.fromJson);
    return RezervacijeStranica(
        items: p.items, totalCount: p.totalCount, page: p.page, pageSize: p.pageSize, ukupnoGostiju: j['ukupnoGostiju'] ?? 0);
  }
}

class RezervacijaHistorija {
  RezervacijaHistorija({
    this.stariStatus,
    required this.noviStatus,
    required this.datum,
    required this.izvrsioImePrezime,
    required this.izvrsioUloga,
    this.napomena,
  });

  final StatusRezervacije? stariStatus;
  final StatusRezervacije noviStatus;
  final DateTime datum;
  final String izvrsioImePrezime;
  final String izvrsioUloga;
  final String? napomena;

  factory RezervacijaHistorija.fromJson(Map<String, dynamic> j) => RezervacijaHistorija(
        stariStatus: j['stariStatus'] == null ? null : StatusRezervacije.fromValue(j['stariStatus']),
        noviStatus: StatusRezervacije.fromValue(j['noviStatus']),
        datum: parseApiDate(j['datum']),
        izvrsioImePrezime: j['izvrsioImePrezime'],
        izvrsioUloga: j['izvrsioUloga'],
        napomena: j['napomena'],
      );
}

class AkcijaInfo {
  AkcijaInfo({required this.akcija, required this.dozvoljena, this.razlog});

  final AkcijaRezervacije akcija;
  final bool dozvoljena;
  final String? razlog;

  factory AkcijaInfo.fromJson(Map<String, dynamic> j) =>
      AkcijaInfo(akcija: AkcijaRezervacije.fromValue(j['akcija']), dozvoljena: j['dozvoljena'], razlog: j['razlog']);
}

class RezervacijaDetail {
  RezervacijaDetail({required this.rezervacija, required this.historija, required this.akcije});

  final Rezervacija rezervacija;
  final List<RezervacijaHistorija> historija;
  final List<AkcijaInfo> akcije;

  AkcijaInfo akcija(AkcijaRezervacije a) => akcije.firstWhere((x) => x.akcija == a);

  factory RezervacijaDetail.fromJson(Map<String, dynamic> j) => RezervacijaDetail(
        rezervacija: Rezervacija.fromJson(j),
        historija: (j['historija'] as List).map((e) => RezervacijaHistorija.fromJson(e)).toList(),
        akcije: (j['akcije'] as List).map((e) => AkcijaInfo.fromJson(e)).toList(),
      );
}

// ---------------- Recenzije, notifikacije, preporuke ----------------

class Recenzija {
  Recenzija({
    required this.id,
    required this.kaficId,
    required this.kaficNaziv,
    required this.autor,
    required this.ocjena,
    required this.ocjenaUsluga,
    required this.ocjenaAtmosfera,
    this.komentar,
    required this.datum,
  });

  final int id;
  final int kaficId;
  final String kaficNaziv;
  final String autor;
  final int ocjena;
  final int ocjenaUsluga;
  final int ocjenaAtmosfera;
  final String? komentar;
  final DateTime datum;

  factory Recenzija.fromJson(Map<String, dynamic> j) => Recenzija(
        id: j['id'],
        kaficId: j['kaficId'],
        kaficNaziv: j['kaficNaziv'],
        autor: j['autor'],
        ocjena: j['ocjena'],
        ocjenaUsluga: j['ocjenaUsluga'],
        ocjenaAtmosfera: j['ocjenaAtmosfera'],
        komentar: j['komentar'],
        datum: parseApiDate(j['datum']),
      );
}

class Notifikacija {
  Notifikacija({
    required this.id,
    required this.naslov,
    required this.tekst,
    required this.datum,
    required this.procitana,
    this.rezervacijaId,
  });

  final int id;
  final String naslov;
  final String tekst;
  final DateTime datum;
  bool procitana;
  final int? rezervacijaId;

  factory Notifikacija.fromJson(Map<String, dynamic> j) => Notifikacija(
        id: j['id'],
        naslov: j['naslov'],
        tekst: j['tekst'],
        datum: parseApiDate(j['datum']),
        procitana: j['procitana'],
        rezervacijaId: j['rezervacijaId'],
      );
}

/// Jedno treniranje modela preporuke (Matrix Factorization) sa metrikama evaluacije.
class PreporukaModel {
  PreporukaModel.fromJson(Map<String, dynamic> j)
      : id = j['id'],
        datumTreniranja = parseApiDate(j['datumTreniranja']),
        brojKorisnika = j['brojKorisnika'],
        brojKafica = j['brojKafica'],
        brojInterakcija = j['brojInterakcija'],
        brojFaktora = j['brojFaktora'],
        brojIteracija = j['brojIteracija'],
        rmse = _toDouble(j['rmse']),
        mae = _toDouble(j['mae']),
        rmseProsjek = _toDouble(j['rmseProsjek']),
        trajanjeMs = j['trajanjeMs'],
        aktivan = j['aktivan'],
        pokrenuo = j['pokrenuo'];

  final int id;
  final DateTime datumTreniranja;
  final int brojKorisnika;
  final int brojKafica;
  final int brojInterakcija;
  final int brojFaktora;
  final int brojIteracija;

  /// Prosječna greška predviđene ocjene na testnim interakcijama (manje je bolje).
  final double rmse;
  final double mae;

  /// Greška kada bi se za svaku ocjenu predvidio prosjek (osnova za poređenje sa modelom).
  final double rmseProsjek;
  final int trajanjeMs;
  final bool aktivan;
  final String pokrenuo;

  /// Za koliko posto je model tačniji od predviđanja prosjekom.
  double get poboljsanjeProcenat => rmseProsjek == 0 ? 0 : 100 * (rmseProsjek - rmse) / rmseProsjek;
}

class Preporuka {
  Preporuka({required this.kafic, required this.skor, required this.objasnjenje});

  final KaficListItem kafic;
  final double skor;
  final String objasnjenje;

  factory Preporuka.fromJson(Map<String, dynamic> j) =>
      Preporuka(kafic: KaficListItem.fromJson(j['kafic']), skor: _toDouble(j['skor']), objasnjenje: j['objasnjenje']);
}

// ---------------- Analiza gužve ----------------

class GuzvaSat {
  GuzvaSat.fromJson(Map<String, dynamic> j)
      : sat = j['sat'],
        procenat = j['procenat'];

  final int sat;
  final int procenat;
}

class GuzvaDan {
  GuzvaDan.fromJson(Map<String, dynamic> j)
      : danUSedmici = j['danUSedmici'],
        zatvoreno = j['zatvoreno'],
        sati = (j['sati'] as List).map((e) => GuzvaSat.fromJson(e)).toList();

  final int danUSedmici;
  final bool zatvoreno;
  final List<GuzvaSat> sati;
}

/// Kada je u kafiću obično najviše, a kada najmanje ljudi.
class KaficGuzva {
  KaficGuzva.fromJson(Map<String, dynamic> j)
      : brojSedmica = j['brojSedmica'],
        imaPodataka = j['imaPodataka'],
        najviseGuzve = j['najviseGuzve'],
        najmanjeGuzve = j['najmanjeGuzve'],
        dani = (j['dani'] as List).map((e) => GuzvaDan.fromJson(e)).toList();

  final int brojSedmica;
  final bool imaPodataka;
  final String najviseGuzve;
  final String najmanjeGuzve;
  final List<GuzvaDan> dani;
}

// ---------------- Izvještaji ----------------

class ZauzetostStavka {
  ZauzetostStavka.fromJson(Map<String, dynamic> j)
      : kaficNaziv = j['kaficNaziv'],
        gradNaziv = j['gradNaziv'],
        brojRezervacija = j['brojRezervacija'],
        brojGostiju = j['brojGostiju'] ?? 0,
        prosjecanBrojOsoba = _toDouble(j['prosjecanBrojOsoba']),
        rezervisanihSati = _toDouble(j['rezervisanihSati']),
        satiBezRezervacije = _toDouble(j['satiBezRezervacije']),
        kapacitetSati = _toDouble(j['kapacitetSati']),
        zauzetostProcenat = _toDouble(j['zauzetostProcenat']);

  final String kaficNaziv;
  final String gradNaziv;
  final int brojRezervacija;
  final int brojGostiju;
  final double prosjecanBrojOsoba;
  final double rezervisanihSati;

  /// Sati zauzetosti stolova za goste bez rezervacije (evidencija radnika).
  final double satiBezRezervacije;
  final double kapacitetSati;
  final double zauzetostProcenat;
}

class StatusiStavka {
  StatusiStavka.fromJson(Map<String, dynamic> j)
      : kaficNaziv = j['kaficNaziv'],
        naCekanju = j['naCekanju'],
        potvrdjene = j['potvrdjene'],
        odbijene = j['odbijene'],
        otkazane = j['otkazane'],
        zavrsene = j['zavrsene'],
        ukupno = j['ukupno'];

  final String kaficNaziv;
  final int naCekanju;
  final int potvrdjene;
  final int odbijene;
  final int otkazane;
  final int zavrsene;
  final int ukupno;
}

class OcjeneStavka {
  OcjeneStavka.fromJson(Map<String, dynamic> j)
      : kaficNaziv = j['kaficNaziv'],
        gradNaziv = j['gradNaziv'],
        prosjecnaOcjena = _toDouble(j['prosjecnaOcjena']),
        prosjecnaUsluga = _toDouble(j['prosjecnaUsluga']),
        prosjecnaAtmosfera = _toDouble(j['prosjecnaAtmosfera']),
        brojRecenzija = j['brojRecenzija'];

  final String kaficNaziv;
  final String gradNaziv;
  final double prosjecnaOcjena;
  final double prosjecnaUsluga;
  final double prosjecnaAtmosfera;
  final int brojRecenzija;
}

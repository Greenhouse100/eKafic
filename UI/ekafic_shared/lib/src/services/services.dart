import 'dart:convert';
import 'dart:typed_data';

import '../api/api_client.dart';
import '../models/models.dart';

ApiClient get _api => ApiClient.instance;

/// Najveća dozvoljena veličina slike (ista granica se provjerava i na serveru).
const int maxSlikaBytes = 2 * 1024 * 1024;

/// Najveća veličina stranice koju API dozvoljava (AppConstants.MaxPageSize na serveru).
const int maxPageSize = 100;

String encodeImage(Uint8List bytes) => base64Encode(bytes);

class AuthService {
  Future<LoginResponse> login(String korisnickoIme, String lozinka) async =>
      LoginResponse.fromJson(await _api.post('/auth/login', {'korisnickoIme': korisnickoIme, 'lozinka': lozinka}));

  Future<LoginResponse> register(Map<String, dynamic> data) async => LoginResponse.fromJson(await _api.post('/auth/register', data));

  Future<void> logout() => _api.post('/auth/logout');

  Future<String> forgotPassword(String email) async =>
      ((await _api.post('/auth/forgot-password', {'email': email})) as Map)['message'] as String;

  Future<String> resetPassword(Map<String, dynamic> data) async =>
      ((await _api.post('/auth/reset-password', data)) as Map)['message'] as String;
}

class ProfilService {
  Future<Korisnik> get() async => Korisnik.fromJson(await _api.get('/profil'));

  Future<Korisnik> update(Map<String, dynamic> data) async => Korisnik.fromJson(await _api.put('/profil', data));

  Future<void> updateSlika(Uint8List bytes) => _api.put('/profil/slika', {'slikaBase64': encodeImage(bytes)});
}

class KorisnikService {
  Future<PagedResult<Korisnik>> getPage({String? tekst, bool? aktivan, String? uloga, int page = 1, int pageSize = 20}) async =>
      PagedResult.fromJson(
          await _api.get('/korisnici', {'tekst': tekst, 'aktivan': aktivan, 'uloga': uloga, 'page': page, 'pageSize': pageSize}),
          Korisnik.fromJson);

  Future<Korisnik> update(int id, Map<String, dynamic> data) async => Korisnik.fromJson(await _api.put('/korisnici/$id', data));
}

/// CRUD za referentne podatke koji imaju samo naziv (država, zona, oblik stola, pogodnost, razlog otkazivanja).
class ReferentniService {
  const ReferentniService(this.ruta);

  final String ruta;

  static const drzave = ReferentniService('/drzave');
  static const zone = ReferentniService('/zone');
  static const obliciStola = ReferentniService('/oblici-stola');
  static const pogodnosti = ReferentniService('/pogodnosti');
  static const razloziOtkazivanja = ReferentniService('/razlozi-otkazivanja');

  /// [najnovijiPrvo] = true za administratorske liste (novododani zapis je na vrhu), inače abecedno.
  Future<PagedResult<ReferentniPodatak>> getPage({String? tekst, bool najnovijiPrvo = false, int page = 1, int pageSize = 20}) async =>
      PagedResult.fromJson(
          await _api.get(ruta, {'tekst': tekst, 'najnovijiPrvo': najnovijiPrvo, 'page': page, 'pageSize': pageSize}),
          ReferentniPodatak.fromJson);

  /// Svi zapisi (za padajuće liste).
  Future<List<ReferentniPodatak>> getAll() async => (await getPage(pageSize: maxPageSize)).items;

  Future<void> insert(String naziv) => _api.post(ruta, {'naziv': naziv});

  Future<void> update(int id, String naziv) => _api.put('$ruta/$id', {'naziv': naziv});

  Future<void> delete(int id) => _api.delete('$ruta/$id');
}

class GradService {
  Future<PagedResult<Grad>> getPage({String? tekst, int? drzavaId, bool najnovijiPrvo = false, int page = 1, int pageSize = 20}) async =>
      PagedResult.fromJson(
          await _api.get('/gradovi',
              {'tekst': tekst, 'drzavaId': drzavaId, 'najnovijiPrvo': najnovijiPrvo, 'page': page, 'pageSize': pageSize}),
          Grad.fromJson);

  Future<List<Grad>> getAll() async => (await getPage(pageSize: maxPageSize)).items;

  Future<void> insert(String naziv, int drzavaId) => _api.post('/gradovi', {'naziv': naziv, 'drzavaId': drzavaId});

  Future<void> update(int id, String naziv, int drzavaId) => _api.put('/gradovi/$id', {'naziv': naziv, 'drzavaId': drzavaId});

  Future<void> delete(int id) => _api.delete('/gradovi/$id');
}

class KaficService {
  Future<PagedResult<KaficListItem>> getPage(
          {String? tekst, int? gradId, int? pogodnostId, bool? aktivan, bool najnovijiPrvo = false, int page = 1, int pageSize = 20}) async =>
      PagedResult.fromJson(
          await _api.get('/kafici', {
            'tekst': tekst,
            'gradId': gradId,
            'pogodnostId': pogodnostId,
            'aktivan': aktivan,
            'najnovijiPrvo': najnovijiPrvo,
            'page': page,
            'pageSize': pageSize,
          }),
          KaficListItem.fromJson);

  Future<List<KaficListItem>> getAll() async => (await getPage(pageSize: maxPageSize)).items;

  Future<KaficDetail> getById(int id) async => KaficDetail.fromJson(await _api.get('/kafici/$id'));

  Future<KaficDetail> insert(Map<String, dynamic> data) async => KaficDetail.fromJson(await _api.post('/kafici', data));

  Future<KaficDetail> update(int id, Map<String, dynamic> data) async => KaficDetail.fromJson(await _api.put('/kafici/$id', data));

  Future<void> delete(int id) => _api.delete('/kafici/$id');

  Future<void> dodajGalerijaSliku(int id, Uint8List bytes) => _api.post('/kafici/$id/galerija', {'slikaBase64': encodeImage(bytes)});

  Future<void> obrisiGalerijaSliku(int id, int slikaId) => _api.delete('/kafici/$id/galerija/$slikaId');

  Future<bool> toggleOmiljeni(int id) async => ((await _api.post('/kafici/$id/omiljeni')) as Map)['jeOmiljeni'] as bool;

  Future<PagedResult<KaficListItem>> getOmiljeni({int page = 1}) async =>
      PagedResult.fromJson(await _api.get('/kafici/omiljeni', {'page': page, 'pageSize': 50}), KaficListItem.fromJson);

  /// Analiza gužve po danima i satima.
  Future<KaficGuzva> guzva(int id) async => KaficGuzva.fromJson(await _api.get('/kafici/$id/guzva'));

  String slikaUrl(int id, {int? version}) => _api.imageUrl('/kafici/$id/slika', version: version);

  String galerijaUrl(int id, int slikaId) => _api.imageUrl('/kafici/$id/galerija/$slikaId');
}

class StoService {
  Future<List<Sto>> getZaKafic(int kaficId) async =>
      PagedResult.fromJson(await _api.get('/stolovi', {'kaficId': kaficId, 'pageSize': maxPageSize}), Sto.fromJson).items;

  Future<List<Sto>> getDostupnost(int kaficId, DateTime pocetak, DateTime kraj, int brojOsoba) async => PagedResult.fromJson(
          await _api.get('/stolovi/dostupnost',
              {'kaficId': kaficId, 'pocetak': pocetak, 'kraj': kraj, 'brojOsoba': brojOsoba, 'pageSize': maxPageSize}),
          Sto.fromJson)
      .items;

  Future<Sto> insert(Map<String, dynamic> data) async => Sto.fromJson(await _api.post('/stolovi', data));

  Future<Sto> update(int id, Map<String, dynamic> data) async => Sto.fromJson(await _api.put('/stolovi/$id', data));

  Future<void> delete(int id) => _api.delete('/stolovi/$id');

  /// Radnik označava sto zauzetim (gosti bez rezervacije) ili slobodnim.
  Future<Sto> promijeniZauzetost(int id, bool zauzet) async =>
      Sto.fromJson(await _api.put('/stolovi/$id/zauzetost', {'zauzet': zauzet}));
}

class RezervacijaService {
  Future<RezervacijeStranica> getPage(
          {String? tekst, int? kaficId, StatusRezervacije? status, DateTime? datumOd, DateTime? datumDo, int page = 1, int pageSize = 20}) async =>
      RezervacijeStranica.fromJson(await _api.get('/rezervacije', {
            'tekst': tekst,
            'kaficId': kaficId,
            'status': status?.value,
            'datumOd': datumOd == null ? null : formatApiDan(datumOd),
            'datumDo': datumDo == null ? null : formatApiDan(datumDo),
            'page': page,
            'pageSize': pageSize,
          }));

  /// Broj zahtjeva koji čekaju potvrdu (za obavijest administratoru u desktop aplikaciji).
  Future<int> brojNaCekanju() async => (await getPage(status: StatusRezervacije.naCekanju, pageSize: 1)).totalCount;

  Future<PagedResult<Rezervacija>> getMoje({required bool predstojece, int page = 1, int pageSize = 20}) async => PagedResult.fromJson(
      await _api.get('/rezervacije/moje', {'predstojece': predstojece, 'page': page, 'pageSize': pageSize}), Rezervacija.fromJson);

  Future<RezervacijaDetail> getById(int id) async => RezervacijaDetail.fromJson(await _api.get('/rezervacije/$id'));

  Future<RezervacijaDetail> insert(Map<String, dynamic> data) async => RezervacijaDetail.fromJson(await _api.post('/rezervacije', data));

  Future<RezervacijaDetail> potvrdi(int id) async => RezervacijaDetail.fromJson(await _api.put('/rezervacije/$id/potvrdi'));

  Future<RezervacijaDetail> odbij(int id, String razlog) async =>
      RezervacijaDetail.fromJson(await _api.put('/rezervacije/$id/odbij', {'razlog': razlog}));

  Future<RezervacijaDetail> otkazi(int id, int razlogOtkazivanjaId, String? napomena) async => RezervacijaDetail.fromJson(
      await _api.put('/rezervacije/$id/otkazi', {'razlogOtkazivanjaId': razlogOtkazivanjaId, 'napomena': napomena}));

  Future<RezervacijaDetail> zavrsi(int id) async => RezervacijaDetail.fromJson(await _api.put('/rezervacije/$id/zavrsi'));
}

class RecenzijaService {
  Future<PagedResult<Recenzija>> getZaKafic(int kaficId, {int page = 1, int pageSize = 20}) async => PagedResult.fromJson(
      await _api.get('/recenzije', {'kaficId': kaficId, 'page': page, 'pageSize': pageSize}), Recenzija.fromJson);

  Future<Recenzija> insert(Map<String, dynamic> data) async => Recenzija.fromJson(await _api.post('/recenzije', data));
}

class NotifikacijaService {
  Future<PagedResult<Notifikacija>> getPage({int page = 1, int pageSize = 30}) async =>
      PagedResult.fromJson(await _api.get('/notifikacije', {'page': page, 'pageSize': pageSize}), Notifikacija.fromJson);

  Future<int> brojNeprocitanih() async => ((await _api.get('/notifikacije/broj-neprocitanih')) as Map)['broj'] as int;

  Future<void> oznaciProcitanu(int id) => _api.put('/notifikacije/$id/procitano');

  Future<void> oznaciSve() => _api.put('/notifikacije/procitaj-sve');
}

class PreporukaService {
  Future<List<Preporuka>> zaMene() async =>
      ((await _api.get('/preporuke/za-mene', {'broj': 10})) as List).map((e) => Preporuka.fromJson(e)).toList();

  Future<List<Preporuka>> popularno() async =>
      ((await _api.get('/preporuke/popularno', {'broj': 10})) as List).map((e) => Preporuka.fromJson(e)).toList();

  /// Kafići najsličniji odabranom prema naučenim faktorima modela preporuke.
  Future<List<Preporuka>> slicni(int kaficId) async =>
      ((await _api.get('/preporuke/slicni/$kaficId', {'broj': 5})) as List).map((e) => Preporuka.fromJson(e)).toList();

  /// Historija treniranja modela (najnoviji je na vrhu).
  Future<PagedResult<PreporukaModel>> modeli({int page = 1, int pageSize = 10}) async =>
      PagedResult.fromJson(await _api.get('/preporuke/modeli', {'page': page, 'pageSize': pageSize}), PreporukaModel.fromJson);

  Future<PreporukaModel> treniraj() async => PreporukaModel.fromJson(await _api.post('/preporuke/modeli/treniraj'));
}

class IzvjestajService {
  Map<String, dynamic> _q(DateTime od, DateTime doDatuma, int? gradId) =>
      {'datumOd': formatApiDan(od), 'datumDo': formatApiDan(doDatuma), 'gradId': gradId};

  Future<List<ZauzetostStavka>> zauzetost(DateTime od, DateTime doDatuma, int? gradId) async =>
      ((await _api.get('/izvjestaji/zauzetost', _q(od, doDatuma, gradId))) as List).map((e) => ZauzetostStavka.fromJson(e)).toList();

  Future<List<StatusiStavka>> statusi(DateTime od, DateTime doDatuma, int? gradId) async =>
      ((await _api.get('/izvjestaji/statusi', _q(od, doDatuma, gradId))) as List).map((e) => StatusiStavka.fromJson(e)).toList();

  Future<List<OcjeneStavka>> ocjene(DateTime od, DateTime doDatuma, int? gradId) async =>
      ((await _api.get('/izvjestaji/ocjene', _q(od, doDatuma, gradId))) as List).map((e) => OcjeneStavka.fromJson(e)).toList();
}

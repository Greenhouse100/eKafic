import 'package:flutter/foundation.dart';

import '../api/api_client.dart';
import '../models/models.dart';
import 'services.dart';

/// Stanje prijave korisnika (token se drži u memoriji ApiClient-a).
class AuthProvider extends ChangeNotifier {
  AuthProvider() {
    ApiClient.instance.onUnauthorized = _sesijaIstekla;
  }

  final AuthService _service = AuthService();
  Korisnik? _korisnik;
  bool _sesijaJeIstekla = false;

  Korisnik? get korisnik => _korisnik;
  bool get prijavljen => _korisnik != null;
  bool get isAdmin => _korisnik?.isAdmin ?? false;

  /// true ako je korisnik odjavljen zbog isteka sesije (prikazuje se poruka na ekranu za prijavu).
  bool get sesijaJeIstekla => _sesijaJeIstekla;

  /// Prijava; [samoOsoblje] ograničava pristup na administratore i radnike kafića (desktop aplikacija),
  /// a [samoMobilni] na goste i radnike kafića (mobilna aplikacija; radnik vidi samo zauzetost stolova).
  Future<void> login(String korisnickoIme, String lozinka, {bool samoOsoblje = false, bool samoMobilni = false}) async {
    final response = await _service.login(korisnickoIme, lozinka);
    final uloge = response.korisnik.uloge;

    if (samoOsoblje && !uloge.contains(Uloge.admin) && !uloge.contains(Uloge.radnik)) {
      throw ApiException('Desktop aplikacija je namijenjena administratorima i radnicima kafića.');
    }
    if (samoMobilni && !uloge.contains(Uloge.korisnik) && !uloge.contains(Uloge.radnik)) {
      throw ApiException('Mobilna aplikacija je namijenjena gostima i radnicima kafića. Administratori koriste desktop aplikaciju.');
    }

    _prijavi(response);
  }

  Future<void> register(Map<String, dynamic> data) async => _prijavi(await _service.register(data));

  Future<void> logout() async {
    try {
      await _service.logout();
    } catch (_) {
      // Lokalna odjava se izvršava i ako server nije dostupan.
    }
    _odjavi();
  }

  void azurirajKorisnika(Korisnik korisnik) {
    _korisnik = korisnik;
    notifyListeners();
  }

  void _prijavi(LoginResponse response) {
    ApiClient.instance.setToken(response.token);
    _korisnik = response.korisnik;
    _sesijaJeIstekla = false;
    notifyListeners();
  }

  void _sesijaIstekla() {
    if (_korisnik == null) return;
    _sesijaJeIstekla = true;
    _odjavi();
  }

  void _odjavi() {
    ApiClient.instance.setToken(null);
    _korisnik = null;
    notifyListeners();
  }
}

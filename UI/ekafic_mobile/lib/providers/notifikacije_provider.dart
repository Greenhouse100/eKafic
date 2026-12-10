import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/foundation.dart';

/// Automatsko osvježavanje obavijesti (polling svakih 15 sekundi dok je korisnik prijavljen).
/// Ekrani koji prikazuju obavijesti slušaju [verzija] i ponovo učitavaju listu kada se promijeni.
class NotifikacijeProvider extends ChangeNotifier {
  static const _interval = Duration(seconds: 15);

  final _service = NotifikacijaService();
  Timer? _timer;
  int _brojNeprocitanih = 0;
  int _verzija = 0;

  int get brojNeprocitanih => _brojNeprocitanih;
  int get verzija => _verzija;

  void pokreni() {
    _timer?.cancel();
    osvjezi();
    _timer = Timer.periodic(_interval, (_) => osvjezi());
  }

  void zaustavi() {
    _timer?.cancel();
    _timer = null;
    _brojNeprocitanih = 0;
  }

  Future<void> osvjezi() async {
    try {
      final broj = await _service.brojNeprocitanih();
      if (broj != _brojNeprocitanih) {
        _brojNeprocitanih = broj;
        _verzija++;
        notifyListeners();
      }
    } catch (_) {
      // Greška pri osvježavanju se ignoriše; pokušava se ponovo u sljedećem intervalu.
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}

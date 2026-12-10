import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/foundation.dart';

/// Obavijest administratoru o novim zahtjevima za rezervaciju: broj zahtjeva na čekanju se
/// automatski osvježava (polling svakih 30 sekundi). Lista rezervacija sluša [verzija] i
/// ponovo se učitava kada se broj promijeni, bez ručnog osvježavanja.
class ZahtjeviProvider extends ChangeNotifier {
  static const _interval = Duration(seconds: 30);

  final _service = RezervacijaService();
  Timer? _timer;
  int? _brojNaCekanju;
  int _verzija = 0;
  String? _greska;

  int get brojNaCekanju => _brojNaCekanju ?? 0;
  int get verzija => _verzija;

  /// Poruka ako osvježavanje nije uspjelo (npr. server nije dostupan); null kada je sve u redu.
  String? get greska => _greska;

  void pokreni() {
    _timer?.cancel();
    osvjezi();
    _timer = Timer.periodic(_interval, (_) => osvjezi());
  }

  void zaustavi() {
    _timer?.cancel();
    _timer = null;
    _brojNaCekanju = null;
    _greska = null;
  }

  Future<void> osvjezi() async {
    try {
      final broj = await _service.brojNaCekanju();
      final promjena = broj != _brojNaCekanju || _greska != null;
      _greska = null;
      if (promjena) {
        _brojNaCekanju = broj;
        _verzija++;
        notifyListeners();
      }
    } on ApiException catch (e) {
      if (_greska != e.message) {
        _greska = e.message;
        notifyListeners();
      }
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }
}

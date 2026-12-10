import 'package:intl/intl.dart';

import '../models/models.dart';

class Fmt {
  Fmt._();

  static const dani = ['Ponedjeljak', 'Utorak', 'Srijeda', 'Četvrtak', 'Petak', 'Subota', 'Nedjelja'];
  static const daniKratko = ['Pon', 'Uto', 'Sri', 'Čet', 'Pet', 'Sub', 'Ned'];

  static String datum(DateTime d) => DateFormat('dd.MM.yyyy.').format(d);
  static String datumKratko(DateTime d) => DateFormat('dd.MM.').format(d);
  static String vrijeme(DateTime d) => DateFormat('HH:mm').format(d);
  static String datumVrijeme(DateTime d) => DateFormat('dd.MM.yyyy. HH:mm').format(d);

  /// npr. "Četvrtak, 15.10.2026."
  static String danDatum(DateTime d) => '${dani[d.weekday - 1]}, ${datum(d)}';

  static String termin(DateTime od, DateTime doV) => '${vrijeme(od)} – ${vrijeme(doV)}';

  /// Minute od ponoći u "HH:mm" (1440 = 24:00).
  static String minute(int m) => '${(m ~/ 60).toString().padLeft(2, '0')}:${(m % 60).toString().padLeft(2, '0')}';

  static String ocjena(double o) => o == 0 ? '–' : o.toStringAsFixed(1);

  static String relativno(DateTime d) {
    final razlika = DateTime.now().difference(d);
    if (razlika.inMinutes < 1) return 'upravo';
    if (razlika.inMinutes < 60) return 'prije ${razlika.inMinutes} min';
    if (razlika.inHours < 24) return 'prije ${razlika.inHours} h';
    if (razlika.inDays == 1) return 'jučer';
    return datum(d);
  }

  /// Broj gostiju sa ispravnim padežom: 1 gost, 2–4 gosta, 5 i više gostiju (11–14 gostiju).
  static String brojGostiju(int n) {
    final jedinica = n % 10;
    final desetica = n % 100;
    if (jedinica == 1 && desetica != 11) return '$n gost';
    if (jedinica >= 2 && jedinica <= 4 && (desetica < 12 || desetica > 14)) return '$n gosta';
    return '$n gostiju';
  }

  static String status(StatusRezervacije s) => s.naziv;
}

/// Klijentska validacija (ista pravila kao na serveru, s porukama koje navode očekivani format).
class Validators {
  Validators._();

  static final _email = RegExp(r'^[^@\s]+@[^@\s]+\.[^@\s]+$');
  static final _telefon = RegExp(r'^\+?[0-9][0-9 /\-]{5,19}$');
  static final _korisnickoIme = RegExp(r'^[a-zA-Z0-9._]{3,30}$');

  static String? obavezno(String? v) => (v == null || v.trim().isEmpty) ? 'Polje je obavezno.' : null;

  static String? Function(String?) duzina(int min, int max, String naziv) => (v) {
        final t = v?.trim() ?? '';
        if (t.isEmpty) return 'Polje je obavezno.';
        if (t.length < min || t.length > max) return '$naziv mora imati između $min i $max znakova.';
        return null;
      };

  static String? email(String? v) {
    if (v == null || v.trim().isEmpty) return 'Polje je obavezno.';
    return _email.hasMatch(v.trim()) ? null : 'Unesite validnu e-mail adresu u formatu ime@domena.ba.';
  }

  static String? emailOpcionalno(String? v) => (v == null || v.trim().isEmpty) ? null : email(v);

  static String? telefon(String? v) {
    if (v == null || v.trim().isEmpty) return 'Polje je obavezno.';
    return _telefon.hasMatch(v.trim()) ? null : 'Unesite broj telefona u formatu +387 6X XXX XXX.';
  }

  static String? telefonOpcionalno(String? v) => (v == null || v.trim().isEmpty) ? null : telefon(v);

  static String? korisnickoIme(String? v) {
    if (v == null || v.trim().isEmpty) return 'Polje je obavezno.';
    return _korisnickoIme.hasMatch(v.trim()) ? null : 'Korisničko ime: 3–30 znakova (slova, cifre, tačka ili donja crta).';
  }

  static String? lozinka(String? v) {
    if (v == null || v.isEmpty) return 'Polje je obavezno.';
    return v.length < 6 ? 'Lozinka mora imati najmanje 6 znakova.' : null;
  }

  static String? Function(String?) potvrda(String Function() lozinka) =>
      (v) => v != lozinka() ? 'Lozinka i potvrda lozinke se ne podudaraju.' : null;
}

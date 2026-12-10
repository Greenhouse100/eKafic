import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

/// Režim radnika na telefonu: stolovi kafića u kojem radi, po zonama. Dodirom se sto označava
/// zauzetim (gosti bez rezervacije) ili slobodnim. Uređivanje rasporeda i sve ostalo je u desktop aplikaciji.
class RadnikStoloviScreen extends StatefulWidget {
  const RadnikStoloviScreen({super.key});

  @override
  State<RadnikStoloviScreen> createState() => _RadnikStoloviScreenState();
}

class _RadnikStoloviScreenState extends State<RadnikStoloviScreen> {
  /// Automatsko osvježavanje, kako bi se vidjele i promjene drugih radnika.
  static const _interval = Duration(seconds: 30);

  final _service = StoService();
  List<Sto>? _stolovi;
  String? _greska;
  final Set<int> _uToku = {};
  Timer? _timer;

  int? _kaficId;

  @override
  void initState() {
    super.initState();
    _kaficId = context.read<AuthProvider>().korisnik?.kaficId;
    if (_kaficId == null) {
      _greska = 'Niste dodijeljeni nijednom kafiću. Obratite se administratoru.';
      return;
    }
    _ucitaj();
    _timer = Timer.periodic(_interval, (_) => _ucitaj());
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  Future<void> _ucitaj() async {
    final kaficId = _kaficId;
    if (kaficId == null) return;
    try {
      final stolovi = await _service.getZaKafic(kaficId);
      if (!mounted) return;
      setState(() {
        _stolovi = stolovi;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _promijeni(Sto sto) async {
    final zauzet = !sto.trenutnoZauzet;
    setState(() => _uToku.add(sto.id));
    try {
      final novi = await _service.promijeniZauzetost(sto.id, zauzet);
      if (!mounted) return;
      setState(() {
        final i = _stolovi!.indexWhere((s) => s.id == novi.id);
        if (i >= 0) _stolovi![i] = novi;
      });
      prikaziPoruku(context, zauzet ? 'Sto ${novi.oznaka} je označen kao zauzet.' : 'Sto ${novi.oznaka} je ponovo slobodan.');
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    } finally {
      if (mounted) setState(() => _uToku.remove(sto.id));
    }
  }

  Future<void> _odjava() async {
    if (await potvrdi(context, naslov: 'Odjava', poruka: 'Želite li se odjaviti?', potvrdaTekst: 'Odjavi se') && mounted) {
      await context.read<AuthProvider>().logout();
    }
  }

  @override
  Widget build(BuildContext context) {
    final korisnik = context.watch<AuthProvider>().korisnik;
    final stolovi = _stolovi;

    return Scaffold(
      appBar: AppBar(
        title: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          const Text('Stolovi'),
          Text(korisnik?.kaficNaziv ?? '', style: Theme.of(context).textTheme.bodySmall),
        ]),
        actions: [IconButton(tooltip: 'Odjava', icon: const Icon(Icons.logout), onPressed: _odjava)],
      ),
      body: stolovi == null
          ? Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator())
          : RefreshIndicator(onRefresh: _ucitaj, child: _lista(stolovi)),
    );
  }

  Widget _lista(List<Sto> stolovi) {
    final muted = TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant, fontSize: 13);
    final aktivni = stolovi.where((s) => s.aktivan).toList();
    final zauzeto = aktivni.where((s) => s.trenutnoZauzet).length;
    final zone = <String, List<Sto>>{};
    for (final s in stolovi) {
      zone.putIfAbsent(s.zonaNaziv, () => []).add(s);
    }

    return ListView(padding: const EdgeInsets.all(16), children: [
      ErrorBanner(_greska),
      Text('Zauzeto: $zauzeto od ${aktivni.length} stolova', style: Theme.of(context).textTheme.titleMedium),
      const SizedBox(height: 4),
      Text('Dodirnite sto da ga označite zauzetim ili slobodnim. Raspored i broj mjesta se uređuju u desktop aplikaciji.',
          style: muted),
      for (final zona in zone.entries) ...[
        const SizedBox(height: 20),
        Text(zona.key, style: Theme.of(context).textTheme.titleSmall),
        const SizedBox(height: 8),
        Wrap(spacing: 10, runSpacing: 10, children: [for (final s in zona.value) _sto(s)]),
      ],
    ]);
  }

  Widget _sto(Sto s) {
    final scheme = Theme.of(context).colorScheme;
    final zauzet = s.trenutnoZauzet;
    final radi = _uToku.contains(s.id);
    final (Color pozadina, Color tekst, String stanje) = !s.aktivan
        ? (scheme.surfaceContainerHighest, scheme.outline, 'neaktivan')
        : zauzet
            ? (scheme.errorContainer, scheme.onErrorContainer, s.zauzetOd != null ? 'zauzet od ${Fmt.vrijeme(s.zauzetOd!)}' : 'zauzet')
            : (scheme.surface, scheme.onSurface, 'slobodan');

    return SizedBox(
      width: 104,
      height: 92,
      child: Material(
        color: pozadina,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
          side: BorderSide(color: zauzet ? scheme.error : scheme.outlineVariant),
        ),
        child: InkWell(
          borderRadius: BorderRadius.circular(12),
          // Neaktivan sto se ne može označiti zauzetim; razlog se prikazuje na dodir.
          onTap: radi
              ? null
              : !s.aktivan
                  ? () => prikaziPoruku(context, 'Sto ${s.oznaka} nije aktivan, pa se ne može označiti zauzetim.')
                  : () => _promijeni(s),
          child: Padding(
            padding: const EdgeInsets.all(8),
            child: radi
                ? const Center(child: SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2)))
                : Column(mainAxisAlignment: MainAxisAlignment.center, children: [
                    Text(s.oznaka, style: TextStyle(fontSize: 18, fontWeight: FontWeight.bold, color: tekst)),
                    Text('${s.brojMjesta} mjesta', style: TextStyle(fontSize: 12, color: tekst)),
                    const SizedBox(height: 2),
                    Text(stanje, textAlign: TextAlign.center, style: TextStyle(fontSize: 11, color: tekst)),
                  ]),
          ),
        ),
      ),
    );
  }
}

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

/// Rezervacija mjesta: odabir datuma, vremena dolaska i odlaska, broja gostiju i slobodnog stola na rasporedu.
class NovaRezervacijaScreen extends StatefulWidget {
  const NovaRezervacijaScreen({super.key, required this.kafic});

  final KaficDetail kafic;

  @override
  State<NovaRezervacijaScreen> createState() => _NovaRezervacijaScreenState();
}

class _NovaRezervacijaScreenState extends State<NovaRezervacijaScreen> {
  static const _minTrajanje = 30;
  static const _maxTrajanje = 6 * 60;
  static const _danaUnaprijed = 60;

  final _stoService = StoService();
  final _napomena = TextEditingController();

  late DateTime _datum;
  late int _odMinuta;
  late int _doMinuta;
  int _brojGostiju = 2;
  int? _zonaId;
  List<Sto> _stolovi = [];
  Sto? _odabrani;
  bool _ucitava = false;
  bool _salje = false;
  String? _greska;
  int _zahtjev = 0;

  KaficDetail get _kafic => widget.kafic;

  @override
  void initState() {
    super.initState();
    _postaviPocetniTermin();
    _zonaId = _kafic.zone.isEmpty ? null : _kafic.zone.first.id;
    _ucitajDostupnost();
  }

  @override
  void dispose() {
    _napomena.dispose();
    super.dispose();
  }

  /// Prvi termin: najranije sljedeći puni sat (barem 1 h od sada) unutar radnog vremena.
  void _postaviPocetniTermin() {
    final sada = DateTime.now();
    for (var i = 0; i < 14; i++) {
      final dan = DateTime(sada.year, sada.month, sada.day + i);
      final rv = _kafic.radnoVrijemeZa(dan);
      if (rv == null) continue;
      var od = rv.otvaraMinuta;
      if (i == 0) {
        final najranije = ((sada.hour + 2) * 60);
        if (najranije > od) od = najranije;
      }
      if (od + 60 <= rv.zatvaraMinuta) {
        _datum = dan;
        _odMinuta = od;
        _doMinuta = (od + 120).clamp(od + _minTrajanje, rv.zatvaraMinuta);
        return;
      }
    }
    _datum = DateTime(sada.year, sada.month, sada.day + 1);
    _odMinuta = 10 * 60;
    _doMinuta = 12 * 60;
  }

  // Kalendarsko računanje (ispravno i na dan prelaska na ljetno/zimsko vrijeme); 1440 minuta = ponoć sljedećeg dana.
  DateTime get _pocetak => DateTime(_datum.year, _datum.month, _datum.day, 0, _odMinuta);
  DateTime get _kraj => DateTime(_datum.year, _datum.month, _datum.day, 0, _doMinuta);

  /// Klijentska provjera termina (ista pravila provjerava i server).
  String? get _problemTermina {
    final rv = _kafic.radnoVrijemeZa(_datum);
    if (rv == null) return 'Kafić ne radi odabranog dana (${Fmt.dani[_datum.weekday - 1]}). Odaberite drugi datum.';
    if (_doMinuta <= _odMinuta) return 'Vrijeme odlaska mora biti nakon vremena dolaska.';
    final trajanje = _doMinuta - _odMinuta;
    if (trajanje < _minTrajanje || trajanje > _maxTrajanje) return 'Rezervacija mora trajati između 30 minuta i 6 sati.';
    if (_odMinuta < rv.otvaraMinuta || _doMinuta > rv.zatvaraMinuta) {
      return 'Termin mora biti unutar radnog vremena (${Fmt.minute(rv.otvaraMinuta)} – ${Fmt.minute(rv.zatvaraMinuta)}).';
    }
    if (!_pocetak.isAfter(DateTime.now())) return 'Termin mora biti u budućnosti.';
    return null;
  }

  Future<void> _ucitajDostupnost() async {
    final problem = _problemTermina;
    setState(() {
      _odabrani = null;
      _greska = problem;
      if (problem != null) _stolovi = [];
    });
    if (problem != null) return;

    final zahtjev = ++_zahtjev;
    setState(() => _ucitava = true);
    try {
      final stolovi = await _stoService.getDostupnost(_kafic.id, _pocetak, _kraj, _brojGostiju);
      if (!mounted || zahtjev != _zahtjev) return;
      setState(() {
        _stolovi = stolovi;
        if (_zonaId == null || !stolovi.any((s) => s.zonaId == _zonaId)) {
          _zonaId = stolovi.isEmpty ? null : stolovi.first.zonaId;
        }
      });
    } on ApiException catch (e) {
      if (mounted && zahtjev == _zahtjev) setState(() => _greska = e.message);
    } finally {
      if (mounted && zahtjev == _zahtjev) setState(() => _ucitava = false);
    }
  }

  Future<void> _odaberiVrijeme(bool dolazak) async {
    final trenutno = dolazak ? _odMinuta : _doMinuta;
    final t = await showTimePicker(
      context: context,
      initialTime: TimeOfDay(hour: (trenutno ~/ 60) % 24, minute: trenutno % 60),
      helpText: dolazak ? 'Vrijeme dolaska' : 'Vrijeme odlaska (00:00 = ponoć)',
      cancelText: 'Odustani',
      confirmText: 'Odaberi',
      builder: (ctx, child) => MediaQuery(data: MediaQuery.of(ctx).copyWith(alwaysUse24HourFormat: true), child: child!),
    );
    if (t == null) return;
    var minute = t.hour * 60 + t.minute;
    if (!dolazak && minute == 0) minute = 24 * 60;
    setState(() {
      if (dolazak) {
        final trajanje = _doMinuta - _odMinuta;
        _odMinuta = minute;
        _doMinuta = (minute + (trajanje > 0 ? trajanje : 120)).clamp(0, 24 * 60);
      } else {
        _doMinuta = minute;
      }
    });
    _ucitajDostupnost();
  }

  Future<void> _odaberiDatumKalendar() async {
    final sada = DateTime.now();
    final d = await showDatePicker(
      context: context,
      initialDate: _datum,
      firstDate: DateTime(sada.year, sada.month, sada.day),
      lastDate: sada.add(const Duration(days: _danaUnaprijed)),
      selectableDayPredicate: (dan) => _kafic.radnoVrijemeZa(dan) != null,
      helpText: 'Datum rezervacije',
      cancelText: 'Odustani',
      confirmText: 'Odaberi',
    );
    if (d != null) _postaviDatum(d);
  }

  void _postaviDatum(DateTime d) {
    setState(() => _datum = DateTime(d.year, d.month, d.day));
    _ucitajDostupnost();
  }

  Future<void> _posalji() async {
    final sto = _odabrani;
    if (sto == null) return;
    final ok = await potvrdi(
      context,
      naslov: 'Slanje zahtjeva',
      poruka: 'Rezervisati sto ${sto.oznaka} (${sto.zonaNaziv}) u „${_kafic.naziv}“\n'
          '${Fmt.danDatum(_pocetak)}, ${Fmt.termin(_pocetak, _kraj)}, ${Fmt.brojGostiju(_brojGostiju)}?',
      potvrdaTekst: 'Pošalji zahtjev',
    );
    if (!ok) return;

    setState(() => _salje = true);
    try {
      await RezervacijaService().insert({
        'stoId': sto.id,
        'pocetak': formatApiDate(_pocetak),
        'kraj': formatApiDate(_kraj),
        'brojOsoba': _brojGostiju,
        'napomena': _napomena.text.trim().isEmpty ? null : _napomena.text.trim(),
      });
      if (!mounted) return;
      prikaziPoruku(context, 'Zahtjev za rezervaciju je poslan. Obavijestit ćemo vas kada kafić potvrdi rezervaciju.');
      Navigator.pop(context, true);
    } on ApiException catch (e) {
      if (!mounted) return;
      prikaziPoruku(context, e.message, greska: true);
      _ucitajDostupnost();
    } finally {
      if (mounted) setState(() => _salje = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final zone = _kafic.zone;
    final uZoni = _stolovi.where((s) => s.zonaId == _zonaId).toList();

    return Scaffold(
      appBar: AppBar(title: const Text('Rezervacija mjesta')),
      body: ListView(padding: const EdgeInsets.all(16), children: [
        Text(_kafic.naziv, style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 12),
        const Text('Datum'),
        const SizedBox(height: 6),
        SizedBox(height: 64, child: _dani()),
        const SizedBox(height: 12),
        Row(children: [
          Expanded(child: _vrijemeDugme('Od', _odMinuta, () => _odaberiVrijeme(true))),
          const SizedBox(width: 12),
          Expanded(child: _vrijemeDugme('Do', _doMinuta, () => _odaberiVrijeme(false))),
        ]),
        const SizedBox(height: 12),
        Row(children: [
          const Expanded(child: Text('Broj gostiju')),
          IconButton.outlined(
            tooltip: 'Manje gostiju',
            onPressed: _brojGostiju > 1
                ? () {
                    setState(() => _brojGostiju--);
                    _ucitajDostupnost();
                  }
                : null,
            icon: const Icon(Icons.remove),
          ),
          SizedBox(width: 40, child: Text('$_brojGostiju', textAlign: TextAlign.center, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.bold))),
          IconButton.outlined(
            tooltip: 'Više gostiju',
            onPressed: _brojGostiju < 20
                ? () {
                    setState(() => _brojGostiju++);
                    _ucitajDostupnost();
                  }
                : null,
            icon: const Icon(Icons.add),
          ),
        ]),
        const SizedBox(height: 12),
        if (zone.length > 1)
          Wrap(spacing: 8, children: [
            for (final z in zone)
              ChoiceChip(label: Text(z.naziv), selected: _zonaId == z.id, onSelected: (_) => setState(() => _zonaId = z.id)),
          ]),
        const SizedBox(height: 8),
        if (_greska != null) ErrorBanner(_greska) else _plan(uZoni),
        const SizedBox(height: 8),
        _legenda(),
        const SizedBox(height: 12),
        if (_odabrani != null)
          Card(
            color: scheme.secondaryContainer,
            child: ListTile(
              leading: const Icon(Icons.table_restaurant),
              title: Text('Sto ${_odabrani!.oznaka} · ${_odabrani!.zonaNaziv} · ${_odabrani!.brojMjesta} mjesta'),
              subtitle: Text('${Fmt.danDatum(_pocetak)} · ${Fmt.termin(_pocetak, _kraj)} · ${Fmt.brojGostiju(_brojGostiju)}'),
            ),
          ),
        const SizedBox(height: 12),
        TextField(
          controller: _napomena,
          maxLength: 300,
          maxLines: 2,
          decoration: const InputDecoration(labelText: 'Napomena (opcionalno)', hintText: 'npr. rođendan, sto uz prozor'),
        ),
      ]),
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 4, 16, 12),
          child: FilledButton(
            onPressed: _odabrani == null || _salje ? null : _posalji,
            child: Padding(
              padding: const EdgeInsets.symmetric(vertical: 12),
              child: Text(_odabrani == null ? 'Odaberite slobodan sto na rasporedu' : 'Pošalji zahtjev za rezervaciju'),
            ),
          ),
        ),
      ),
    );
  }

  Widget _dani() {
    final scheme = Theme.of(context).colorScheme;
    final danas = DateTime.now();
    final dani = List.generate(14, (i) => DateTime(danas.year, danas.month, danas.day + i));
    return ListView(scrollDirection: Axis.horizontal, children: [
      for (final d in dani)
        Padding(
          padding: const EdgeInsets.only(right: 8),
          child: Builder(builder: (_) {
            final odabran = d == _datum;
            final radi = _kafic.radnoVrijemeZa(d) != null;
            return InkWell(
              borderRadius: BorderRadius.circular(10),
              onTap: radi ? () => _postaviDatum(d) : null,
              child: Container(
                width: 56,
                decoration: BoxDecoration(
                  color: odabran ? scheme.primary : null,
                  border: Border.all(color: odabran ? scheme.primary : scheme.outlineVariant),
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Column(mainAxisAlignment: MainAxisAlignment.center, children: [
                  Text(Fmt.daniKratko[d.weekday - 1],
                      style: TextStyle(color: odabran ? scheme.onPrimary : (radi ? null : scheme.outline), fontSize: 12)),
                  Text('${d.day}',
                      style: TextStyle(fontWeight: FontWeight.bold, fontSize: 16, color: odabran ? scheme.onPrimary : (radi ? null : scheme.outline))),
                ]),
              ),
            );
          }),
        ),
      IconButton(tooltip: 'Odaberi drugi datum', icon: const Icon(Icons.calendar_month), onPressed: _odaberiDatumKalendar),
    ]);
  }

  Widget _vrijemeDugme(String label, int minute, VoidCallback onTap) {
    return InkWell(
      onTap: onTap,
      child: InputDecorator(
        decoration: InputDecoration(labelText: label, suffixIcon: const Icon(Icons.schedule)),
        child: Text(Fmt.minute(minute), style: const TextStyle(fontSize: 16)),
      ),
    );
  }

  Widget _plan(List<Sto> stolovi) {
    final scheme = Theme.of(context).colorScheme;
    return Container(
      height: 230,
      decoration: BoxDecoration(
        color: scheme.surfaceContainerLowest,
        border: Border.all(color: scheme.outlineVariant, width: 1.5),
        borderRadius: BorderRadius.circular(12),
      ),
      child: _ucitava
          ? const Center(child: CircularProgressIndicator())
          : stolovi.isEmpty
              ? const EmptyState(text: 'U ovoj zoni nema stolova.', icon: Icons.table_restaurant_outlined)
              : LayoutBuilder(builder: (context, c) {
                  return Stack(children: [for (final s in stolovi) _sto(s, c.maxWidth, c.maxHeight)]);
                }),
    );
  }

  Widget _sto(Sto s, double sirina, double visina) {
    final scheme = Theme.of(context).colorScheme;
    final odabran = _odabrani?.id == s.id;
    final slobodan = s.status == StatusStola.slobodan;
    final w = s.okrugli ? 52.0 : 44.0 + s.brojMjesta * 5;
    final h = s.okrugli ? 52.0 : 46.0;

    final (Color boja, Color tekst) = odabran
        ? (scheme.primary, scheme.onPrimary)
        : slobodan
            ? (scheme.surface, scheme.onSurface)
            : (scheme.surfaceContainerHighest, scheme.outline);

    final razlog = switch (s.status) {
      StatusStola.zauzet => 'Sto ${s.oznaka} je zauzet u odabranom terminu.',
      StatusStola.premaloMjesta => 'Sto ${s.oznaka} ima ${s.brojMjesta} mjesta – premalo za ${Fmt.brojGostiju(_brojGostiju)}.',
      StatusStola.neaktivan => 'Sto ${s.oznaka} trenutno nije dostupan.',
      _ => null,
    };

    return Positioned(
      left: (s.pozicijaX * (sirina - w)).clamp(0.0, sirina - w),
      top: (s.pozicijaY * (visina - h)).clamp(0.0, visina - h),
      child: GestureDetector(
        onTap: () {
          if (slobodan) {
            setState(() => _odabrani = s);
          } else if (razlog != null) {
            prikaziPoruku(context, razlog);
          }
        },
        child: Container(
          width: w,
          height: h,
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: boja,
            border: Border.all(color: odabran ? scheme.primary : (slobodan ? scheme.outline : scheme.outlineVariant), width: 1.5),
            borderRadius: BorderRadius.circular(s.okrugli ? 100 : 8),
          ),
          child: Column(mainAxisSize: MainAxisSize.min, children: [
            Text(s.oznaka, style: TextStyle(fontWeight: FontWeight.bold, color: tekst, fontSize: 13)),
            Text('${s.brojMjesta} mj.', style: TextStyle(fontSize: 10, color: tekst)),
          ]),
        ),
      ),
    );
  }

  Widget _legenda() {
    final scheme = Theme.of(context).colorScheme;
    Widget stavka(Color boja, Color okvir, String tekst) => Row(mainAxisSize: MainAxisSize.min, children: [
          Container(width: 14, height: 14, decoration: BoxDecoration(color: boja, border: Border.all(color: okvir), borderRadius: BorderRadius.circular(3))),
          const SizedBox(width: 4),
          Text(tekst, style: TextStyle(fontSize: 12, color: scheme.onSurfaceVariant)),
        ]);
    return Wrap(spacing: 14, children: [
      stavka(scheme.surface, scheme.outline, 'Slobodno'),
      stavka(scheme.surfaceContainerHighest, scheme.outlineVariant, 'Zauzeto / premalo mjesta'),
      stavka(scheme.primary, scheme.primary, 'Odabrano'),
    ]);
  }
}

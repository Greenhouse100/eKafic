import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../widgets/desktop_page.dart';

/// Raspored stolova kafića po zonama: prevlačenjem se mijenja položaj stola, a odabrani sto se
/// uređuje u bočnom panelu (broj mjesta, zona, oblik i oznaka zauzet/slobodan).
/// Radnik vidi samo kafić u kojem radi.
class RasporedScreen extends StatefulWidget {
  const RasporedScreen({super.key});

  @override
  State<RasporedScreen> createState() => _RasporedScreenState();
}

class _RasporedScreenState extends State<RasporedScreen> {
  final _stoService = StoService();

  List<KaficListItem> _kafici = [];
  List<ReferentniPodatak> _zone = [];
  List<ReferentniPodatak> _oblici = [];
  List<Sto> _stolovi = [];
  int? _kaficId;
  int? _zonaId;
  Sto? _odabrani;
  bool _novi = false;
  String? _greska;

  /// Kafić radnika (null za administratora, koji bira bilo koji kafić).
  int? _kaficRadnika;

  @override
  void initState() {
    super.initState();
    final korisnik = context.read<AuthProvider>().korisnik;
    _kaficRadnika = korisnik != null && korisnik.isRadnik ? korisnik.kaficId : null;
    _init();
  }

  Future<void> _init() async {
    try {
      final rezultati = await Future.wait<Object>([
        KaficService().getAll(),
        ReferentniService.zone.getAll(),
        ReferentniService.obliciStola.getAll(),
      ]);
      var kafici = rezultati[0] as List<KaficListItem>;
      if (_kaficRadnika != null) kafici = kafici.where((k) => k.id == _kaficRadnika).toList();
      final zone = rezultati[1] as List<ReferentniPodatak>;
      final oblici = rezultati[2] as List<ReferentniPodatak>;
      if (!mounted) return;
      setState(() {
        _kafici = kafici;
        _zone = zone;
        _oblici = oblici;
        _kaficId = kafici.isEmpty ? null : kafici.first.id;
        _zonaId = zone.isEmpty ? null : zone.first.id;
        if (kafici.isEmpty && _kaficRadnika != null) _greska = 'Kafić u kojem radite trenutno nije aktivan. Obratite se administratoru.';
      });
      await _ucitajStolove();
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _ucitajStolove() async {
    if (_kaficId == null) return;
    try {
      final stolovi = await _stoService.getZaKafic(_kaficId!);
      if (!mounted) return;
      setState(() {
        _stolovi = stolovi;
        _greska = null;
        if (_odabrani != null && !_novi) {
          _odabrani = stolovi.where((s) => s.id == _odabrani!.id).firstOrNull;
        }
        // Ako u odabranoj zoni nema stolova, prikazuje se prva zona koja ih ima.
        if (_zonaId != null && !stolovi.any((s) => s.zonaId == _zonaId) && stolovi.isNotEmpty) {
          _zonaId = stolovi.first.zonaId;
        }
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  void _noviSto() {
    final zona = _zone.firstWhere((z) => z.id == _zonaId, orElse: () => _zone.first);
    final oblik = _oblici.first;
    setState(() {
      _novi = true;
      _odabrani = Sto(
        id: 0,
        kaficId: _kaficId!,
        zonaId: zona.id,
        zonaNaziv: zona.naziv,
        oblikStolaId: oblik.id,
        oblikNaziv: oblik.naziv,
        oznaka: '',
        brojMjesta: 4,
        pozicijaX: 0.45,
        pozicijaY: 0.45,
        aktivan: true,
        brojBuducihRezervacija: 0,
      );
    });
  }

  Future<void> _sacuvajPoziciju(Sto sto) async {
    try {
      await _stoService.update(sto.id, sto.toUpsertJson());
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
      _ucitajStolove();
    }
  }

  @override
  Widget build(BuildContext context) {
    final preduslovi = _zone.isNotEmpty && _oblici.isNotEmpty && _kaficId != null;
    final uZoni = _stolovi.where((s) => s.zonaId == _zonaId).toList();

    final zauzeto = _stolovi.where((s) => s.trenutnoZauzet).length;

    return DesktopPage(
      title: 'Raspored stolova',
      actions: [
        SizedBox(
          width: 280,
          child: DropdownButtonFormField<int>(
            key: ValueKey('kafic-${_kafici.length}'),
            initialValue: _kaficId,
            decoration: const InputDecoration(labelText: 'Kafić'),
            items: _kafici.map((k) => DropdownMenuItem(value: k.id, child: Text(k.naziv, overflow: TextOverflow.ellipsis))).toList(),
            // Radnik je vezan za jedan kafić, pa ga ne može mijenjati.
            onChanged: _kaficRadnika != null ? null : (v) {
              setState(() {
                _kaficId = v;
                _odabrani = null;
                _novi = false;
              });
              _ucitajStolove();
            },
          ),
        ),
      ],
      body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        ErrorBanner(_greska),
        Wrap(spacing: 8, children: [
          for (final z in _zone)
            ChoiceChip(
              label: Text('${z.naziv} (${_stolovi.where((s) => s.zonaId == z.id).length})'),
              selected: z.id == _zonaId,
              onSelected: (_) => setState(() {
                _zonaId = z.id;
                if (!_novi) _odabrani = null;
              }),
            ),
        ]),
        const SizedBox(height: 12),
        Expanded(
          child: Row(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
            Expanded(
              child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                Expanded(child: _plan(uZoni)),
                const SizedBox(height: 8),
                Row(children: [
                  Expanded(
                    child: Text(
                      'Trenutno zauzeto: $zauzeto od ${_stolovi.where((s) => s.aktivan).length} stolova. '
                      'Prevucite sto da promijenite položaj; kliknite na sto da ga uredite ili označite zauzetim/slobodnim.',
                      style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Tooltip(
                    message: preduslovi ? 'Dodaj novi sto u odabranu zonu' : 'Za dodavanje stola potrebni su kafić, zone i oblici stola.',
                    child: FilledButton.icon(onPressed: preduslovi ? _noviSto : null, icon: const Icon(Icons.add), label: const Text('Dodaj sto')),
                  ),
                ]),
              ]),
            ),
            if (_odabrani != null) ...[
              const SizedBox(width: 16),
              SizedBox(
                width: 300,
                child: _StoPanel(
                  key: ValueKey('${_odabrani!.id}-$_novi'),
                  sto: _odabrani!,
                  novi: _novi,
                  zone: _zone,
                  oblici: _oblici,
                  onZatvori: () => setState(() {
                    _odabrani = null;
                    _novi = false;
                  }),
                  onSacuvano: (sto) async {
                    setState(() {
                      _novi = false;
                      _odabrani = sto;
                      _zonaId = sto.zonaId;
                    });
                    await _ucitajStolove();
                  },
                  onObrisano: () async {
                    setState(() => _odabrani = null);
                    await _ucitajStolove();
                  },
                ),
              ),
            ],
          ]),
        ),
      ]),
    );
  }

  Widget _plan(List<Sto> stolovi) {
    final scheme = Theme.of(context).colorScheme;
    return Container(
      decoration: BoxDecoration(
        color: scheme.surfaceContainerLowest,
        border: Border.all(color: scheme.outlineVariant, width: 1.5),
        borderRadius: BorderRadius.circular(12),
      ),
      child: LayoutBuilder(builder: (context, c) {
        return Stack(children: [
          if (stolovi.isEmpty)
            const EmptyState(text: 'U ovoj zoni nema stolova. Dodajte sto dugmetom ispod.', icon: Icons.table_restaurant_outlined),
          Positioned(right: 12, bottom: 8, child: Text('Ulaz ▸', style: TextStyle(color: scheme.outline))),
          for (final s in stolovi) _stoWidget(s, c.maxWidth, c.maxHeight),
          if (_novi && _odabrani != null && _odabrani!.zonaId == _zonaId) _stoWidget(_odabrani!, c.maxWidth, c.maxHeight),
        ]);
      }),
    );
  }

  Widget _stoWidget(Sto s, double sirinaPlana, double visinaPlana) {
    final scheme = Theme.of(context).colorScheme;
    final odabran = _odabrani != null && (_novi ? identical(s, _odabrani) : s.id == _odabrani!.id);
    final zauzet = s.trenutnoZauzet;
    final boja = odabran
        ? scheme.primary
        : zauzet
            ? scheme.errorContainer
            : (s.aktivan ? scheme.surface : scheme.surfaceContainerHighest);
    final bojaTeksta = odabran ? scheme.onPrimary : (zauzet ? scheme.onErrorContainer : null);
    final w = s.okrugli ? 74.0 : 70.0 + s.brojMjesta * 8;
    final h = s.okrugli ? 74.0 : 62.0;
    final left = (s.pozicijaX * (sirinaPlana - w)).clamp(0.0, sirinaPlana - w);
    final top = (s.pozicijaY * (visinaPlana - h)).clamp(0.0, visinaPlana - h);

    return Positioned(
      left: left,
      top: top,
      child: GestureDetector(
        onTap: () => setState(() {
          if (!identical(s, _odabrani)) _novi = false;
          _odabrani = s;
        }),
        onPanUpdate: (d) => setState(() {
          s.pozicijaX = ((left + d.delta.dx) / (sirinaPlana - w)).clamp(0.0, 1.0);
          s.pozicijaY = ((top + d.delta.dy) / (visinaPlana - h)).clamp(0.0, 1.0);
        }),
        onPanEnd: (_) {
          if (s.id != 0) _sacuvajPoziciju(s);
        },
        child: MouseRegion(
          cursor: SystemMouseCursors.move,
          child: Container(
            width: w,
            height: h,
            decoration: BoxDecoration(
              color: boja,
              border: Border.all(color: odabran ? scheme.primary : (zauzet ? scheme.error : scheme.outline), width: 1.5),
              borderRadius: BorderRadius.circular(s.okrugli ? 100 : 8),
            ),
            alignment: Alignment.center,
            child: Column(mainAxisSize: MainAxisSize.min, children: [
              Text(s.oznaka.isEmpty ? 'Novi' : s.oznaka, style: TextStyle(fontWeight: FontWeight.bold, color: bojaTeksta)),
              Text('${s.brojMjesta} mjesta', style: TextStyle(fontSize: 11, color: bojaTeksta ?? scheme.onSurfaceVariant)),
              if (zauzet) Text('zauzet', style: TextStyle(fontSize: 10, color: bojaTeksta)),
              if (!s.aktivan) Text('neaktivan', style: TextStyle(fontSize: 10, color: scheme.outline)),
            ]),
          ),
        ),
      ),
    );
  }
}

class _StoPanel extends StatefulWidget {
  const _StoPanel({
    super.key,
    required this.sto,
    required this.novi,
    required this.zone,
    required this.oblici,
    required this.onZatvori,
    required this.onSacuvano,
    required this.onObrisano,
  });

  final Sto sto;
  final bool novi;
  final List<ReferentniPodatak> zone;
  final List<ReferentniPodatak> oblici;
  final VoidCallback onZatvori;
  final ValueChanged<Sto> onSacuvano;
  final VoidCallback onObrisano;

  @override
  State<_StoPanel> createState() => _StoPanelState();
}

class _StoPanelState extends State<_StoPanel> {
  final _formKey = GlobalKey<FormState>();
  final _service = StoService();
  late final TextEditingController _oznaka = TextEditingController(text: widget.sto.oznaka);
  late final TextEditingController _brojMjesta = TextEditingController(text: '${widget.sto.brojMjesta}');
  late int _zonaId = widget.sto.zonaId;
  late int _oblikId = widget.sto.oblikStolaId;
  late bool _aktivan = widget.sto.aktivan;
  ApiException? _apiGreska;
  bool _cuva = false;
  bool _mijenjaZauzetost = false;

  Future<void> _promijeniZauzetost() async {
    final zauzet = !widget.sto.trenutnoZauzet;
    setState(() => _mijenjaZauzetost = true);
    try {
      final sto = await _service.promijeniZauzetost(widget.sto.id, zauzet);
      if (!mounted) return;
      prikaziPoruku(context, zauzet ? 'Sto ${sto.oznaka} je označen kao zauzet.' : 'Sto ${sto.oznaka} je ponovo slobodan.');
      widget.onSacuvano(sto);
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    } finally {
      if (mounted) setState(() => _mijenjaZauzetost = false);
    }
  }

  @override
  void dispose() {
    _oznaka.dispose();
    _brojMjesta.dispose();
    super.dispose();
  }

  Future<void> _sacuvaj() async {
    setState(() => _apiGreska = null);
    if (!_formKey.currentState!.validate()) return;

    final data = {
      ...widget.sto.toUpsertJson(),
      'zonaId': _zonaId,
      'oblikStolaId': _oblikId,
      'oznaka': _oznaka.text.trim(),
      'brojMjesta': int.parse(_brojMjesta.text.trim()),
      'aktivan': _aktivan,
    };

    setState(() => _cuva = true);
    try {
      final sto = widget.novi ? await _service.insert(data) : await _service.update(widget.sto.id, data);
      if (!mounted) return;
      prikaziPoruku(context, widget.novi ? 'Sto ${sto.oznaka} je dodan.' : 'Promjene na stolu ${sto.oznaka} su sačuvane.');
      widget.onSacuvano(sto);
    } on ApiException catch (e) {
      if (mounted) setState(() => _apiGreska = e);
    } finally {
      if (mounted) setState(() => _cuva = false);
    }
  }

  Future<void> _obrisi() async {
    if (!await potvrdi(context, naslov: 'Brisanje stola', poruka: 'Obrisati sto ${widget.sto.oznaka}?', potvrdaTekst: 'Obriši', opasno: true)) {
      return;
    }
    try {
      await _service.delete(widget.sto.id);
      if (!mounted) return;
      prikaziPoruku(context, 'Sto ${widget.sto.oznaka} je obrisan.');
      widget.onObrisano();
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  /// Trenutna zauzetost stola (gosti bez rezervacije) i dugme za promjenu.
  Widget _zauzetost() {
    final scheme = Theme.of(context).colorScheme;
    final zauzet = widget.sto.trenutnoZauzet;
    final opis = zauzet
        ? 'Zauzet${widget.sto.zauzetOd != null ? ' od ${Fmt.vrijeme(widget.sto.zauzetOd!)}' : ''}'
        : 'Slobodan';
    final razlog = !widget.sto.aktivan && !zauzet ? 'Neaktivan sto se ne može označiti zauzetim.' : null;

    return Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
      Row(children: [
        Icon(zauzet ? Icons.people : Icons.event_seat_outlined, color: zauzet ? scheme.error : scheme.primary),
        const SizedBox(width: 8),
        Text('Trenutno: $opis', style: const TextStyle(fontWeight: FontWeight.w600)),
      ]),
      const SizedBox(height: 8),
      Tooltip(
        message: razlog ?? '',
        child: FilledButton.tonalIcon(
          onPressed: _mijenjaZauzetost || razlog != null ? null : _promijeniZauzetost,
          icon: Icon(zauzet ? Icons.check_circle_outline : Icons.block),
          label: Text(zauzet ? 'Označi slobodnim' : 'Označi zauzetim'),
        ),
      ),
    ]);
  }

  @override
  Widget build(BuildContext context) {
    final brisanjeRazlog = widget.sto.brojBuducihRezervacija > 0
        ? 'Brisanje nije moguće: sto ima ${widget.sto.brojBuducihRezervacija} buduće rezervacije. Umjesto toga ga deaktivirajte.'
        : widget.sto.brojRezervacija > 0
            ? 'Brisanje nije moguće: sto se koristi u historiji rezervacija (${widget.sto.brojRezervacija}). Umjesto toga ga deaktivirajte.'
            : null;

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Form(
          key: _formKey,
          child: SingleChildScrollView(
            child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
              Row(children: [
                Expanded(
                  child: Text(widget.novi ? 'Novi sto' : 'Sto ${widget.sto.oznaka}', style: Theme.of(context).textTheme.titleMedium),
                ),
                IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: widget.onZatvori),
              ]),
              if (!widget.novi) ...[
                const SizedBox(height: 8),
                _zauzetost(),
                const Divider(height: 24),
              ],
              const SizedBox(height: 12),
              TextFormField(
                controller: _oznaka,
                decoration: InputDecoration(labelText: 'Oznaka *', hintText: 'npr. S3', errorText: _apiGreska?.fieldError('oznaka')),
                validator: (v) {
                  final t = v?.trim() ?? '';
                  if (t.isEmpty) return 'Polje je obavezno.';
                  if (!RegExp(r'^[A-Za-zČĆŽŠĐčćžšđ0-9\-]{1,10}$').hasMatch(t)) return '1–10 znakova: slova, cifre ili crtica (npr. S3).';
                  return null;
                },
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _zonaId,
                decoration: InputDecoration(labelText: 'Zona *', errorText: _apiGreska?.fieldError('zonaId')),
                items: widget.zone.map((z) => DropdownMenuItem(value: z.id, child: Text(z.naziv))).toList(),
                onChanged: (v) => setState(() => _zonaId = v!),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _oblikId,
                decoration: InputDecoration(labelText: 'Oblik *', errorText: _apiGreska?.fieldError('oblikStolaId')),
                items: widget.oblici.map((o) => DropdownMenuItem(value: o.id, child: Text(o.naziv))).toList(),
                onChanged: (v) => setState(() => _oblikId = v!),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _brojMjesta,
                keyboardType: TextInputType.number,
                decoration: InputDecoration(labelText: 'Broj mjesta *', hintText: '1–20', errorText: _apiGreska?.fieldError('brojMjesta')),
                validator: (v) {
                  final n = int.tryParse(v?.trim() ?? '');
                  return n == null || n < 1 || n > 20 ? 'Unesite cijeli broj od 1 do 20.' : null;
                },
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Aktivan za rezervacije'),
                value: _aktivan,
                onChanged: (v) => setState(() => _aktivan = v),
              ),
              if (_apiGreska != null && _apiGreska!.fieldErrors.isEmpty) ErrorBanner(_apiGreska!.message),
              const SizedBox(height: 8),
              Row(children: [
                if (!widget.novi)
                  Tooltip(
                    message: brisanjeRazlog ?? 'Obriši sto',
                    child: OutlinedButton.icon(
                      onPressed: brisanjeRazlog == null ? _obrisi : null,
                      icon: const Icon(Icons.delete_outline),
                      label: const Text('Obriši'),
                    ),
                  ),
                const Spacer(),
                FilledButton(onPressed: _cuva ? null : _sacuvaj, child: Text(widget.novi ? 'Dodaj' : 'Sačuvaj')),
              ]),
              if (brisanjeRazlog != null && !widget.novi)
                Padding(
                  padding: const EdgeInsets.only(top: 8),
                  child: Text(brisanjeRazlog, style: TextStyle(fontSize: 12, color: Theme.of(context).colorScheme.onSurfaceVariant)),
                ),
            ]),
          ),
        ),
      ),
    );
  }
}

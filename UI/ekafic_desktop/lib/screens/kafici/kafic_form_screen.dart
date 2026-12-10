import 'dart:typed_data';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:latlong2/latlong.dart';

import '../../widgets/desktop_page.dart';
import '../referentni/referentni_screen.dart';
import 'map_picker_dialog.dart';

/// Odabir JPG/PNG slike sa diska (najviše 2 MB). Vraća null ako korisnik odustane.
Future<Uint8List?> odaberiSliku(BuildContext context) async {
  final datoteka = await FilePicker.pickFile(
    dialogTitle: 'Odaberite sliku',
    type: FileType.custom,
    allowedExtensions: ['jpg', 'jpeg', 'png'],
  );
  if (datoteka == null) return null;
  final bytes = await datoteka.readAsBytes();
  if (bytes.length > maxSlikaBytes) {
    if (context.mounted) prikaziPoruku(context, 'Slika je prevelika. Dozvoljena veličina je najviše 2 MB.', greska: true);
    return null;
  }
  return bytes;
}

class KaficFormScreen extends StatefulWidget {
  const KaficFormScreen({super.key, this.kaficId});

  final int? kaficId;

  @override
  State<KaficFormScreen> createState() => _KaficFormScreenState();
}

class _KaficFormScreenState extends State<KaficFormScreen> {
  final _formKey = GlobalKey<FormState>();
  final _service = KaficService();
  final _naziv = TextEditingController();
  final _opis = TextEditingController();
  final _adresa = TextEditingController();
  final _telefon = TextEditingController();
  final _email = TextEditingController();

  List<Grad> _gradovi = [];
  List<ReferentniPodatak> _pogodnosti = [];
  KaficDetail? _kafic;
  int? _gradId;
  LatLng? _lokacija;
  bool _aktivan = true;
  final Set<int> _odabranePogodnosti = {};
  List<RadnoVrijeme> _radnoVrijeme = List.generate(
      7, (i) => RadnoVrijeme(danUSedmici: i + 1, otvaraMinuta: 8 * 60, zatvaraMinuta: 23 * 60, zatvoreno: false));
  Uint8List? _novaSlika;

  bool _ucitava = true;
  bool _cuva = false;
  String? _greska;
  ApiException? _apiGreska;
  String? _lokacijaGreska;

  bool get _uredjivanje => widget.kaficId != null;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  @override
  void dispose() {
    for (final c in [_naziv, _opis, _adresa, _telefon, _email]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _ucitaj() async {
    try {
      // Nezavisni zahtjevi se šalju paralelno.
      final rezultati = await Future.wait<Object?>([
        GradService().getAll(),
        ReferentniService.pogodnosti.getAll(),
        _uredjivanje ? _service.getById(widget.kaficId!) : Future<KaficDetail?>.value(),
      ]);
      final gradovi = rezultati[0] as List<Grad>;
      final pogodnosti = rezultati[1] as List<ReferentniPodatak>;
      final kafic = rezultati[2] as KaficDetail?;
      if (!mounted) return;

      setState(() {
        _gradovi = gradovi;
        _pogodnosti = pogodnosti;
        if (kafic != null) {
          _kafic = kafic;
          _naziv.text = kafic.naziv;
          _opis.text = kafic.opis ?? '';
          _adresa.text = kafic.adresa;
          _telefon.text = kafic.telefon;
          _email.text = kafic.email ?? '';
          _gradId = kafic.gradId;
          _lokacija = LatLng(kafic.latitude, kafic.longitude);
          _aktivan = kafic.aktivan;
          _odabranePogodnosti.addAll(kafic.pogodnosti.map((p) => p.id));
          if (kafic.radnoVrijeme.length == 7) _radnoVrijeme = kafic.radnoVrijeme;
        }
        _ucitava = false;
      });
    } on ApiException catch (e) {
      if (mounted) {
        setState(() {
          _greska = e.message;
          _ucitava = false;
        });
      }
    }
  }

  Future<void> _sacuvaj() async {
    setState(() {
      _apiGreska = null;
      _greska = null;
      _lokacijaGreska = _lokacija == null ? 'Odaberite lokaciju na karti.' : null;
    });
    final validno = _formKey.currentState!.validate();
    if (!validno || _lokacija == null) return;

    final neispravanDan = _radnoVrijeme.where((r) => !r.zatvoreno && r.zatvaraMinuta <= r.otvaraMinuta).firstOrNull;
    if (neispravanDan != null) {
      setState(() => _greska = '${Fmt.dani[neispravanDan.danUSedmici - 1]}: vrijeme zatvaranja mora biti nakon vremena otvaranja.');
      return;
    }

    final data = {
      'naziv': _naziv.text.trim(),
      'opis': _opis.text.trim(),
      'adresa': _adresa.text.trim(),
      'gradId': _gradId,
      'latitude': _lokacija!.latitude,
      'longitude': _lokacija!.longitude,
      'telefon': _telefon.text.trim(),
      'email': _email.text.trim().isEmpty ? null : _email.text.trim(),
      'aktivan': _aktivan,
      'pogodnostIds': _odabranePogodnosti.toList(),
      'radnoVrijeme': _radnoVrijeme.map((r) => r.toJson()).toList(),
      'slikaBase64': _novaSlika == null ? null : encodeImage(_novaSlika!),
    };

    setState(() => _cuva = true);
    try {
      if (_uredjivanje) {
        await _service.update(widget.kaficId!, data);
      } else {
        await _service.insert(data);
      }
      if (!mounted) return;
      prikaziPoruku(context, _uredjivanje ? 'Promjene na kafiću „${data['naziv']}“ su sačuvane.' : 'Kafić „${data['naziv']}“ je uspješno dodan.');
      Navigator.of(context).pop(true);
    } on ApiException catch (e) {
      if (mounted) {
        setState(() {
          _apiGreska = e;
          _greska = e.fieldErrors.isEmpty ? e.message : 'Provjerite označena polja.';
        });
      }
    } finally {
      if (mounted) setState(() => _cuva = false);
    }
  }

  /// Novi grad se dodaje u modalu, bez napuštanja forme kafića, i odmah se odabire.
  Future<void> _dodajGrad() async {
    if (!await otvoriDodavanjeGrada(context)) return;
    try {
      final gradovi = await GradService().getAll();
      if (!mounted) return;
      setState(() {
        _gradovi = gradovi;
        _gradId = gradovi.isEmpty ? _gradId : gradovi.map((g) => g.id).reduce((a, b) => a > b ? a : b);
      });
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  Future<void> _odaberiLokaciju() async {
    final odabrano = await showDialog<LatLng>(context: context, builder: (_) => MapPickerDialog(pocetna: _lokacija));
    if (odabrano != null) {
      setState(() {
        _lokacija = odabrano;
        _lokacijaGreska = null;
      });
    }
  }

  Future<void> _odaberiVrijeme(RadnoVrijeme rv, bool otvaranje) async {
    final trenutno = otvaranje ? rv.otvaraMinuta : rv.zatvaraMinuta;
    final odabrano = await showTimePicker(
      context: context,
      initialTime: TimeOfDay(hour: (trenutno ~/ 60) % 24, minute: trenutno % 60),
      helpText: otvaranje ? 'Vrijeme otvaranja' : 'Vrijeme zatvaranja (00:00 = ponoć)',
      cancelText: 'Odustani',
      confirmText: 'Odaberi',
      builder: (ctx, child) => MediaQuery(data: MediaQuery.of(ctx).copyWith(alwaysUse24HourFormat: true), child: child!),
    );
    if (odabrano == null) return;
    var minute = odabrano.hour * 60 + odabrano.minute;
    if (!otvaranje && minute == 0) minute = 24 * 60;
    setState(() {
      if (otvaranje) {
        rv.otvaraMinuta = minute;
      } else {
        rv.zatvaraMinuta = minute;
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    return DesktopPage(
      title: _uredjivanje ? 'Uređivanje kafića' : 'Novi kafić',
      zatvori: true,
      body: _ucitava
          ? const Center(child: CircularProgressIndicator())
          : Form(
              key: _formKey,
              child: Column(children: [
                Expanded(
                  child: SingleChildScrollView(
                    child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                      Expanded(flex: 5, child: _osnovniPodaci()),
                      const SizedBox(width: 32),
                      Expanded(flex: 4, child: _radnoVrijemeIPogodnosti()),
                    ]),
                  ),
                ),
                ErrorBanner(_greska),
                Row(mainAxisAlignment: MainAxisAlignment.end, children: [
                  OutlinedButton(onPressed: () => Navigator.of(context).pop(false), child: const Text('Odustani')),
                  const SizedBox(width: 12),
                  FilledButton.icon(
                    onPressed: _cuva ? null : _sacuvaj,
                    icon: _cuva
                        ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Icon(Icons.save_outlined),
                    label: Text(_uredjivanje ? 'Sačuvaj promjene' : 'Dodaj kafić'),
                  ),
                ]),
              ]),
            ),
    );
  }

  Widget _osnovniPodaci() {
    final slikaWidget = _novaSlika != null
        ? ClipRRect(borderRadius: BorderRadius.circular(8), child: Image.memory(_novaSlika!, width: 180, height: 120, fit: BoxFit.cover))
        : ApiImage(
            url: _kafic?.imaSliku == true ? _service.slikaUrl(_kafic!.id, version: DateTime.now().millisecondsSinceEpoch ~/ 60000) : null,
            width: 180,
            height: 120,
          );

    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      Row(children: [
        slikaWidget,
        const SizedBox(width: 16),
        Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          OutlinedButton.icon(
            onPressed: () async {
              final bytes = await odaberiSliku(context);
              if (bytes != null) setState(() => _novaSlika = bytes);
            },
            icon: const Icon(Icons.image_outlined),
            label: Text(_kafic?.imaSliku == true || _novaSlika != null ? 'Promijeni sliku' : 'Dodaj sliku'),
          ),
          const SizedBox(height: 6),
          Text('JPG ili PNG, najviše 2 MB', style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant)),
          if (_apiGreska?.fieldError('slikaBase64') != null)
            Text(_apiGreska!.fieldError('slikaBase64')!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
        ]),
      ]),
      const SizedBox(height: 20),
      TextFormField(
        controller: _naziv,
        decoration: InputDecoration(labelText: 'Naziv *', errorText: _apiGreska?.fieldError('naziv')),
        validator: Validators.duzina(2, 100, 'Naziv'),
      ),
      const SizedBox(height: 16),
      Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
        SizedBox(
          width: 200,
          child: DropdownButtonFormField<int>(
            key: ValueKey('grad-${_gradovi.length}-$_gradId'),
            initialValue: _gradId,
            decoration: InputDecoration(labelText: 'Grad *', errorText: _apiGreska?.fieldError('gradId')),
            items: _gradovi.map((g) => DropdownMenuItem(value: g.id, child: Text(g.naziv))).toList(),
            onChanged: (v) => setState(() => _gradId = v),
            validator: (v) => v == null ? 'Odaberite grad iz liste.' : null,
          ),
        ),
        IconButton(tooltip: 'Dodaj novi grad', icon: const Icon(Icons.add_location_alt_outlined), onPressed: _dodajGrad),
        const SizedBox(width: 12),
        Expanded(
          child: TextFormField(
            controller: _adresa,
            decoration: InputDecoration(labelText: 'Adresa *', hintText: 'npr. Ferhadija 12', errorText: _apiGreska?.fieldError('adresa')),
            validator: Validators.duzina(3, 150, 'Adresa'),
          ),
        ),
      ]),
      const SizedBox(height: 16),
      InputDecorator(
        decoration: InputDecoration(
          labelText: 'Lokacija *',
          errorText: _lokacijaGreska ?? _apiGreska?.fieldError('latitude'),
        ),
        child: Row(children: [
          Expanded(
            child: Text(_lokacija == null
                ? 'Lokacija nije odabrana'
                : '${_lokacija!.latitude.toStringAsFixed(5)}, ${_lokacija!.longitude.toStringAsFixed(5)}'),
          ),
          TextButton.icon(onPressed: _odaberiLokaciju, icon: const Icon(Icons.map_outlined), label: const Text('Odaberi na karti')),
        ]),
      ),
      const SizedBox(height: 16),
      Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Expanded(
          child: TextFormField(
            controller: _telefon,
            decoration: InputDecoration(labelText: 'Telefon *', hintText: '+387 33 123 456', errorText: _apiGreska?.fieldError('telefon')),
            validator: Validators.telefon,
          ),
        ),
        const SizedBox(width: 12),
        Expanded(
          child: TextFormField(
            controller: _email,
            decoration: InputDecoration(labelText: 'E-mail', hintText: 'info@kafic.ba', errorText: _apiGreska?.fieldError('email')),
            validator: Validators.emailOpcionalno,
          ),
        ),
      ]),
      const SizedBox(height: 16),
      TextFormField(
        controller: _opis,
        maxLines: 3,
        maxLength: 1000,
        decoration: InputDecoration(labelText: 'Opis', errorText: _apiGreska?.fieldError('opis')),
      ),
      SwitchListTile(
        contentPadding: EdgeInsets.zero,
        title: const Text('Aktivan (vidljiv korisnicima i dostupan za rezervacije)'),
        value: _aktivan,
        onChanged: (v) => setState(() => _aktivan = v),
      ),
      if (_uredjivanje) _galerija(),
    ]);
  }

  Widget _radnoVrijemeIPogodnosti() {
    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      Text('Radno vrijeme', style: Theme.of(context).textTheme.titleMedium),
      if (_apiGreska?.fieldError('radnoVrijeme') != null)
        Text(_apiGreska!.fieldError('radnoVrijeme')!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
      const SizedBox(height: 8),
      Table(
        columnWidths: const {0: FlexColumnWidth(2), 1: FlexColumnWidth(1.4), 2: FlexColumnWidth(1.4), 3: FlexColumnWidth(1.3)},
        defaultVerticalAlignment: TableCellVerticalAlignment.middle,
        children: [
          const TableRow(children: [
            Padding(padding: EdgeInsets.all(6), child: Text('Dan', style: TextStyle(fontWeight: FontWeight.w600))),
            Padding(padding: EdgeInsets.all(6), child: Text('Od', style: TextStyle(fontWeight: FontWeight.w600))),
            Padding(padding: EdgeInsets.all(6), child: Text('Do', style: TextStyle(fontWeight: FontWeight.w600))),
            Padding(padding: EdgeInsets.all(6), child: Text('Zatvoreno', style: TextStyle(fontWeight: FontWeight.w600))),
          ]),
          for (final rv in _radnoVrijeme)
            TableRow(children: [
              Padding(padding: const EdgeInsets.all(6), child: Text(Fmt.dani[rv.danUSedmici - 1])),
              Padding(
                padding: const EdgeInsets.all(4),
                child: OutlinedButton.icon(
                  onPressed: rv.zatvoreno ? null : () => _odaberiVrijeme(rv, true),
                  icon: const Icon(Icons.schedule, size: 16),
                  label: Text(Fmt.minute(rv.otvaraMinuta)),
                ),
              ),
              Padding(
                padding: const EdgeInsets.all(4),
                child: OutlinedButton.icon(
                  onPressed: rv.zatvoreno ? null : () => _odaberiVrijeme(rv, false),
                  icon: const Icon(Icons.schedule, size: 16),
                  label: Text(Fmt.minute(rv.zatvaraMinuta)),
                ),
              ),
              Checkbox(value: rv.zatvoreno, onChanged: (v) => setState(() => rv.zatvoreno = v ?? false)),
            ]),
        ],
      ),
      const SizedBox(height: 24),
      Text('Pogodnosti', style: Theme.of(context).textTheme.titleMedium),
      if (_apiGreska?.fieldError('pogodnostIds') != null)
        Text(_apiGreska!.fieldError('pogodnostIds')!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
      const SizedBox(height: 8),
      if (_pogodnosti.isEmpty) const Text('Nema unesenih pogodnosti (dodajte ih u referentnim podacima).'),
      Wrap(
        spacing: 8,
        runSpacing: 4,
        children: _pogodnosti
            .map((p) => FilterChip(
                  label: Text(p.naziv),
                  selected: _odabranePogodnosti.contains(p.id),
                  onSelected: (s) => setState(() => s ? _odabranePogodnosti.add(p.id) : _odabranePogodnosti.remove(p.id)),
                ))
            .toList(),
      ),
    ]);
  }

  Widget _galerija() {
    final kafic = _kafic!;
    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      const SizedBox(height: 16),
      Row(children: [
        Text('Galerija', style: Theme.of(context).textTheme.titleMedium),
        const Spacer(),
        TextButton.icon(
          icon: const Icon(Icons.add_photo_alternate_outlined),
          label: const Text('Dodaj sliku u galeriju'),
          onPressed: () async {
            final bytes = await odaberiSliku(context);
            if (bytes == null) return;
            try {
              await _service.dodajGalerijaSliku(kafic.id, bytes);
              final osvjezen = await _service.getById(kafic.id);
              if (!mounted) return;
              setState(() => _kafic = osvjezen);
              prikaziPoruku(context, 'Slika je dodana u galeriju.');
            } on ApiException catch (e) {
              if (mounted) prikaziPoruku(context, e.message, greska: true);
            }
          },
        ),
      ]),
      const SizedBox(height: 8),
      if (kafic.galerijaIds.isEmpty) const Text('Galerija je prazna.'),
      Wrap(spacing: 8, runSpacing: 8, children: [
        for (final slikaId in kafic.galerijaIds)
          Stack(children: [
            ApiImage(url: _service.galerijaUrl(kafic.id, slikaId), width: 120, height: 80),
            Positioned(
              right: 0,
              top: 0,
              child: IconButton.filledTonal(
                tooltip: 'Ukloni sliku',
                iconSize: 16,
                icon: const Icon(Icons.close),
                onPressed: () async {
                  if (!await potvrdi(context, naslov: 'Uklanjanje slike', poruka: 'Ukloniti sliku iz galerije?', potvrdaTekst: 'Ukloni', opasno: true)) {
                    return;
                  }
                  try {
                    await _service.obrisiGalerijaSliku(kafic.id, slikaId);
                    final osvjezen = await _service.getById(kafic.id);
                    if (!mounted) return;
                    setState(() => _kafic = osvjezen);
                    prikaziPoruku(context, 'Slika je uklonjena iz galerije.');
                  } on ApiException catch (e) {
                    if (mounted) prikaziPoruku(context, e.message, greska: true);
                  }
                },
              ),
            ),
          ]),
      ]),
    ]);
  }
}

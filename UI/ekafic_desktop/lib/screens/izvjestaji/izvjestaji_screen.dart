import 'dart:typed_data';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:printing/printing.dart';

import '../../widgets/desktop_page.dart';
import 'pdf_izvjestaj.dart';

enum _VrstaIzvjestaja {
  zauzetost('Zauzetost kafića', 'Broj rezervacija, broj gostiju i popunjenost stolova po kafiću', 'zauzetost'),
  statusi('Rezervacije po statusu', 'Na čekanju, potvrđene, odbijene, otkazane, završene', 'rezervacije_po_statusu'),
  ocjene('Najbolje ocijenjeni kafići', 'Prosječne ocjene i broj recenzija', 'ocjene_kafica');

  const _VrstaIzvjestaja(this.naziv, this.opis, this.datoteka);
  final String naziv;
  final String opis;
  final String datoteka;
}

class IzvjestajiScreen extends StatefulWidget {
  const IzvjestajiScreen({super.key});

  @override
  State<IzvjestajiScreen> createState() => _IzvjestajiScreenState();
}

class _IzvjestajiScreenState extends State<IzvjestajiScreen> {
  final _service = IzvjestajService();
  _VrstaIzvjestaja _vrsta = _VrstaIzvjestaja.zauzetost;
  DateTime _od = DateTime(DateTime.now().year, DateTime.now().month - 1, 1);
  DateTime _do = DateTime.now();
  int? _gradId;
  List<Grad> _gradovi = [];
  IzvjestajTabela? _tabela;
  bool _ucitava = false;
  String? _greska;

  @override
  void initState() {
    super.initState();
    _ucitajGradove();
  }

  Future<void> _ucitajGradove() async {
    try {
      final gradovi = await GradService().getAll();
      if (mounted) setState(() => _gradovi = gradovi);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = 'Lista gradova za filter nije učitana: ${e.message}');
    }
  }

  String? get _gradNaziv => _gradovi.where((g) => g.id == _gradId).firstOrNull?.naziv;

  Future<void> _generisi() async {
    if (_do.isBefore(_od)) {
      setState(() => _greska = 'Datum „do“ mora biti jednak ili nakon datuma „od“.');
      return;
    }
    setState(() {
      _ucitava = true;
      _greska = null;
    });
    try {
      final tabela = switch (_vrsta) {
        _VrstaIzvjestaja.zauzetost => await _zauzetost(),
        _VrstaIzvjestaja.statusi => await _statusi(),
        _VrstaIzvjestaja.ocjene => await _ocjene(),
      };
      if (mounted) setState(() => _tabela = tabela);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _ucitava = false);
    }
  }

  Future<IzvjestajTabela> _zauzetost() async {
    final stavke = await _service.zauzetost(_od, _do, _gradId);
    return IzvjestajTabela(
      naslov: 'Izvještaj o zauzetosti kafića',
      zaglavlje: [
        'Kafić', 'Grad', 'Rezervacija', 'Gostiju', 'Prosj. gostiju', 'Rezervisano (h)', 'Bez rezervacije (h)', 'Kapacitet (h)',
        'Zauzetost'
      ],
      napomena: 'Zauzetost = (rezervisani sati + sati zauzetosti za goste bez rezervacije, koje evidentiraju radnici) / '
          'kapacitet stolova u radnom vremenu. Gosti se računaju iz potvrđenih i završenih rezervacija.',
      redovi: stavke
          .map((s) => [
                s.kaficNaziv,
                s.gradNaziv,
                '${s.brojRezervacija}',
                '${s.brojGostiju}',
                s.prosjecanBrojOsoba.toStringAsFixed(1),
                s.rezervisanihSati.toStringAsFixed(1),
                s.satiBezRezervacije.toStringAsFixed(1),
                s.kapacitetSati.toStringAsFixed(1),
                '${s.zauzetostProcenat.toStringAsFixed(1)} %',
              ])
          .toList(),
      graf: stavke.map((s) => (s.kaficNaziv, s.zauzetostProcenat)).toList(),
    );
  }

  Future<IzvjestajTabela> _statusi() async {
    final stavke = await _service.statusi(_od, _do, _gradId);
    final ukupno = [
      'UKUPNO',
      '${stavke.fold<int>(0, (a, s) => a + s.naCekanju)}',
      '${stavke.fold<int>(0, (a, s) => a + s.potvrdjene)}',
      '${stavke.fold<int>(0, (a, s) => a + s.odbijene)}',
      '${stavke.fold<int>(0, (a, s) => a + s.otkazane)}',
      '${stavke.fold<int>(0, (a, s) => a + s.zavrsene)}',
      '${stavke.fold<int>(0, (a, s) => a + s.ukupno)}',
    ];
    return IzvjestajTabela(
      naslov: 'Rezervacije po statusu',
      zaglavlje: ['Kafić', 'Na čekanju', 'Potvrđene', 'Odbijene', 'Otkazane', 'Završene', 'Ukupno'],
      redovi: [
        ...stavke.map((s) => [
              s.kaficNaziv,
              '${s.naCekanju}',
              '${s.potvrdjene}',
              '${s.odbijene}',
              '${s.otkazane}',
              '${s.zavrsene}',
              '${s.ukupno}',
            ]),
        if (stavke.isNotEmpty) ukupno,
      ],
    );
  }

  Future<IzvjestajTabela> _ocjene() async {
    final stavke = await _service.ocjene(_od, _do, _gradId);
    return IzvjestajTabela(
      naslov: 'Najbolje ocijenjeni kafići',
      zaglavlje: ['#', 'Kafić', 'Grad', 'Ukupna ocjena', 'Usluga', 'Atmosfera', 'Recenzija'],
      redovi: [
        for (var i = 0; i < stavke.length; i++)
          [
            '${i + 1}.',
            stavke[i].kaficNaziv,
            stavke[i].gradNaziv,
            stavke[i].prosjecnaOcjena.toStringAsFixed(2),
            stavke[i].prosjecnaUsluga.toStringAsFixed(2),
            stavke[i].prosjecnaAtmosfera.toStringAsFixed(2),
            '${stavke[i].brojRecenzija}',
          ],
      ],
    );
  }

  Future<Uint8List> _pdf() => PdfIzvjestaj.generisi(_tabela!, od: _od, doDatuma: _do, grad: _gradNaziv);

  String get _nazivDatoteke =>
      '${_vrsta.datoteka}_${_od.year}-${_od.month.toString().padLeft(2, '0')}-${_od.day.toString().padLeft(2, '0')}.pdf';

  Future<void> _preuzmi() async {
    try {
      final bytes = await _pdf();
      final sacuvano = await FilePicker.saveFile(
        dialogTitle: 'Sačuvaj izvještaj',
        fileName: _nazivDatoteke,
        bytes: bytes,
        mimeType: 'application/pdf',
        type: FileType.custom,
        allowedExtensions: ['pdf'],
      );
      if (sacuvano == null) return;
      if (mounted) prikaziPoruku(context, 'Izvještaj je sačuvan: ${sacuvano.toFilePath()}');
    } catch (e) {
      if (mounted) prikaziPoruku(context, 'Izvještaj nije moguće sačuvati: $e', greska: true);
    }
  }

  Future<void> _stampaj() async {
    try {
      final bytes = await _pdf();
      await Printing.layoutPdf(onLayout: (_) async => bytes, name: _nazivDatoteke);
    } catch (e) {
      if (mounted) prikaziPoruku(context, 'Štampanje nije uspjelo: $e', greska: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    return DesktopPage(
      title: 'Izvještaji',
      body: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
        SizedBox(width: 290, child: _parametri()),
        const SizedBox(width: 20),
        Expanded(child: _pregled()),
      ]),
    );
  }

  Widget _parametri() {
    return SingleChildScrollView(
      child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Text('Vrsta izvještaja', style: Theme.of(context).textTheme.titleSmall),
        const SizedBox(height: 8),
        RadioGroup<_VrstaIzvjestaja>(
          groupValue: _vrsta,
          onChanged: (v) => setState(() {
            _vrsta = v!;
            _tabela = null;
          }),
          child: Column(children: [
            for (final v in _VrstaIzvjestaja.values)
              Card(
                color: v == _vrsta ? Theme.of(context).colorScheme.secondaryContainer : null,
                child: RadioListTile<_VrstaIzvjestaja>(
                  value: v,
                  title: Text(v.naziv),
                  subtitle: Text(v.opis),
                ),
              ),
          ]),
        ),
        const SizedBox(height: 16),
        DatumPickerButton(label: 'Od', value: _od, obrisiv: false, onChanged: (d) => setState(() => _od = d ?? _od)),
        const SizedBox(height: 8),
        DatumPickerButton(label: 'Do', value: _do, obrisiv: false, onChanged: (d) => setState(() => _do = d ?? _do)),
        const SizedBox(height: 16),
        DropdownButtonFormField<int?>(
          initialValue: _gradId,
          decoration: const InputDecoration(labelText: 'Grad'),
          items: [
            const DropdownMenuItem(value: null, child: Text('Svi gradovi')),
            ..._gradovi.map((g) => DropdownMenuItem(value: g.id, child: Text(g.naziv))),
          ],
          onChanged: (v) => setState(() => _gradId = v),
        ),
        const SizedBox(height: 16),
        FilledButton.icon(
          onPressed: _ucitava ? null : _generisi,
          icon: const Icon(Icons.play_arrow),
          label: const Text('Generiši izvještaj'),
        ),
        ErrorBanner(_greska),
      ]),
    );
  }

  Widget _pregled() {
    final scheme = Theme.of(context).colorScheme;
    if (_ucitava) return const Center(child: CircularProgressIndicator());
    if (_tabela == null) {
      return const EmptyState(text: 'Odaberite vrstu izvještaja i period, pa kliknite „Generiši izvještaj“.', icon: Icons.description_outlined);
    }
    final t = _tabela!;

    return Card(
      child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
          color: scheme.surfaceContainerHigh,
          child: Row(children: [
            Expanded(child: Text('Pregled: $_nazivDatoteke', style: const TextStyle(fontWeight: FontWeight.w600))),
            OutlinedButton.icon(onPressed: _stampaj, icon: const Icon(Icons.print_outlined), label: const Text('Štampaj')),
            const SizedBox(width: 8),
            FilledButton.icon(onPressed: _preuzmi, icon: const Icon(Icons.download), label: const Text('Preuzmi PDF')),
          ]),
        ),
        Expanded(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(20),
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text(t.naslov, style: Theme.of(context).textTheme.titleLarge),
              Text('Period: ${Fmt.datum(_od)} – ${Fmt.datum(_do)} · ${_gradNaziv ?? 'Svi gradovi'}',
                  style: TextStyle(color: scheme.onSurfaceVariant)),
              const SizedBox(height: 16),
              if (t.graf != null)
                for (final (naziv, vrijednost) in t.graf!.take(10))
                  Padding(
                    padding: const EdgeInsets.only(bottom: 6),
                    child: Row(children: [
                      SizedBox(width: 200, child: Text(naziv, overflow: TextOverflow.ellipsis)),
                      Expanded(
                        child: LinearProgressIndicator(value: (vrijednost / 100).clamp(0.0, 1.0), minHeight: 12, borderRadius: BorderRadius.circular(4)),
                      ),
                      SizedBox(width: 70, child: Text(' ${vrijednost.toStringAsFixed(1)} %')),
                    ]),
                  ),
              const SizedBox(height: 16),
              if (t.redovi.isEmpty)
                const Text('Nema podataka za odabrani period.')
              else
                // Tekst ćelija ostaje u jednom redu; ako kolone ne stanu, tabela se pomjera horizontalno.
                LayoutBuilder(
                  builder: (context, constraints) => SingleChildScrollView(
                    scrollDirection: Axis.horizontal,
                    child: ConstrainedBox(
                      constraints: BoxConstraints(minWidth: constraints.maxWidth),
                      child: DataTable(
                        headingRowColor: WidgetStatePropertyAll(scheme.surfaceContainerHigh),
                        columnSpacing: 20,
                        horizontalMargin: 12,
                        columns: t.zaglavlje.map((z) => DataColumn(label: Text(z, softWrap: false))).toList(),
                        rows: t.redovi
                            .map((r) => DataRow(cells: r.map((c) => DataCell(Text(c, softWrap: false))).toList()))
                            .toList(),
                      ),
                    ),
                  ),
                ),
              if (t.napomena != null)
                Padding(
                  padding: const EdgeInsets.only(top: 10),
                  child: Text(t.napomena!, style: TextStyle(color: scheme.onSurfaceVariant, fontSize: 12)),
                ),
            ]),
          ),
        ),
      ]),
    );
  }
}

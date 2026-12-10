import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/desktop_page.dart';
import 'kafic_form_screen.dart';

class KaficiListScreen extends StatefulWidget {
  const KaficiListScreen({super.key});

  @override
  State<KaficiListScreen> createState() => _KaficiListScreenState();
}

class _KaficiListScreenState extends State<KaficiListScreen> {
  final _service = KaficService();
  List<Grad> _gradovi = [];
  List<ReferentniPodatak> _pogodnosti = [];
  PagedResult<KaficListItem>? _rezultat;
  String? _greska;
  String? _greskaFiltera;
  bool _ucitava = false;
  int _verzijaSlika = DateTime.now().millisecondsSinceEpoch;

  String _tekst = '';
  int? _gradId;
  int? _pogodnostId;
  bool? _aktivan;
  int _page = 1;
  Timer? _debounce;

  @override
  void initState() {
    super.initState();
    _ucitajFiltere();
    _ucitaj();
  }

  /// Gradovi i pogodnosti za filtere (i preduslov za dodavanje kafića) učitavaju se paralelno.
  Future<void> _ucitajFiltere() async {
    try {
      final rezultati = await Future.wait<Object>([GradService().getAll(), ReferentniService.pogodnosti.getAll()]);
      if (!mounted) return;
      setState(() {
        _gradovi = rezultati[0] as List<Grad>;
        _pogodnosti = rezultati[1] as List<ReferentniPodatak>;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greskaFiltera = 'Gradovi i pogodnosti nisu učitani: ${e.message}');
    }
  }

  @override
  void dispose() {
    _debounce?.cancel();
    super.dispose();
  }

  Future<void> _ucitaj() async {
    setState(() => _ucitava = true);
    try {
      final r = await _service.getPage(
          tekst: _tekst, gradId: _gradId, pogodnostId: _pogodnostId, aktivan: _aktivan, najnovijiPrvo: true, page: _page);
      if (!mounted) return;
      setState(() {
        _rezultat = r;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _ucitava = false);
    }
  }

  void _filter(VoidCallback promjena) {
    setState(() {
      promjena();
      _page = 1;
    });
    _ucitaj();
  }

  Future<void> _otvoriFormu([int? id]) async {
    final sacuvano = await Navigator.of(context).push<bool>(MaterialPageRoute(builder: (_) => KaficFormScreen(kaficId: id)));
    if (sacuvano == true) {
      setState(() => _verzijaSlika = DateTime.now().millisecondsSinceEpoch);
      if (id == null) _page = 1;
      _ucitaj();
    }
  }

  Future<void> _obrisi(KaficListItem k) async {
    final ok = await potvrdi(context,
        naslov: 'Brisanje kafića', poruka: 'Obrisati kafić „${k.naziv}“ zajedno sa stolovima? Ova akcija se ne može poništiti.',
        potvrdaTekst: 'Obriši', opasno: true);
    if (!ok) return;
    try {
      await _service.delete(k.id);
      if (mounted) prikaziPoruku(context, 'Kafić „${k.naziv}“ je obrisan.');
      _ucitaj();
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    return DesktopPage(
      title: 'Kafići',
      actions: [
        SearchField(
          hint: 'Pretraga po nazivu ili adresi...',
          onChanged: (v) {
            _debounce?.cancel();
            _debounce = Timer(const Duration(milliseconds: 400), () => _filter(() => _tekst = v));
          },
        ),
      ],
      body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Row(children: [
          SizedBox(
            width: 180,
            child: DropdownButtonFormField<int?>(
              initialValue: _gradId,
              decoration: const InputDecoration(labelText: 'Grad'),
              items: [
                const DropdownMenuItem(value: null, child: Text('Svi gradovi')),
                ..._gradovi.map((g) => DropdownMenuItem(value: g.id, child: Text(g.naziv))),
              ],
              onChanged: (v) => _filter(() => _gradId = v),
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 220,
            child: DropdownButtonFormField<int?>(
              initialValue: _pogodnostId,
              decoration: const InputDecoration(labelText: 'Pogodnost'),
              items: [
                const DropdownMenuItem(value: null, child: Text('Sve pogodnosti')),
                ..._pogodnosti.map((p) => DropdownMenuItem(value: p.id, child: Text(p.naziv))),
              ],
              onChanged: (v) => _filter(() => _pogodnostId = v),
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 160,
            child: DropdownButtonFormField<bool?>(
              initialValue: _aktivan,
              decoration: const InputDecoration(labelText: 'Status'),
              items: const [
                DropdownMenuItem(value: null, child: Text('Svi')),
                DropdownMenuItem(value: true, child: Text('Aktivni')),
                DropdownMenuItem(value: false, child: Text('Neaktivni')),
              ],
              onChanged: (v) => _filter(() => _aktivan = v),
            ),
          ),
          const Spacer(),
          Tooltip(
            message: _gradovi.isEmpty ? 'Prvo dodajte barem jedan grad u referentnim podacima.' : 'Dodaj novi kafić',
            child: FilledButton.icon(
              onPressed: _gradovi.isEmpty ? null : () => _otvoriFormu(),
              icon: const Icon(Icons.add),
              label: const Text('Dodaj kafić'),
            ),
          ),
        ]),
        const SizedBox(height: 12),
        ErrorBanner(_greskaFiltera),
        ErrorBanner(_greska),
        if (_ucitava) const LinearProgressIndicator(),
        Expanded(child: _tabela()),
        if (_rezultat != null)
          Pager(
            page: _rezultat!.page,
            pageSize: _rezultat!.pageSize,
            totalCount: _rezultat!.totalCount,
            onPage: (p) {
              setState(() => _page = p);
              _ucitaj();
            },
          ),
      ]),
    );
  }

  Widget _tabela() {
    final items = _rezultat?.items ?? [];
    if (_rezultat != null && items.isEmpty) {
      return const EmptyState(text: 'Nema kafića za odabrane filtere.', icon: Icons.local_cafe_outlined);
    }

    return SingleChildScrollView(
      child: SizedBox(
        width: double.infinity,
        child: DataTable(
          dataRowMinHeight: 56,
          dataRowMaxHeight: 64,
          headingRowColor: WidgetStatePropertyAll(Theme.of(context).colorScheme.surfaceContainerHigh),
          columns: const [
            DataColumn(label: Text('Naziv')),
            DataColumn(label: Text('Grad')),
            DataColumn(label: Text('Adresa')),
            DataColumn(label: Text('Ocjena')),
            DataColumn(label: Text('Stolova'), numeric: true),
            DataColumn(label: Text('Status')),
            DataColumn(label: Text('Akcije')),
          ],
          rows: items.map((k) {
            final brisanjeRazlog = k.brojRezervacija > 0
                ? 'Brisanje nije moguće: kafić ima ${k.brojRezervacija} rezervacija. Umjesto toga ga deaktivirajte.'
                : k.brojRadnika > 0
                    ? 'Brisanje nije moguće: u kafiću radi ${k.brojRadnika} radnik(a). Prvo im promijenite kafić u sekciji Korisnici.'
                    : null;
            return DataRow(cells: [
              DataCell(Row(children: [
                ApiImage(url: k.imaSliku ? _service.slikaUrl(k.id, version: _verzijaSlika) : null, width: 56, height: 40, borderRadius: 6),
                const SizedBox(width: 10),
                Text(k.naziv, style: const TextStyle(fontWeight: FontWeight.w600)),
              ])),
              DataCell(Text(k.gradNaziv)),
              DataCell(Text(k.adresa)),
              DataCell(Row(children: [
                const Icon(Icons.star, size: 16, color: Colors.amber),
                const SizedBox(width: 4),
                Text('${Fmt.ocjena(k.prosjecnaOcjena)} (${k.brojRecenzija})'),
              ])),
              DataCell(Text('${k.brojStolova}')),
              DataCell(Chip(
                label: Text(k.aktivan ? 'Aktivan' : 'Neaktivan'),
                visualDensity: VisualDensity.compact,
                backgroundColor: k.aktivan ? null : Theme.of(context).colorScheme.surfaceContainerHighest,
              )),
              DataCell(Row(children: [
                IconButton(tooltip: 'Uredi', icon: const Icon(Icons.edit_outlined), onPressed: () => _otvoriFormu(k.id)),
                Tooltip(
                  message: brisanjeRazlog ?? 'Obriši',
                  child: IconButton(
                    icon: const Icon(Icons.delete_outline),
                    onPressed: brisanjeRazlog == null ? () => _obrisi(k) : null,
                  ),
                ),
              ])),
            ]);
          }).toList(),
        ),
      ),
    );
  }
}

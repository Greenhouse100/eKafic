import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../../providers/zahtjevi_provider.dart';
import '../../widgets/desktop_page.dart';
import 'rezervacija_detail_screen.dart';

class RezervacijeListScreen extends StatefulWidget {
  const RezervacijeListScreen({super.key});

  @override
  State<RezervacijeListScreen> createState() => _RezervacijeListScreenState();
}

class _RezervacijeListScreenState extends State<RezervacijeListScreen> {
  final _service = RezervacijaService();
  final _kaficService = KaficService();

  List<KaficListItem> _kafici = [];
  RezervacijeStranica? _rezultat;
  String? _greska;
  String? _greskaFiltera;
  bool _ucitava = false;

  String _tekst = '';
  int? _kaficId;
  StatusRezervacije? _status;
  DateTime? _datumOd;
  DateTime? _datumDo;
  int _page = 1;
  Timer? _debounce;

  /// Verzija broja zahtjeva na čekanju za koju je lista učitana (nova verzija = novi zahtjevi).
  late int _verzijaZahtjeva;

  @override
  void initState() {
    super.initState();
    _verzijaZahtjeva = context.read<ZahtjeviProvider>().verzija;
    _ucitajKafice();
    _ucitaj();
  }

  @override
  void dispose() {
    _debounce?.cancel();
    super.dispose();
  }

  Future<void> _ucitajKafice() async {
    try {
      final kafici = await _kaficService.getAll();
      if (mounted) setState(() => _kafici = kafici);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greskaFiltera = 'Lista kafića za filter nije učitana: ${e.message}');
    }
  }

  Future<void> _ucitaj() async {
    setState(() => _ucitava = true);
    try {
      final r = await _service.getPage(
          tekst: _tekst, kaficId: _kaficId, status: _status, datumOd: _datumOd, datumDo: _datumDo, page: _page);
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

  Future<void> _otvori(Rezervacija r) async {
    await Navigator.of(context).push(MaterialPageRoute(builder: (_) => RezervacijaDetailScreen(id: r.id)));
    if (!mounted) return;
    context.read<ZahtjeviProvider>().osvjezi();
    _ucitaj();
  }

  @override
  Widget build(BuildContext context) {
    // Novi zahtjevi (otkriveni automatskim osvježavanjem) odmah se prikazuju u listi.
    final verzija = context.watch<ZahtjeviProvider>().verzija;
    if (verzija != _verzijaZahtjeva) {
      _verzijaZahtjeva = verzija;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _ucitaj();
      });
    }

    return DesktopPage(
      title: 'Rezervacije',
      actions: [
        SearchField(
          hint: 'Pretraga po korisniku ili šifri...',
          onChanged: (v) {
            _debounce?.cancel();
            _debounce = Timer(const Duration(milliseconds: 400), () => _filter(() => _tekst = v));
          },
        ),
      ],
      body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Wrap(spacing: 12, runSpacing: 12, crossAxisAlignment: WrapCrossAlignment.center, children: [
          SizedBox(
            width: 230,
            child: DropdownButtonFormField<int?>(
              initialValue: _kaficId,
              decoration: const InputDecoration(labelText: 'Kafić'),
              items: [
                const DropdownMenuItem(value: null, child: Text('Svi kafići')),
                ..._kafici.map((k) => DropdownMenuItem(value: k.id, child: Text(k.naziv, overflow: TextOverflow.ellipsis))),
              ],
              onChanged: (v) => _filter(() => _kaficId = v),
            ),
          ),
          SizedBox(
            width: 180,
            child: DropdownButtonFormField<StatusRezervacije?>(
              initialValue: _status,
              decoration: const InputDecoration(labelText: 'Status'),
              items: [
                const DropdownMenuItem(value: null, child: Text('Svi statusi')),
                ...StatusRezervacije.values.map((s) => DropdownMenuItem(value: s, child: Text(s.naziv))),
              ],
              onChanged: (v) => _filter(() => _status = v),
            ),
          ),
          DatumPickerButton(label: 'Od', value: _datumOd, onChanged: (d) => _filter(() => _datumOd = d)),
          DatumPickerButton(label: 'Do', value: _datumDo, onChanged: (d) => _filter(() => _datumDo = d)),
        ]),
        const SizedBox(height: 12),
        ErrorBanner(_greskaFiltera),
        ErrorBanner(_greska),
        if (_rezultat != null) _sazetak(_rezultat!),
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

  /// Broj rezervacija i ukupan broj gostiju za odabrane filtere (npr. potvrđene rezervacije za sutra).
  Widget _sazetak(RezervacijeStranica r) {
    final scheme = Theme.of(context).colorScheme;
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(children: [
        Icon(Icons.event_note_outlined, size: 18, color: scheme.onSurfaceVariant),
        const SizedBox(width: 6),
        Text('Rezervacija: ${r.totalCount}'),
        const SizedBox(width: 20),
        Icon(Icons.groups_outlined, size: 20, color: scheme.primary),
        const SizedBox(width: 6),
        Text('Ukupno gostiju: ${r.ukupnoGostiju}', style: const TextStyle(fontWeight: FontWeight.w600)),
        const SizedBox(width: 12),
        Text('(za sve rezervacije koje odgovaraju filterima)', style: TextStyle(color: scheme.onSurfaceVariant, fontSize: 12)),
      ]),
    );
  }

  Widget _tabela() {
    final items = _rezultat?.items ?? [];
    if (_rezultat != null && items.isEmpty) {
      return const EmptyState(text: 'Nema rezervacija za odabrane filtere.', icon: Icons.event_busy);
    }

    return SingleChildScrollView(
      child: SizedBox(
        width: double.infinity,
        child: DataTable(
          showCheckboxColumn: false,
          headingRowColor: WidgetStatePropertyAll(Theme.of(context).colorScheme.surfaceContainerHigh),
          columns: const [
            DataColumn(label: Text('Šifra')),
            DataColumn(label: Text('Korisnik')),
            DataColumn(label: Text('Kafić')),
            DataColumn(label: Text('Sto')),
            DataColumn(label: Text('Datum')),
            DataColumn(label: Text('Vrijeme')),
            DataColumn(label: Text('Gostiju'), numeric: true),
            DataColumn(label: Text('Status')),
            DataColumn(label: Text('')),
          ],
          rows: items
              .map((r) => DataRow(
                    onSelectChanged: (_) => _otvori(r),
                    cells: [
                      DataCell(Text(r.sifra)),
                      DataCell(Text(r.korisnikImePrezime)),
                      DataCell(Row(children: [
                        ApiImage(
                          url: r.kaficImaSliku ? _kaficService.slikaUrl(r.kaficId) : null,
                          width: 40,
                          height: 30,
                          borderRadius: 4,
                        ),
                        const SizedBox(width: 8),
                        Flexible(child: Text(r.kaficNaziv, overflow: TextOverflow.ellipsis)),
                      ])),
                      DataCell(Text('${r.stoOznaka} · ${r.zonaNaziv}')),
                      DataCell(Text(Fmt.datum(r.pocetak))),
                      DataCell(Text(Fmt.termin(r.pocetak, r.kraj))),
                      DataCell(Text('${r.brojOsoba}')),
                      DataCell(StatusBadge(r.status)),
                      DataCell(TextButton(onPressed: () => _otvori(r), child: const Text('Pregledaj ›'))),
                    ],
                  ))
              .toList(),
        ),
      ),
    );
  }
}

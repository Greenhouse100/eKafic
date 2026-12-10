import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/desktop_page.dart';

/// Upravljanje modelom sistema preporuke (Matrix Factorization): aktivni model sa metrikama evaluacije,
/// ručno pokretanje treniranja i historija svih treniranja.
class PreporukeModelScreen extends StatefulWidget {
  const PreporukeModelScreen({super.key});

  @override
  State<PreporukeModelScreen> createState() => _PreporukeModelScreenState();
}

class _PreporukeModelScreenState extends State<PreporukeModelScreen> {
  final _service = PreporukaService();
  PagedResult<PreporukaModel>? _rezultat;
  PreporukaModel? _aktivni;
  String? _greska;
  bool _trenira = false;
  int _page = 1;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final r = await _service.modeli(page: _page);
      // Aktivni model je uvijek najnoviji, pa je na prvoj stranici historije.
      final aktivni = _page == 1 ? r.items.where((m) => m.aktivan).firstOrNull : _aktivni;
      if (!mounted) return;
      setState(() {
        _rezultat = r;
        _aktivni = aktivni;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _treniraj() async {
    final ok = await potvrdi(context,
        naslov: 'Treniranje modela',
        poruka: 'Istrenirati novi model preporuke na trenutnim rezervacijama, ocjenama, omiljenim i pregledanim kafićima? '
            'Novi model odmah zamjenjuje postojeći.',
        potvrdaTekst: 'Treniraj');
    if (!ok) return;

    setState(() => _trenira = true);
    try {
      final model = await _service.treniraj();
      if (!mounted) return;
      prikaziPoruku(context,
          'Model #${model.id} je istreniran na ${model.brojInterakcija} interakcija (RMSE ${model.rmse.toStringAsFixed(3)}) i sada je aktivan.');
      _page = 1;
      await _ucitaj();
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    } finally {
      if (mounted) setState(() => _trenira = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return DesktopPage(
      title: 'Sistem preporuke',
      actions: [
        FilledButton.icon(
          onPressed: _trenira ? null : _treniraj,
          icon: _trenira
              ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
              : const Icon(Icons.model_training),
          label: Text(_trenira ? 'Treniranje u toku...' : 'Treniraj model ponovo'),
        ),
      ],
      body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        ErrorBanner(_greska),
        _opis(),
        const SizedBox(height: 16),
        if (_aktivni != null) _aktivniModel(_aktivni!),
        if (_rezultat != null && _aktivni == null && _page == 1)
          const EmptyState(text: 'Model još nije istreniran. Pokrenite treniranje dugmetom gore desno.', icon: Icons.model_training),
        const SizedBox(height: 16),
        Text('Historija treniranja', style: Theme.of(context).textTheme.titleMedium),
        const SizedBox(height: 8),
        Expanded(child: _historija()),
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

  Widget _opis() {
    final muted = TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant);
    return Text(
      'Preporuke daje model mašinskog učenja Matrix Factorization (kolaborativno filtriranje). Iz rezervacija, recenzija, '
      'omiljenih i pregledanih kafića gradi se matrica ocjena korisnik × kafić, a model uči skrivene faktore ukusa i predviđa '
      'ocjenu koju bi korisnik dao svakom kafiću, pa i onima u kojima još nije bio. Model se automatski ponovo trenira svakih '
      '6 sati; tačnost se mjeri na 20 % interakcija koje model nije vidio pri treniranju.',
      style: muted,
    );
  }

  Widget _aktivniModel(PreporukaModel m) {
    final scheme = Theme.of(context).colorScheme;
    Widget metrika(String naziv, String vrijednost, String opis) => Expanded(
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8),
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text(naziv, style: TextStyle(color: scheme.onSurfaceVariant)),
              Text(vrijednost, style: Theme.of(context).textTheme.headlineSmall?.copyWith(fontWeight: FontWeight.w600)),
              Text(opis, style: TextStyle(fontSize: 12, color: scheme.onSurfaceVariant)),
            ]),
          ),
        );

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Row(children: [
            Icon(Icons.check_circle, color: scheme.primary),
            const SizedBox(width: 8),
            Text('Aktivni model #${m.id}', style: Theme.of(context).textTheme.titleMedium),
            const Spacer(),
            Text('Istreniran ${Fmt.datumVrijeme(m.datumTreniranja)} · ${m.pokrenuo}', style: TextStyle(color: scheme.onSurfaceVariant)),
          ]),
          const SizedBox(height: 16),
          Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
            metrika('Interakcije', '${m.brojInterakcija}', '${m.brojKorisnika} korisnika × ${m.brojKafica} kafića'),
            metrika('RMSE', m.rmse.toStringAsFixed(3), 'prosječna greška ocjene (1–5★)'),
            metrika('MAE', m.mae.toStringAsFixed(3), 'prosječno odstupanje ocjene'),
            metrika('Poboljšanje', '${m.poboljsanjeProcenat.toStringAsFixed(1)} %',
                'u odnosu na predviđanje prosjekom (RMSE ${m.rmseProsjek.toStringAsFixed(3)})'),
            metrika('Parametri', '${m.brojFaktora} faktora', '${m.brojIteracija} iteracija · ${m.trajanjeMs} ms'),
          ]),
        ]),
      ),
    );
  }

  Widget _historija() {
    final items = _rezultat?.items ?? [];
    if (_rezultat == null) return const Center(child: CircularProgressIndicator());
    if (items.isEmpty) return const EmptyState(text: 'Još nema treniranih modela.', icon: Icons.history);

    return SingleChildScrollView(
      child: SizedBox(
        width: double.infinity,
        child: DataTable(
          headingRowColor: WidgetStatePropertyAll(Theme.of(context).colorScheme.surfaceContainerHigh),
          columns: const [
            DataColumn(label: Text('Model')),
            DataColumn(label: Text('Datum treniranja')),
            DataColumn(label: Text('Pokrenuo')),
            DataColumn(label: Text('Interakcije'), numeric: true),
            DataColumn(label: Text('RMSE'), numeric: true),
            DataColumn(label: Text('MAE'), numeric: true),
            DataColumn(label: Text('RMSE prosjeka'), numeric: true),
            DataColumn(label: Text('Status')),
          ],
          rows: items
              .map((m) => DataRow(cells: [
                    DataCell(Text('#${m.id}')),
                    DataCell(Text(Fmt.datumVrijeme(m.datumTreniranja))),
                    DataCell(Text(m.pokrenuo)),
                    DataCell(Text('${m.brojInterakcija}')),
                    DataCell(Text(m.rmse.toStringAsFixed(3))),
                    DataCell(Text(m.mae.toStringAsFixed(3))),
                    DataCell(Text(m.rmseProsjek.toStringAsFixed(3))),
                    DataCell(Text(m.aktivan ? 'Aktivan' : 'Zamijenjen')),
                  ]))
              .toList(),
        ),
      ),
    );
  }
}

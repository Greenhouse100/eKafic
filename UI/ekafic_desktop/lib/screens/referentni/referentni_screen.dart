import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/desktop_page.dart';

/// Opis jedne vrste referentnog podatka (naziv taba i operacije nad API-jem).
class _Vrsta {
  const _Vrsta({required this.naziv, required this.jednina, required this.opisKoristenja, this.service});

  final String naziv;
  final String jednina;
  final String opisKoristenja;
  final ReferentniService? service;

  bool get jeGrad => service == null;
}

const _vrste = [
  _Vrsta(naziv: 'Gradovi', jednina: 'grad', opisKoristenja: 'kafića i korisnika'),
  _Vrsta(naziv: 'Države', jednina: 'državu', opisKoristenja: 'gradova', service: ReferentniService.drzave),
  _Vrsta(naziv: 'Zone', jednina: 'zonu', opisKoristenja: 'stolova', service: ReferentniService.zone),
  _Vrsta(naziv: 'Oblici stola', jednina: 'oblik stola', opisKoristenja: 'stolova', service: ReferentniService.obliciStola),
  _Vrsta(naziv: 'Pogodnosti', jednina: 'pogodnost', opisKoristenja: 'kafića', service: ReferentniService.pogodnosti),
  _Vrsta(naziv: 'Razlozi otkazivanja', jednina: 'razlog', opisKoristenja: 'rezervacija', service: ReferentniService.razloziOtkazivanja),
];

/// Otvara dijalog za dodavanje grada iz druge forme (npr. forme kafića), bez napuštanja toka.
/// Vraća true ako je grad dodan.
Future<bool> otvoriDodavanjeGrada(BuildContext context) async {
  List<ReferentniPodatak> drzave;
  try {
    drzave = await ReferentniService.drzave.getAll();
  } on ApiException catch (e) {
    if (context.mounted) prikaziPoruku(context, e.message, greska: true);
    return false;
  }
  if (!context.mounted) return false;
  if (drzave.isEmpty) {
    prikaziPoruku(context, 'Prvo dodajte barem jednu državu u referentnim podacima.', greska: true);
    return false;
  }

  final sacuvano = await showDialog<bool>(
    context: context,
    builder: (_) => _ReferentniDialog(vrsta: _vrste.first, drzave: drzave),
  );
  if (sacuvano == true && context.mounted) prikaziPoruku(context, 'Grad je uspješno dodan i odabran.');
  return sacuvano == true;
}

class ReferentniScreen extends StatelessWidget {
  const ReferentniScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return DefaultTabController(
      length: _vrste.length,
      child: DesktopPage(
        title: 'Referentni podaci',
        body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
          TabBar(isScrollable: true, tabAlignment: TabAlignment.start, tabs: [for (final v in _vrste) Tab(text: v.naziv)]),
          const SizedBox(height: 16),
          Expanded(child: TabBarView(children: [for (final v in _vrste) _ReferentniTab(vrsta: v)])),
        ]),
      ),
    );
  }
}

class _ReferentniTab extends StatefulWidget {
  const _ReferentniTab({required this.vrsta});

  final _Vrsta vrsta;

  @override
  State<_ReferentniTab> createState() => _ReferentniTabState();
}

class _ReferentniTabState extends State<_ReferentniTab> with AutomaticKeepAliveClientMixin {
  final _gradService = GradService();
  PagedResult<ReferentniPodatak>? _rezultat;
  List<ReferentniPodatak> _drzave = [];
  String? _greska;
  String _tekst = '';
  int _page = 1;
  Timer? _debounce;

  @override
  bool get wantKeepAlive => true;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  @override
  void dispose() {
    _debounce?.cancel();
    super.dispose();
  }

  Future<void> _ucitaj() async {
    try {
      final PagedResult<ReferentniPodatak> r = widget.vrsta.jeGrad
          ? await _gradService.getPage(tekst: _tekst, najnovijiPrvo: true, page: _page)
          : await widget.vrsta.service!.getPage(tekst: _tekst, najnovijiPrvo: true, page: _page);
      if (!mounted) return;
      setState(() {
        _rezultat = r;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _uredi([ReferentniPodatak? zapis]) async {
    if (widget.vrsta.jeGrad) {
      // Države se učitavaju svaki put, kako bi bila ponuđena i država dodana u drugom tabu.
      try {
        _drzave = await ReferentniService.drzave.getAll();
      } on ApiException catch (e) {
        if (mounted) prikaziPoruku(context, e.message, greska: true);
        return;
      }
      if (!mounted) return;
      if (_drzave.isEmpty) {
        prikaziPoruku(context, 'Prvo dodajte barem jednu državu u tabu „Države“.', greska: true);
        return;
      }
    }

    final sacuvano = await showDialog<bool>(
      context: context,
      builder: (_) => _ReferentniDialog(vrsta: widget.vrsta, zapis: zapis, drzave: _drzave),
    );
    if (sacuvano == true) {
      if (mounted) prikaziPoruku(context, zapis == null ? 'Zapis je uspješno dodan.' : 'Promjene su sačuvane.');
      if (zapis == null) _page = 1;
      _ucitaj();
    }
  }

  Future<void> _obrisi(ReferentniPodatak zapis) async {
    if (!await potvrdi(context, naslov: 'Brisanje', poruka: 'Obrisati „${zapis.naziv}“?', potvrdaTekst: 'Obriši', opasno: true)) return;
    try {
      if (widget.vrsta.jeGrad) {
        await _gradService.delete(zapis.id);
      } else {
        await widget.vrsta.service!.delete(zapis.id);
      }
      if (mounted) prikaziPoruku(context, '„${zapis.naziv}“ je obrisan(a).');
      _ucitaj();
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    final items = _rezultat?.items ?? [];
    return Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
      Row(children: [
        SearchField(
          hint: 'Pretraga po nazivu...',
          onChanged: (v) {
            _debounce?.cancel();
            _debounce = Timer(const Duration(milliseconds: 400), () {
              setState(() {
                _tekst = v;
                _page = 1;
              });
              _ucitaj();
            });
          },
        ),
        const Spacer(),
        FilledButton.icon(onPressed: () => _uredi(), icon: const Icon(Icons.add), label: Text('Dodaj ${widget.vrsta.jednina}')),
      ]),
      const SizedBox(height: 12),
      ErrorBanner(_greska),
      Expanded(
        child: _rezultat != null && items.isEmpty
            ? const EmptyState(text: 'Nema zapisa.')
            : SingleChildScrollView(
                child: SizedBox(
                  width: double.infinity,
                  child: DataTable(
                    headingRowColor: WidgetStatePropertyAll(Theme.of(context).colorScheme.surfaceContainerHigh),
                    columns: [
                      const DataColumn(label: Text('Naziv')),
                      if (widget.vrsta.jeGrad) const DataColumn(label: Text('Država')),
                      DataColumn(label: Text('Koristi se u (${widget.vrsta.opisKoristenja})'), numeric: true),
                      const DataColumn(label: Text('Akcije')),
                    ],
                    rows: items.map((z) {
                      final razlog = z.brojKoristenja > 0
                          ? 'Brisanje nije moguće: zapis koristi ${z.brojKoristenja} ${widget.vrsta.opisKoristenja}.'
                          : null;
                      return DataRow(cells: [
                        DataCell(Text(z.naziv)),
                        if (widget.vrsta.jeGrad) DataCell(Text((z as Grad).drzavaNaziv)),
                        DataCell(Text('${z.brojKoristenja}')),
                        DataCell(Row(children: [
                          IconButton(tooltip: 'Uredi', icon: const Icon(Icons.edit_outlined), onPressed: () => _uredi(z)),
                          Tooltip(
                            message: razlog ?? 'Obriši',
                            child: IconButton(icon: const Icon(Icons.delete_outline), onPressed: razlog == null ? () => _obrisi(z) : null),
                          ),
                        ])),
                      ]);
                    }).toList(),
                  ),
                ),
              ),
      ),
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
    ]);
  }
}

class _ReferentniDialog extends StatefulWidget {
  const _ReferentniDialog({required this.vrsta, this.zapis, required this.drzave});

  final _Vrsta vrsta;
  final ReferentniPodatak? zapis;
  final List<ReferentniPodatak> drzave;

  @override
  State<_ReferentniDialog> createState() => _ReferentniDialogState();
}

class _ReferentniDialogState extends State<_ReferentniDialog> {
  final _formKey = GlobalKey<FormState>();
  late final _naziv = TextEditingController(text: widget.zapis?.naziv ?? '');
  late int? _drzavaId = widget.zapis is Grad ? (widget.zapis as Grad).drzavaId : null;
  ApiException? _greska;
  bool _cuva = false;

  @override
  void dispose() {
    _naziv.dispose();
    super.dispose();
  }

  Future<void> _sacuvaj() async {
    setState(() => _greska = null);
    if (!_formKey.currentState!.validate()) return;
    setState(() => _cuva = true);
    final naziv = _naziv.text.trim();
    try {
      final id = widget.zapis?.id;
      if (widget.vrsta.jeGrad) {
        final s = GradService();
        if (id == null) {
          await s.insert(naziv, _drzavaId!);
        } else {
          await s.update(id, naziv, _drzavaId!);
        }
      } else {
        final s = widget.vrsta.service!;
        if (id == null) {
          await s.insert(naziv);
        } else {
          await s.update(id, naziv);
        }
      }
      if (mounted) Navigator.pop(context, true);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e);
    } finally {
      if (mounted) setState(() => _cuva = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: Row(children: [
        Expanded(child: Text(widget.zapis == null ? 'Dodaj ${widget.vrsta.jednina}' : 'Uredi ${widget.vrsta.jednina}')),
        IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: () => Navigator.pop(context)),
      ]),
      content: SizedBox(
        width: 380,
        child: Form(
          key: _formKey,
          child: Column(mainAxisSize: MainAxisSize.min, children: [
            TextFormField(
              controller: _naziv,
              autofocus: true,
              decoration: InputDecoration(labelText: 'Naziv *', hintText: '2–50 znakova', errorText: _greska?.fieldError('naziv')),
              validator: Validators.duzina(2, 50, 'Naziv'),
            ),
            if (widget.vrsta.jeGrad) ...[
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _drzavaId,
                decoration: InputDecoration(labelText: 'Država *', errorText: _greska?.fieldError('drzavaId')),
                items: widget.drzave.map((d) => DropdownMenuItem(value: d.id, child: Text(d.naziv))).toList(),
                onChanged: (v) => setState(() => _drzavaId = v),
                validator: (v) => v == null ? 'Odaberite državu iz liste.' : null,
              ),
            ],
            if (_greska != null && _greska!.fieldErrors.isEmpty) ErrorBanner(_greska!.message),
          ]),
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(onPressed: _cuva ? null : _sacuvaj, child: const Text('Sačuvaj')),
      ],
    );
  }
}

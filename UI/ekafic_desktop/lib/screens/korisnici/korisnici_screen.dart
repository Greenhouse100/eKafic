import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/desktop_page.dart';

class KorisniciScreen extends StatefulWidget {
  const KorisniciScreen({super.key});

  @override
  State<KorisniciScreen> createState() => _KorisniciScreenState();
}

class _KorisniciScreenState extends State<KorisniciScreen> {
  final _service = KorisnikService();
  PagedResult<Korisnik>? _rezultat;
  String? _greska;
  String _tekst = '';
  bool? _aktivan;
  String? _uloga;
  int _page = 1;
  Timer? _debounce;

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
      final r = await _service.getPage(tekst: _tekst, aktivan: _aktivan, uloga: _uloga, page: _page);
      if (!mounted) return;
      setState(() {
        _rezultat = r;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  void _filter(VoidCallback promjena) {
    setState(() {
      promjena();
      _page = 1;
    });
    _ucitaj();
  }

  Future<void> _uredi(Korisnik k) async {
    final sacuvano = await showDialog<bool>(context: context, builder: (_) => KorisnikDialog(korisnik: k));
    if (sacuvano == true) {
      if (mounted) prikaziPoruku(context, 'Podaci korisnika ${k.imePrezime} su sačuvani.');
      _ucitaj();
    }
  }

  @override
  Widget build(BuildContext context) {
    final items = _rezultat?.items ?? [];
    return DesktopPage(
      title: 'Korisnici',
      actions: [
        SearchField(
          hint: 'Ime, prezime, e-mail ili korisničko ime...',
          width: 320,
          onChanged: (v) {
            _debounce?.cancel();
            _debounce = Timer(const Duration(milliseconds: 400), () => _filter(() => _tekst = v));
          },
        ),
      ],
      body: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
        Row(children: [
          SizedBox(
            width: 170,
            child: DropdownButtonFormField<bool?>(
              initialValue: _aktivan,
              decoration: const InputDecoration(labelText: 'Status naloga'),
              items: const [
                DropdownMenuItem(value: null, child: Text('Svi')),
                DropdownMenuItem(value: true, child: Text('Aktivni')),
                DropdownMenuItem(value: false, child: Text('Deaktivirani')),
              ],
              onChanged: (v) => _filter(() => _aktivan = v),
            ),
          ),
          const SizedBox(width: 12),
          SizedBox(
            width: 170,
            child: DropdownButtonFormField<String?>(
              initialValue: _uloga,
              decoration: const InputDecoration(labelText: 'Uloga'),
              items: const [
                DropdownMenuItem(value: null, child: Text('Sve uloge')),
                DropdownMenuItem(value: Uloge.korisnik, child: Text('Korisnik')),
                DropdownMenuItem(value: Uloge.radnik, child: Text('Radnik')),
                DropdownMenuItem(value: Uloge.admin, child: Text('Administrator')),
              ],
              onChanged: (v) => _filter(() => _uloga = v),
            ),
          ),
        ]),
        const SizedBox(height: 12),
        ErrorBanner(_greska),
        Expanded(
          child: _rezultat != null && items.isEmpty
              ? const EmptyState(text: 'Nema korisnika za odabrane filtere.', icon: Icons.person_search)
              : SingleChildScrollView(
                  child: SizedBox(
                    width: double.infinity,
                    child: DataTable(
                      headingRowColor: WidgetStatePropertyAll(Theme.of(context).colorScheme.surfaceContainerHigh),
                      columns: const [
                        DataColumn(label: Text('Ime i prezime')),
                        DataColumn(label: Text('Korisničko ime')),
                        DataColumn(label: Text('E-mail')),
                        DataColumn(label: Text('Grad')),
                        DataColumn(label: Text('Uloga')),
                        DataColumn(label: Text('Rezervacija'), numeric: true),
                        DataColumn(label: Text('Status')),
                        DataColumn(label: Text('')),
                      ],
                      rows: items
                          .map((k) => DataRow(cells: [
                                DataCell(Row(children: [
                                  ApiImage(
                                    url: k.imaSliku ? ApiClient.instance.imageUrl('/korisnici/${k.id}/slika') : null,
                                    width: 32,
                                    height: 32,
                                    borderRadius: 16,
                                    icon: Icons.person,
                                  ),
                                  const SizedBox(width: 8),
                                  Text(k.imePrezime),
                                ])),
                                DataCell(Text(k.korisnickoIme)),
                                DataCell(Text(k.email)),
                                DataCell(Text(k.gradNaziv ?? '–')),
                                DataCell(Text(k.isRadnik ? 'Radnik · ${k.kaficNaziv ?? ''}' : Uloge.naziv(k.uloga))),
                                DataCell(Text('${k.brojRezervacija}')),
                                DataCell(Text(k.aktivan ? 'Aktivan' : 'Deaktiviran')),
                                DataCell(IconButton(tooltip: 'Uredi', icon: const Icon(Icons.edit_outlined), onPressed: () => _uredi(k))),
                              ]))
                          .toList(),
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
      ]),
    );
  }
}

/// Administrator uređuje korisnika i dodjeljuje mu ulogu (za radnika i kafić u kojem radi).
/// Stara lozinka nije potrebna, a nova se unosi samo ako je uključena opcija "Izmijeni lozinku".
class KorisnikDialog extends StatefulWidget {
  const KorisnikDialog({super.key, required this.korisnik});

  final Korisnik korisnik;

  @override
  State<KorisnikDialog> createState() => _KorisnikDialogState();
}

class _KorisnikDialogState extends State<KorisnikDialog> {
  final _formKey = GlobalKey<FormState>();
  late final _ime = TextEditingController(text: widget.korisnik.ime);
  late final _prezime = TextEditingController(text: widget.korisnik.prezime);
  late final _email = TextEditingController(text: widget.korisnik.email);
  late final _telefon = TextEditingController(text: widget.korisnik.telefon ?? '');
  final _lozinka = TextEditingController();
  final _potvrda = TextEditingController();
  late int? _gradId = widget.korisnik.gradId;
  late bool _aktivan = widget.korisnik.aktivan;
  late String _uloga = widget.korisnik.uloga;
  late int? _kaficId = widget.korisnik.kaficId;
  bool _promjenaLozinke = false;
  List<Grad> _gradovi = [];
  List<KaficListItem> _kafici = [];
  ApiException? _greska;
  bool _cuva = false;

  String? _greskaUcitavanja;

  @override
  void initState() {
    super.initState();
    _ucitajListe();
  }

  /// Gradovi i kafići za padajuće liste učitavaju se paralelno.
  Future<void> _ucitajListe() async {
    try {
      final rezultati = await Future.wait<Object>([GradService().getAll(), KaficService().getAll()]);
      if (!mounted) return;
      setState(() {
        _gradovi = rezultati[0] as List<Grad>;
        _kafici = rezultati[1] as List<KaficListItem>;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greskaUcitavanja = 'Gradovi i kafići nisu učitani: ${e.message}');
    }
  }

  @override
  void dispose() {
    for (final c in [_ime, _prezime, _email, _telefon, _lozinka, _potvrda]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _sacuvaj() async {
    setState(() => _greska = null);
    if (!_formKey.currentState!.validate()) return;
    setState(() => _cuva = true);
    try {
      await KorisnikService().update(widget.korisnik.id, {
        'ime': _ime.text.trim(),
        'prezime': _prezime.text.trim(),
        'email': _email.text.trim(),
        'telefon': _telefon.text.trim().isEmpty ? null : _telefon.text.trim(),
        'gradId': _gradId,
        'aktivan': _aktivan,
        'uloga': _uloga,
        'kaficId': _uloga == Uloge.radnik ? _kaficId : null,
        'novaLozinka': _promjenaLozinke ? _lozinka.text : null,
        'novaLozinkaPotvrda': _promjenaLozinke ? _potvrda.text : null,
      });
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
        Expanded(child: Text('Uređivanje korisnika: ${widget.korisnik.korisnickoIme}')),
        IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: () => Navigator.pop(context)),
      ]),
      content: SizedBox(
        width: 460,
        child: Form(
          key: _formKey,
          child: SingleChildScrollView(
            child: Column(mainAxisSize: MainAxisSize.min, children: [
              ErrorBanner(_greskaUcitavanja),
              Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Expanded(
                  child: TextFormField(
                    controller: _ime,
                    decoration: InputDecoration(labelText: 'Ime *', errorText: _greska?.fieldError('ime')),
                    validator: Validators.duzina(2, 50, 'Ime'),
                  ),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: TextFormField(
                    controller: _prezime,
                    decoration: InputDecoration(labelText: 'Prezime *', errorText: _greska?.fieldError('prezime')),
                    validator: Validators.duzina(2, 50, 'Prezime'),
                  ),
                ),
              ]),
              const SizedBox(height: 12),
              TextFormField(
                controller: _email,
                decoration: InputDecoration(labelText: 'E-mail *', errorText: _greska?.fieldError('email')),
                validator: Validators.email,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _telefon,
                decoration: InputDecoration(labelText: 'Telefon', hintText: '+387 61 123 456', errorText: _greska?.fieldError('telefon')),
                validator: Validators.telefonOpcionalno,
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int?>(
                key: ValueKey('grad-${_gradovi.length}'),
                initialValue: _gradovi.any((g) => g.id == _gradId) ? _gradId : null,
                decoration: InputDecoration(labelText: 'Grad', errorText: _greska?.fieldError('gradId')),
                items: [
                  const DropdownMenuItem(value: null, child: Text('Nije odabran')),
                  ..._gradovi.map((g) => DropdownMenuItem(value: g.id, child: Text(g.naziv))),
                ],
                onChanged: (v) => setState(() => _gradId = v),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<String>(
                initialValue: _uloga,
                decoration: InputDecoration(labelText: 'Uloga *', errorText: _greska?.fieldError('uloga')),
                items: [
                  for (final u in [Uloge.korisnik, Uloge.radnik, Uloge.admin]) DropdownMenuItem(value: u, child: Text(Uloge.naziv(u))),
                ],
                onChanged: (v) => setState(() => _uloga = v ?? _uloga),
              ),
              if (_uloga == Uloge.radnik) ...[
                const SizedBox(height: 12),
                DropdownButtonFormField<int>(
                  key: ValueKey('kafic-${_kafici.length}'),
                  initialValue: _kafici.any((k) => k.id == _kaficId) ? _kaficId : null,
                  decoration: InputDecoration(labelText: 'Kafić u kojem radi *', errorText: _greska?.fieldError('kaficId')),
                  items: _kafici.map((k) => DropdownMenuItem(value: k.id, child: Text(k.naziv))).toList(),
                  onChanged: (v) => setState(() => _kaficId = v),
                  validator: (v) => v == null ? 'Odaberite kafić u kojem radnik radi.' : null,
                ),
                const SizedBox(height: 4),
                Text('Radnik u desktop aplikaciji vodi raspored i zauzetost stolova samo ovog kafića.',
                    style: TextStyle(fontSize: 12, color: Theme.of(context).colorScheme.onSurfaceVariant)),
              ],
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Nalog aktivan'),
                subtitle: const Text('Deaktivirani korisnik se ne može prijaviti.'),
                value: _aktivan,
                onChanged: (v) => setState(() => _aktivan = v),
              ),
              CheckboxListTile(
                contentPadding: EdgeInsets.zero,
                controlAffinity: ListTileControlAffinity.leading,
                title: const Text('Izmijeni lozinku'),
                value: _promjenaLozinke,
                onChanged: (v) => setState(() => _promjenaLozinke = v ?? false),
              ),
              if (_promjenaLozinke) ...[
                TextFormField(
                  controller: _lozinka,
                  obscureText: true,
                  decoration: InputDecoration(labelText: 'Nova lozinka *', errorText: _greska?.fieldError('novaLozinka')),
                  validator: Validators.lozinka,
                ),
                const SizedBox(height: 12),
                TextFormField(
                  controller: _potvrda,
                  obscureText: true,
                  decoration: InputDecoration(labelText: 'Potvrda nove lozinke *', errorText: _greska?.fieldError('novaLozinkaPotvrda')),
                  validator: Validators.potvrda(() => _lozinka.text),
                ),
              ],
              if (_greska != null && _greska!.fieldErrors.isEmpty) ErrorBanner(_greska!.message),
            ]),
          ),
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(onPressed: _cuva ? null : _sacuvaj, child: const Text('Sačuvaj')),
      ],
    );
  }
}

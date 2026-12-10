import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/desktop_page.dart';

class RezervacijaDetailScreen extends StatefulWidget {
  const RezervacijaDetailScreen({super.key, required this.id});

  final int id;

  @override
  State<RezervacijaDetailScreen> createState() => _RezervacijaDetailScreenState();
}

class _RezervacijaDetailScreenState extends State<RezervacijaDetailScreen> {
  final _service = RezervacijaService();
  RezervacijaDetail? _detail;
  String? _greska;
  bool _radi = false;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final d = await _service.getById(widget.id);
      if (!mounted) return;
      setState(() {
        _detail = d;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _izvrsi(Future<RezervacijaDetail> Function() akcija, String uspjeh) async {
    setState(() => _radi = true);
    try {
      final d = await akcija();
      if (!mounted) return;
      setState(() => _detail = d);
      prikaziPoruku(context, uspjeh);
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  Future<void> _potvrdi() async {
    if (await potvrdi(context, naslov: 'Potvrda rezervacije', poruka: 'Potvrditi rezervaciju? Korisnik će dobiti obavijest.')) {
      await _izvrsi(() => _service.potvrdi(widget.id), 'Rezervacija je potvrđena i korisnik je obaviješten.');
    }
  }

  Future<void> _zavrsi() async {
    if (await potvrdi(context, naslov: 'Završi rezervaciju', poruka: 'Označiti rezervaciju kao završenu? Korisnik će moći ostaviti recenziju.')) {
      await _izvrsi(() => _service.zavrsi(widget.id), 'Rezervacija je označena kao završena.');
    }
  }

  Future<void> _odbij() async {
    final razlog = await showDialog<String>(context: context, builder: (_) => const _OdbijanjeDialog());
    if (razlog != null) {
      await _izvrsi(() => _service.odbij(widget.id, razlog), 'Rezervacija je odbijena; korisnik je obaviješten o razlogu.');
    }
  }

  Future<void> _otkazi() async {
    final rezultat = await showDialog<(int, String?)>(context: context, builder: (_) => const _OtkazivanjeDialog());
    if (rezultat != null) {
      await _izvrsi(() => _service.otkazi(widget.id, rezultat.$1, rezultat.$2), 'Rezervacija je otkazana; korisnik je obaviješten.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final d = _detail;
    return DesktopPage(
      title: 'Detalji rezervacije',
      zatvori: true,
      body: d == null
          ? (_greska != null ? ErrorBanner(_greska) : const Center(child: CircularProgressIndicator()))
          : SingleChildScrollView(
              child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Expanded(flex: 3, child: _podaci(d)),
                const SizedBox(width: 20),
                Expanded(flex: 2, child: _historija(d)),
              ]),
            ),
    );
  }

  Widget _podaci(RezervacijaDetail d) {
    final r = d.rezervacija;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Row(children: [
            Expanded(child: Text('Rezervacija ${r.sifra}', style: Theme.of(context).textTheme.titleLarge)),
            StatusBadge(r.status),
          ]),
          const SizedBox(height: 16),
          InfoRow(icon: Icons.person_outline, label: 'Korisnik', value: '${r.korisnikImePrezime} · ${r.korisnikEmail}'),
          InfoRow(icon: Icons.local_cafe_outlined, label: 'Kafić', value: r.kaficNaziv),
          InfoRow(icon: Icons.table_restaurant_outlined, label: 'Sto', value: '${r.stoOznaka} · ${r.zonaNaziv} · ${r.brojMjestaStola} mjesta'),
          InfoRow(icon: Icons.calendar_today_outlined, label: 'Datum', value: Fmt.danDatum(r.pocetak)),
          InfoRow(icon: Icons.schedule, label: 'Vrijeme', value: Fmt.termin(r.pocetak, r.kraj)),
          InfoRow(icon: Icons.group_outlined, label: 'Broj gostiju', value: Fmt.brojGostiju(r.brojOsoba)),
          InfoRow(icon: Icons.notes, label: 'Napomena', value: r.napomena ?? '–'),
          InfoRow(icon: Icons.access_time, label: 'Kreirana', value: Fmt.datumVrijeme(r.datumKreiranja)),
          if (r.razlogOdbijanja != null) InfoRow(icon: Icons.block, label: 'Razlog odbijanja', value: r.razlogOdbijanja!),
          if (r.razlogOtkazivanja != null) InfoRow(icon: Icons.cancel_outlined, label: 'Razlog otkazivanja', value: r.razlogOtkazivanja!),
          const SizedBox(height: 20),
          Wrap(spacing: 10, runSpacing: 10, children: [
            _dugme(d.akcija(AkcijaRezervacije.potvrdi), 'Potvrdi', Icons.check, _potvrdi, primarno: true),
            _dugme(d.akcija(AkcijaRezervacije.odbij), 'Odbij', Icons.block, _odbij),
            _dugme(d.akcija(AkcijaRezervacije.zavrsi), 'Označi završenom', Icons.done_all, _zavrsi),
            _dugme(d.akcija(AkcijaRezervacije.otkazi), 'Otkaži', Icons.cancel_outlined, _otkazi),
          ]),
          const SizedBox(height: 8),
          ...d.akcije.where((a) => !a.dozvoljena && a.razlog != null).map((a) => a.razlog!).toSet().map((razlog) => Padding(
                padding: const EdgeInsets.only(top: 4),
                child: Text('• $razlog', style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant, fontSize: 12)),
              )),
        ]),
      ),
    );
  }

  /// Nedozvoljena akcija je onemogućena, a razlog se prikazuje kao tooltip i ispod dugmadi.
  Widget _dugme(AkcijaInfo info, String tekst, IconData ikona, VoidCallback onPressed, {bool primarno = false}) {
    final omoguceno = info.dozvoljena && !_radi;
    final dugme = primarno
        ? FilledButton.icon(onPressed: omoguceno ? onPressed : null, icon: Icon(ikona), label: Text(tekst))
        : OutlinedButton.icon(onPressed: omoguceno ? onPressed : null, icon: Icon(ikona), label: Text(tekst));
    return info.dozvoljena ? dugme : Tooltip(message: info.razlog ?? 'Akcija nije dostupna.', child: dugme);
  }

  Widget _historija(RezervacijaDetail d) {
    final muted = Theme.of(context).colorScheme.onSurfaceVariant;
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(20),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Text('Historija statusa (audit)', style: Theme.of(context).textTheme.titleMedium),
          const SizedBox(height: 12),
          for (final h in d.historija)
            Container(
              margin: const EdgeInsets.only(bottom: 12),
              padding: const EdgeInsets.only(left: 12),
              decoration: BoxDecoration(border: Border(left: BorderSide(color: Theme.of(context).colorScheme.outlineVariant, width: 2))),
              child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                Row(children: [StatusBadge(h.noviStatus), const SizedBox(width: 8), Text(Fmt.datumVrijeme(h.datum), style: TextStyle(color: muted))]),
                const SizedBox(height: 4),
                Text('${h.izvrsioImePrezime} (${h.izvrsioUloga})'),
                if (h.napomena != null) Text(h.napomena!, style: TextStyle(color: muted)),
              ]),
            ),
        ]),
      ),
    );
  }
}

class _OdbijanjeDialog extends StatefulWidget {
  const _OdbijanjeDialog();

  @override
  State<_OdbijanjeDialog> createState() => _OdbijanjeDialogState();
}

class _OdbijanjeDialogState extends State<_OdbijanjeDialog> {
  final _formKey = GlobalKey<FormState>();
  final _razlog = TextEditingController();

  @override
  void dispose() {
    _razlog.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Odbijanje rezervacije'),
      content: SizedBox(
        width: 420,
        child: Form(
          key: _formKey,
          child: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.start, children: [
            TextFormField(
              controller: _razlog,
              maxLines: 3,
              maxLength: 300,
              decoration: const InputDecoration(labelText: 'Razlog odbijanja *', hintText: 'Unesite razlog (najmanje 10 znakova)'),
              validator: (v) {
                final t = v?.trim() ?? '';
                if (t.isEmpty) return 'Razlog odbijanja je obavezan.';
                if (t.length < 10) return 'Razlog mora imati najmanje 10 znakova.';
                return null;
              },
            ),
            const Text('Razlog će biti poslan korisniku kao obavijest.'),
          ]),
        ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(
          style: FilledButton.styleFrom(backgroundColor: Theme.of(context).colorScheme.error),
          onPressed: () {
            if (_formKey.currentState!.validate()) Navigator.pop(context, _razlog.text.trim());
          },
          child: const Text('Odbij rezervaciju'),
        ),
      ],
    );
  }
}

class _OtkazivanjeDialog extends StatefulWidget {
  const _OtkazivanjeDialog();

  @override
  State<_OtkazivanjeDialog> createState() => _OtkazivanjeDialogState();
}

class _OtkazivanjeDialogState extends State<_OtkazivanjeDialog> {
  final _formKey = GlobalKey<FormState>();
  final _napomena = TextEditingController();
  List<ReferentniPodatak>? _razlozi;
  int? _razlogId;
  String? _greska;

  @override
  void initState() {
    super.initState();
    _ucitajRazloge();
  }

  Future<void> _ucitajRazloge() async {
    try {
      final razlozi = await ReferentniService.razloziOtkazivanja.getAll();
      if (mounted) setState(() => _razlozi = razlozi);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  @override
  void dispose() {
    _napomena.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Otkazivanje rezervacije'),
      content: SizedBox(
        width: 420,
        child: _razlozi == null
            ? SizedBox(height: 80, child: Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator()))
            : Form(
                key: _formKey,
                child: Column(mainAxisSize: MainAxisSize.min, children: [
                  const Text('Ova akcija se ne može poništiti. Korisnik će dobiti obavijest i e-mail.'),
                  const SizedBox(height: 16),
                  DropdownButtonFormField<int>(
                    initialValue: _razlogId,
                    decoration: const InputDecoration(labelText: 'Razlog otkazivanja *'),
                    items: _razlozi!.map((r) => DropdownMenuItem(value: r.id, child: Text(r.naziv))).toList(),
                    onChanged: (v) => setState(() => _razlogId = v),
                    validator: (v) => v == null ? 'Odaberite razlog iz liste.' : null,
                  ),
                  const SizedBox(height: 12),
                  TextFormField(
                    controller: _napomena,
                    maxLength: 300,
                    decoration: const InputDecoration(labelText: 'Napomena (opcionalno)'),
                  ),
                ]),
              ),
      ),
      actions: [
        TextButton(onPressed: () => Navigator.pop(context), child: const Text('Odustani')),
        FilledButton(
          style: FilledButton.styleFrom(backgroundColor: Theme.of(context).colorScheme.error),
          onPressed: _razlozi == null
              ? null
              : () {
                  if (_formKey.currentState!.validate()) {
                    Navigator.pop(context, (_razlogId!, _napomena.text.trim().isEmpty ? null : _napomena.text.trim()));
                  }
                },
          child: const Text('Otkaži rezervaciju'),
        ),
      ],
    );
  }
}

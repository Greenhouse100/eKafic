import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import 'recenzija_screen.dart';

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
  bool _promijenjeno = false;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final d = await _service.getById(widget.id);
      if (!mounted) return;
      setState(() => _detail = d);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _otkazi() async {
    final rezultat = await showModalBottomSheet<(int, String?)>(
      context: context,
      isScrollControlled: true,
      builder: (_) => const _OtkazivanjeSheet(),
    );
    if (rezultat == null) return;
    try {
      final d = await _service.otkazi(widget.id, rezultat.$1, rezultat.$2);
      if (!mounted) return;
      setState(() {
        _detail = d;
        _promijenjeno = true;
      });
      if (mounted) prikaziPoruku(context, 'Rezervacija je otkazana.');
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  Future<void> _recenzija() async {
    final ok = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => RecenzijaScreen(rezervacija: _detail!.rezervacija)));
    if (ok == true) {
      _promijenjeno = true;
      _ucitaj();
    }
  }

  @override
  Widget build(BuildContext context) {
    final d = _detail;
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) Navigator.pop(context, _promijenjeno);
      },
      child: Scaffold(
        appBar: AppBar(title: const Text('Detalji rezervacije')),
        body: d == null ? Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator()) : _sadrzaj(d),
      ),
    );
  }

  Widget _sadrzaj(RezervacijaDetail d) {
    final r = d.rezervacija;
    final scheme = Theme.of(context).colorScheme;
    final otkazivanje = d.akcija(AkcijaRezervacije.otkazi);
    final mozeRecenziju = r.status == StatusRezervacije.zavrsena && !r.imaRecenziju;

    return ListView(padding: const EdgeInsets.all(16), children: [
      Row(children: [
        Expanded(child: Text(r.kaficNaziv, style: Theme.of(context).textTheme.titleLarge)),
        StatusBadge(r.status),
      ]),
      Text('Šifra: ${r.sifra}', style: TextStyle(color: scheme.onSurfaceVariant)),
      const SizedBox(height: 12),
      Card(
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(children: [
            InfoRow(icon: Icons.calendar_today_outlined, label: 'Datum', value: Fmt.danDatum(r.pocetak), labelWidth: 90),
            InfoRow(icon: Icons.schedule, label: 'Vrijeme', value: Fmt.termin(r.pocetak, r.kraj), labelWidth: 90),
            InfoRow(icon: Icons.table_restaurant_outlined, label: 'Sto', value: '${r.stoOznaka} · ${r.zonaNaziv}', labelWidth: 90),
            InfoRow(icon: Icons.group_outlined, label: 'Gosti', value: Fmt.brojGostiju(r.brojOsoba), labelWidth: 90),
            if (r.napomena != null) InfoRow(icon: Icons.notes, label: 'Napomena', value: r.napomena!, labelWidth: 90),
            if (r.razlogOdbijanja != null) InfoRow(icon: Icons.block, label: 'Razlog odbijanja', value: r.razlogOdbijanja!, labelWidth: 90),
            if (r.razlogOtkazivanja != null) InfoRow(icon: Icons.cancel_outlined, label: 'Razlog otkazivanja', value: r.razlogOtkazivanja!, labelWidth: 90),
          ]),
        ),
      ),
      const SizedBox(height: 16),
      Text('Tok rezervacije', style: Theme.of(context).textTheme.titleSmall),
      const SizedBox(height: 8),
      for (final h in d.historija)
        Container(
          margin: const EdgeInsets.only(bottom: 10),
          padding: const EdgeInsets.only(left: 12),
          decoration: BoxDecoration(border: Border(left: BorderSide(color: scheme.outlineVariant, width: 2))),
          child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
            Text('${h.noviStatus.naziv} · ${Fmt.datumVrijeme(h.datum)}', style: const TextStyle(fontWeight: FontWeight.w600)),
            Text(
                switch (h.izvrsioUloga) {
                  IzvrsilacPromjene.administrator => 'Obradio: osoblje kafića',
                  IzvrsilacPromjene.sistem => 'Automatski (sistem)',
                  _ => 'Vi',
                },
                style: TextStyle(color: scheme.onSurfaceVariant, fontSize: 13)),
            if (h.napomena != null) Text(h.napomena!, style: TextStyle(color: scheme.onSurfaceVariant, fontSize: 13)),
          ]),
        ),
      const SizedBox(height: 16),
      if (mozeRecenziju)
        FilledButton.icon(onPressed: _recenzija, icon: const Icon(Icons.rate_review_outlined), label: const Text('Ostavi recenziju')),
      if (r.status == StatusRezervacije.naCekanju || r.status == StatusRezervacije.potvrdjena) ...[
        OutlinedButton.icon(
          onPressed: otkazivanje.dozvoljena ? _otkazi : null,
          icon: const Icon(Icons.close),
          label: const Text('Otkaži rezervaciju'),
        ),
        if (!otkazivanje.dozvoljena && otkazivanje.razlog != null)
          Padding(
            padding: const EdgeInsets.only(top: 6),
            child: Text(otkazivanje.razlog!, textAlign: TextAlign.center, style: TextStyle(color: scheme.onSurfaceVariant, fontSize: 12)),
          ),
      ],
      if (r.status == StatusRezervacije.zavrsena && r.imaRecenziju)
        Text('Hvala! Već ste ocijenili ovu posjetu.', textAlign: TextAlign.center, style: TextStyle(color: scheme.onSurfaceVariant)),
      if (r.status == StatusRezervacije.potvrdjena || r.status == StatusRezervacije.naCekanju)
        Padding(
          padding: const EdgeInsets.only(top: 8),
          child: Text('Recenzija je dostupna nakon završene posjete.', textAlign: TextAlign.center, style: TextStyle(color: scheme.outline, fontSize: 12)),
        ),
    ]);
  }
}

class _OtkazivanjeSheet extends StatefulWidget {
  const _OtkazivanjeSheet();

  @override
  State<_OtkazivanjeSheet> createState() => _OtkazivanjeSheetState();
}

class _OtkazivanjeSheetState extends State<_OtkazivanjeSheet> {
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
    return Padding(
      padding: EdgeInsets.fromLTRB(20, 20, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: _razlozi == null
          ? SizedBox(height: 120, child: Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator()))
          : Form(
              key: _formKey,
              child: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                Text('Otkazati rezervaciju?', style: Theme.of(context).textTheme.titleLarge),
                const SizedBox(height: 4),
                const Text('Ova akcija se ne može poništiti. Otkazivanje je moguće najkasnije 2 sata prije termina.'),
                const SizedBox(height: 16),
                DropdownButtonFormField<int>(
                  initialValue: _razlogId,
                  decoration: const InputDecoration(labelText: 'Razlog *'),
                  items: _razlozi!.map((r) => DropdownMenuItem(value: r.id, child: Text(r.naziv))).toList(),
                  onChanged: (v) => setState(() => _razlogId = v),
                  validator: (v) => v == null ? 'Odaberite razlog iz liste.' : null,
                ),
                const SizedBox(height: 12),
                TextFormField(controller: _napomena, maxLength: 300, decoration: const InputDecoration(labelText: 'Napomena (opcionalno)')),
                const SizedBox(height: 8),
                Row(children: [
                  Expanded(child: OutlinedButton(onPressed: () => Navigator.pop(context), child: const Text('Ne'))),
                  const SizedBox(width: 12),
                  Expanded(
                    child: FilledButton(
                      style: FilledButton.styleFrom(backgroundColor: Theme.of(context).colorScheme.error),
                      onPressed: () {
                        if (_formKey.currentState!.validate()) {
                          Navigator.pop(context, (_razlogId!, _napomena.text.trim().isEmpty ? null : _napomena.text.trim()));
                        }
                      },
                      child: const Text('Da, otkaži'),
                    ),
                  ),
                ]),
              ]),
            ),
    );
  }
}

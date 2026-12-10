import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/guzva_prikaz.dart';
import '../../widgets/kafic_card.dart';
import '../rezervacije/nova_rezervacija_screen.dart';

/// Master-details prikaz kafića: osnovni podaci, galerija, pogodnosti, analiza gužve, recenzije, slični kafići
/// (prema modelu preporuke) i radno vrijeme.
class KaficDetailScreen extends StatefulWidget {
  const KaficDetailScreen({super.key, required this.kaficId});

  final int kaficId;

  @override
  State<KaficDetailScreen> createState() => _KaficDetailScreenState();
}

class _KaficDetailScreenState extends State<KaficDetailScreen> {
  final _service = KaficService();
  KaficDetail? _kafic;
  List<Recenzija> _recenzije = [];
  KaficGuzva? _guzva;
  List<Preporuka> _slicni = [];
  int _ukupnoRecenzija = 0;
  String? _greska;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      // Detalji, recenzije, analiza gužve i slični kafići se učitavaju paralelno.
      final rezultati = await Future.wait<Object>([
        _service.getById(widget.kaficId),
        RecenzijaService().getZaKafic(widget.kaficId, pageSize: 20),
        _service.guzva(widget.kaficId),
        PreporukaService().slicni(widget.kaficId),
      ]);
      final kafic = rezultati[0] as KaficDetail;
      final recenzije = rezultati[1] as PagedResult<Recenzija>;
      final guzva = rezultati[2] as KaficGuzva;
      final slicni = rezultati[3] as List<Preporuka>;
      if (!mounted) return;
      setState(() {
        _kafic = kafic;
        _guzva = guzva;
        _slicni = slicni;
        _recenzije = recenzije.items;
        _ukupnoRecenzija = recenzije.totalCount;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _omiljeni() async {
    try {
      final je = await _service.toggleOmiljeni(widget.kaficId);
      if (!mounted) return;
      setState(() => _kafic!.jeOmiljeni = je);
      if (mounted) prikaziPoruku(context, je ? 'Kafić je dodan u omiljene.' : 'Kafić je uklonjen iz omiljenih.');
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  Future<void> _rezervisi() async {
    final ok = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => NovaRezervacijaScreen(kafic: _kafic!)));
    if (ok == true && mounted) Navigator.pop(context, true);
  }

  @override
  Widget build(BuildContext context) {
    final k = _kafic;
    return Scaffold(
      appBar: AppBar(
        title: const Text('Detalji kafića'),
        actions: [
          if (k != null)
            IconButton(
              tooltip: k.jeOmiljeni ? 'Ukloni iz omiljenih' : 'Dodaj u omiljene',
              icon: Icon(k.jeOmiljeni ? Icons.favorite : Icons.favorite_border, color: k.jeOmiljeni ? Colors.red.shade400 : null),
              onPressed: _omiljeni,
            ),
        ],
      ),
      body: k == null
          ? Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator())
          : _sadrzaj(k),
      bottomNavigationBar: k == null
          ? null
          : SafeArea(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(16, 8, 16, 12),
                child: FilledButton.icon(
                  onPressed: k.brojStolova > 0 ? _rezervisi : null,
                  icon: const Icon(Icons.event_available),
                  label: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12),
                    child: Text(k.brojStolova > 0 ? 'Rezerviši mjesto' : 'Kafić trenutno nema stolova za rezervaciju'),
                  ),
                ),
              ),
            ),
    );
  }

  Widget _sadrzaj(KaficDetail k) {
    final scheme = Theme.of(context).colorScheme;
    final danas = k.radnoVrijemeZa(DateTime.now());

    return DefaultTabController(
      length: 4,
      child: NestedScrollView(
        headerSliverBuilder: (_, _) => [
          SliverToBoxAdapter(
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              ApiImage(url: k.imaSliku ? _service.slikaUrl(k.id) : null, height: 190, width: double.infinity, borderRadius: 0),
              if (k.galerijaIds.isNotEmpty)
                SizedBox(
                  height: 76,
                  child: ListView.separated(
                    padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
                    scrollDirection: Axis.horizontal,
                    itemCount: k.galerijaIds.length,
                    separatorBuilder: (_, _) => const SizedBox(width: 8),
                    itemBuilder: (_, i) => GestureDetector(
                      onTap: () => _prikaziSliku(_service.galerijaUrl(k.id, k.galerijaIds[i])),
                      child: ApiImage(url: _service.galerijaUrl(k.id, k.galerijaIds[i]), width: 96, height: 68),
                    ),
                  ),
                ),
              Padding(
                padding: const EdgeInsets.all(16),
                child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                  Text(k.naziv, style: Theme.of(context).textTheme.headlineSmall?.copyWith(fontWeight: FontWeight.w600)),
                  const SizedBox(height: 4),
                  Row(children: [
                    StarRating(value: k.prosjecnaOcjena),
                    const SizedBox(width: 6),
                    Text('${Fmt.ocjena(k.prosjecnaOcjena)} (${k.brojRecenzija} recenzija)'),
                  ]),
                  const SizedBox(height: 8),
                  InfoRow(icon: Icons.place_outlined, label: 'Adresa', value: '${k.adresa}, ${k.gradNaziv}', labelWidth: 90),
                  InfoRow(
                    icon: Icons.schedule,
                    label: 'Danas',
                    value: danas == null ? 'Zatvoreno' : 'Otvoreno ${Fmt.minute(danas.otvaraMinuta)} – ${Fmt.minute(danas.zatvaraMinuta)}',
                    labelWidth: 90,
                  ),
                  InfoRow(icon: Icons.table_restaurant_outlined, label: 'Slobodno', value: '${k.slobodnihStolovaSada} od ${k.brojStolova} stolova sada', labelWidth: 90),
                  const SizedBox(height: 8),
                  Wrap(
                    spacing: 6,
                    runSpacing: 6,
                    children: k.pogodnosti
                        .map((p) => Chip(label: Text(p.naziv), visualDensity: VisualDensity.compact, backgroundColor: scheme.surfaceContainerHigh))
                        .toList(),
                  ),
                ]),
              ),
            ]),
          ),
          SliverPersistentHeader(pinned: true, delegate: _TabHeader(color: scheme.surface)),
        ],
        body: TabBarView(children: [GuzvaPrikaz(guzva: _guzva!), _recenzijeTab(), _slicniTab(), _infoTab(k)]),
      ),
    );
  }

  void _prikaziSliku(String url) {
    showDialog(
      context: context,
      builder: (ctx) => Dialog(
        insetPadding: const EdgeInsets.all(12),
        child: Stack(children: [
          ApiImage(url: url, fit: BoxFit.contain),
          Positioned(right: 4, top: 4, child: IconButton.filledTonal(icon: const Icon(Icons.close), onPressed: () => Navigator.pop(ctx))),
        ]),
      ),
    );
  }

  Widget _recenzijeTab() {
    if (_recenzije.isEmpty) return const EmptyState(text: 'Kafić još nema recenzija.', icon: Icons.rate_review_outlined);
    final muted = Theme.of(context).colorScheme.onSurfaceVariant;
    return ListView.separated(
      padding: const EdgeInsets.all(16),
      itemCount: _recenzije.length + (_ukupnoRecenzija > _recenzije.length ? 1 : 0),
      separatorBuilder: (_, _) => const Divider(),
      itemBuilder: (_, i) {
        if (i == _recenzije.length) {
          return Text('Prikazano posljednjih ${_recenzije.length} od $_ukupnoRecenzija recenzija.', style: TextStyle(color: muted));
        }
        final r = _recenzije[i];
        return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Row(children: [
            Expanded(child: Text(r.autor, style: const TextStyle(fontWeight: FontWeight.w600))),
            StarRating(value: r.ocjena.toDouble(), size: 14),
          ]),
          Text('${Fmt.datum(r.datum)} · usluga ${r.ocjenaUsluga}/5 · atmosfera ${r.ocjenaAtmosfera}/5', style: TextStyle(color: muted, fontSize: 12)),
          if (r.komentar != null) Padding(padding: const EdgeInsets.only(top: 4), child: Text(r.komentar!)),
        ]);
      },
    );
  }

  /// Slični kafići prema naučenim faktorima modela preporuke (gosti ih ocjenjuju slično ovom kafiću).
  Widget _slicniTab() {
    if (_slicni.isEmpty) {
      return const EmptyState(text: 'Model preporuke još nema dovoljno podataka o ovom kafiću.', icon: Icons.auto_awesome_outlined);
    }
    return ListView.separated(
      padding: const EdgeInsets.all(16),
      itemCount: _slicni.length,
      separatorBuilder: (_, _) => const SizedBox(height: 12),
      itemBuilder: (_, i) => KaficCard(
        kafic: _slicni[i].kafic,
        objasnjenje: _slicni[i].objasnjenje,
        onTap: () => Navigator.push(context, MaterialPageRoute(builder: (_) => KaficDetailScreen(kaficId: _slicni[i].kafic.id))),
      ),
    );
  }

  Widget _infoTab(KaficDetail k) {
    final danas = DateTime.now().weekday;
    return ListView(padding: const EdgeInsets.all(16), children: [
      if (k.opis != null) ...[Text(k.opis!), const SizedBox(height: 16)],
      Text('Radno vrijeme', style: Theme.of(context).textTheme.titleSmall),
      const SizedBox(height: 6),
      for (final rv in k.radnoVrijeme)
        Padding(
          padding: const EdgeInsets.symmetric(vertical: 3),
          child: Row(children: [
            SizedBox(
              width: 120,
              child: Text(Fmt.dani[rv.danUSedmici - 1], style: TextStyle(fontWeight: rv.danUSedmici == danas ? FontWeight.bold : null)),
            ),
            Text(rv.zatvoreno ? 'Zatvoreno' : '${Fmt.minute(rv.otvaraMinuta)} – ${Fmt.minute(rv.zatvaraMinuta)}'),
          ]),
        ),
      const SizedBox(height: 16),
      Text('Kontakt', style: Theme.of(context).textTheme.titleSmall),
      InfoRow(icon: Icons.phone_outlined, label: 'Telefon', value: k.telefon, labelWidth: 90),
      if (k.email != null) InfoRow(icon: Icons.mail_outline, label: 'E-mail', value: k.email!, labelWidth: 90),
      if (k.zone.isNotEmpty) InfoRow(icon: Icons.chair_outlined, label: 'Zone', value: k.zone.map((z) => z.naziv).join(', '), labelWidth: 90),
    ]);
  }
}

class _TabHeader extends SliverPersistentHeaderDelegate {
  _TabHeader({required this.color});

  final Color color;

  @override
  double get minExtent => 48;

  @override
  double get maxExtent => 48;

  @override
  Widget build(BuildContext context, double shrinkOffset, bool overlapsContent) =>
      Container(
        color: color,
        child: const TabBar(
          isScrollable: true,
          tabAlignment: TabAlignment.start,
          tabs: [Tab(text: 'Gužva'), Tab(text: 'Recenzije'), Tab(text: 'Slični'), Tab(text: 'Informacije')],
        ),
      );

  @override
  bool shouldRebuild(covariant _TabHeader oldDelegate) => oldDelegate.color != color;
}

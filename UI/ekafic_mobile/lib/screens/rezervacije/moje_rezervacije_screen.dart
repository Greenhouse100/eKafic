import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import 'rezervacija_detail_screen.dart';

class MojeRezervacijeScreen extends StatefulWidget {
  const MojeRezervacijeScreen({super.key});

  @override
  State<MojeRezervacijeScreen> createState() => MojeRezervacijeScreenState();
}

class MojeRezervacijeScreenState extends State<MojeRezervacijeScreen> {
  final _predstojeceKey = GlobalKey<_RezervacijeListaState>();
  final _historijaKey = GlobalKey<_RezervacijeListaState>();

  /// Ponovo učitava obje liste (npr. nakon nove rezervacije).
  void osvjezi() {
    _predstojeceKey.currentState?.ucitaj();
    _historijaKey.currentState?.ucitaj();
  }

  @override
  Widget build(BuildContext context) {
    return DefaultTabController(
      length: 2,
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Moje rezervacije'),
          bottom: const TabBar(tabs: [Tab(text: 'Predstojeće'), Tab(text: 'Historija')]),
        ),
        body: TabBarView(children: [
          _RezervacijeLista(key: _predstojeceKey, predstojece: true, onPromjena: osvjezi),
          _RezervacijeLista(key: _historijaKey, predstojece: false, onPromjena: osvjezi),
        ]),
      ),
    );
  }
}

class _RezervacijeLista extends StatefulWidget {
  const _RezervacijeLista({super.key, required this.predstojece, required this.onPromjena});

  final bool predstojece;
  final VoidCallback onPromjena;

  @override
  State<_RezervacijeLista> createState() => _RezervacijeListaState();
}

class _RezervacijeListaState extends State<_RezervacijeLista> with AutomaticKeepAliveClientMixin {
  static const _pageSize = 20;

  final _service = RezervacijaService();
  List<Rezervacija>? _items;
  int _ukupno = 0;
  int _page = 1;
  bool _ucitavaJos = false;
  String? _greska;

  @override
  bool get wantKeepAlive => true;

  @override
  void initState() {
    super.initState();
    ucitaj();
  }

  /// Učitava prvu stranicu (najnoviji zapisi su na vrhu).
  Future<void> ucitaj() async {
    try {
      final r = await _service.getMoje(predstojece: widget.predstojece, pageSize: _pageSize);
      if (!mounted) return;
      setState(() {
        _items = r.items;
        _ukupno = r.totalCount;
        _page = 1;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _ucitajJos() async {
    setState(() => _ucitavaJos = true);
    try {
      final r = await _service.getMoje(predstojece: widget.predstojece, page: _page + 1, pageSize: _pageSize);
      if (!mounted) return;
      setState(() {
        _items = [..._items!, ...r.items];
        _ukupno = r.totalCount;
        _page = r.page;
      });
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    } finally {
      if (mounted) setState(() => _ucitavaJos = false);
    }
  }

  Future<void> _otvori(Rezervacija r) async {
    final promijenjeno = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => RezervacijaDetailScreen(id: r.id)));
    if (promijenjeno == true) widget.onPromjena();
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    if (_items == null) {
      return Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator());
    }

    final muted = TextStyle(color: Theme.of(context).colorScheme.outline);
    final imaJos = _items!.length < _ukupno;

    return RefreshIndicator(
      onRefresh: ucitaj,
      child: _items!.isEmpty
          ? ListView(children: [
              EmptyState(
                text: widget.predstojece ? 'Nemate predstojećih rezervacija.\nRezervišite mjesto u nekom od kafića.' : 'Historija rezervacija je prazna.',
                icon: Icons.event_busy,
              ),
            ])
          : ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: _items!.length + 1,
              separatorBuilder: (_, _) => const SizedBox(height: 10),
              itemBuilder: (_, i) {
                if (i == _items!.length) {
                  return Column(children: [
                    Text('Prikazano ${_items!.length} od $_ukupno', textAlign: TextAlign.center, style: muted),
                    if (imaJos)
                      TextButton.icon(
                        onPressed: _ucitavaJos ? null : _ucitajJos,
                        icon: _ucitavaJos
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                            : const Icon(Icons.expand_more),
                        label: const Text('Učitaj još'),
                      ),
                  ]);
                }
                final r = _items![i];
                return Card(
                  clipBehavior: Clip.antiAlias,
                  child: InkWell(
                    onTap: () => _otvori(r),
                    child: Padding(
                      padding: const EdgeInsets.all(12),
                      child: Row(children: [
                        ApiImage(url: r.kaficImaSliku ? KaficService().slikaUrl(r.kaficId) : null, width: 60, height: 60),
                        const SizedBox(width: 12),
                        Expanded(
                          child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
                            Text(r.kaficNaziv, style: const TextStyle(fontWeight: FontWeight.w600)),
                            const SizedBox(height: 2),
                            Text('${Fmt.daniKratko[r.pocetak.weekday - 1]}, ${Fmt.datumKratko(r.pocetak)} · ${Fmt.termin(r.pocetak, r.kraj)}'),
                            Text('Sto ${r.stoOznaka} · ${Fmt.brojGostiju(r.brojOsoba)}',
                                style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant, fontSize: 13)),
                            if (r.status == StatusRezervacije.zavrsena && !r.imaRecenziju)
                              Text('Ocijenite posjetu', style: TextStyle(color: Theme.of(context).colorScheme.primary, fontSize: 13)),
                          ]),
                        ),
                        StatusBadge(r.status),
                      ]),
                    ),
                  ),
                );
              },
            ),
    );
  }
}

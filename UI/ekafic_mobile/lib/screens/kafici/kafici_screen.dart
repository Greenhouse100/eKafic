import 'dart:async';

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/kafic_card.dart';
import 'kafic_detail_screen.dart';

class KaficiScreen extends StatefulWidget {
  const KaficiScreen({super.key, required this.onRezervisano});

  /// Poziva se nakon uspješno poslanog zahtjeva za rezervaciju (prelazak na "Rezervacije").
  final VoidCallback onRezervisano;

  @override
  State<KaficiScreen> createState() => _KaficiScreenState();
}

class _KaficiScreenState extends State<KaficiScreen> {
  final _service = KaficService();
  final _scroll = ScrollController();
  List<Grad> _gradovi = [];
  List<ReferentniPodatak> _pogodnosti = [];
  final List<KaficListItem> _kafici = [];
  String _tekst = '';
  int? _gradId;
  int? _pogodnostId;
  int _page = 1;
  bool _imaJos = true;
  bool _ucitava = false;
  String? _greska;
  String? _greskaFiltera;
  Timer? _debounce;

  @override
  void initState() {
    super.initState();
    _ucitajFiltere();
    _scroll.addListener(() {
      if (_scroll.position.pixels > _scroll.position.maxScrollExtent - 200) _ucitaj();
    });
    _ucitaj(reset: true);
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _scroll.dispose();
    super.dispose();
  }

  /// Gradovi i pogodnosti za filtere se učitavaju paralelno.
  Future<void> _ucitajFiltere() async {
    try {
      final rezultati = await Future.wait<Object>([GradService().getAll(), ReferentniService.pogodnosti.getAll()]);
      if (!mounted) return;
      setState(() {
        _gradovi = rezultati[0] as List<Grad>;
        _pogodnosti = rezultati[1] as List<ReferentniPodatak>;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greskaFiltera = 'Filteri nisu učitani: ${e.message}');
    }
  }

  Future<void> _ucitaj({bool reset = false}) async {
    if (_ucitava || (!reset && !_imaJos)) return;
    if (reset) {
      _page = 1;
      _imaJos = true;
    }
    setState(() => _ucitava = true);
    try {
      final r = await _service.getPage(tekst: _tekst, gradId: _gradId, pogodnostId: _pogodnostId, page: _page, pageSize: 10);
      if (!mounted) return;
      setState(() {
        if (reset) _kafici.clear();
        _kafici.addAll(r.items);
        _imaJos = r.page < r.totalPages;
        _page = r.page + 1;
        _greska = null;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _ucitava = false);
    }
  }

  Future<void> _otvori(KaficListItem k) async {
    final rezervisano = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => KaficDetailScreen(kaficId: k.id)));
    if (rezervisano == true) widget.onRezervisano();
    _ucitaj(reset: true);
  }

  Future<void> _odaberiGrad() async {
    final odabran = await showModalBottomSheet<int>(
      context: context,
      builder: (ctx) => SafeArea(
        child: ListView(shrinkWrap: true, children: [
          const ListTile(title: Text('Odaberite grad', style: TextStyle(fontWeight: FontWeight.w600))),
          ListTile(title: const Text('Svi gradovi'), onTap: () => Navigator.pop(ctx, 0)),
          ..._gradovi.map((g) => ListTile(
                title: Text(g.naziv),
                trailing: g.id == _gradId ? const Icon(Icons.check) : null,
                onTap: () => Navigator.pop(ctx, g.id),
              )),
        ]),
      ),
    );
    if (odabran == null) return;
    setState(() => _gradId = odabran == 0 ? null : odabran);
    _ucitaj(reset: true);
  }

  @override
  Widget build(BuildContext context) {
    final grad = _gradovi.where((g) => g.id == _gradId).firstOrNull;
    return Scaffold(
      appBar: AppBar(title: const Text('Kafići')),
      body: RefreshIndicator(
        onRefresh: () => _ucitaj(reset: true),
        child: CustomScrollView(controller: _scroll, slivers: [
          SliverPadding(
            padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
            sliver: SliverToBoxAdapter(
              child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                TextField(
                  decoration: const InputDecoration(hintText: 'Pretraga kafića', prefixIcon: Icon(Icons.search)),
                  onChanged: (v) {
                    _debounce?.cancel();
                    _debounce = Timer(const Duration(milliseconds: 400), () {
                      _tekst = v;
                      _ucitaj(reset: true);
                    });
                  },
                ),
                const SizedBox(height: 10),
                SizedBox(
                  height: 40,
                  child: ListView(scrollDirection: Axis.horizontal, children: [
                    FilterChip(
                      avatar: const Icon(Icons.place_outlined, size: 18),
                      label: Text(grad?.naziv ?? 'Svi gradovi'),
                      selected: grad != null,
                      onSelected: (_) => _odaberiGrad(),
                    ),
                    const SizedBox(width: 6),
                    ..._pogodnosti.map((p) => Padding(
                          padding: const EdgeInsets.only(right: 6),
                          child: FilterChip(
                            label: Text(p.naziv),
                            selected: _pogodnostId == p.id,
                            onSelected: (s) {
                              setState(() => _pogodnostId = s ? p.id : null);
                              _ucitaj(reset: true);
                            },
                          ),
                        )),
                  ]),
                ),
                ErrorBanner(_greskaFiltera),
                ErrorBanner(_greska),
              ]),
            ),
          ),
          if (!_ucitava && _kafici.isEmpty && _greska == null)
            const SliverFillRemaining(hasScrollBody: false, child: EmptyState(text: 'Nema kafića za odabrane filtere.')),
          SliverPadding(
            padding: const EdgeInsets.all(16),
            sliver: SliverList.separated(
              itemCount: _kafici.length,
              separatorBuilder: (_, _) => const SizedBox(height: 12),
              itemBuilder: (_, i) => KaficCard(kafic: _kafici[i], onTap: () => _otvori(_kafici[i])),
            ),
          ),
          if (_ucitava) const SliverToBoxAdapter(child: Padding(padding: EdgeInsets.all(16), child: Center(child: CircularProgressIndicator()))),
        ]),
      ),
    );
  }
}

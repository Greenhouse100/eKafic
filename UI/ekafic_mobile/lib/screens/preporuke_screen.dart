import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../widgets/kafic_card.dart';
import 'kafici/kafic_detail_screen.dart';

/// Personalizovane preporuke kafića sa objašnjenjem (Matrix Factorization model) i lista najpopularnijih kafića ove sedmice.
class PreporukeScreen extends StatelessWidget {
  const PreporukeScreen({super.key, required this.onRezervisano});

  final VoidCallback onRezervisano;

  @override
  Widget build(BuildContext context) {
    return DefaultTabController(
      length: 2,
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Preporuke'),
          bottom: const TabBar(tabs: [Tab(text: 'Za tebe'), Tab(text: 'Popularno')]),
        ),
        body: TabBarView(children: [
          _PreporukeLista(zaMene: true, onRezervisano: onRezervisano),
          _PreporukeLista(zaMene: false, onRezervisano: onRezervisano),
        ]),
      ),
    );
  }
}

class _PreporukeLista extends StatefulWidget {
  const _PreporukeLista({required this.zaMene, required this.onRezervisano});

  final bool zaMene;
  final VoidCallback onRezervisano;

  @override
  State<_PreporukeLista> createState() => _PreporukeListaState();
}

class _PreporukeListaState extends State<_PreporukeLista> with AutomaticKeepAliveClientMixin {
  final _service = PreporukaService();
  List<Preporuka>? _preporuke;
  String? _greska;

  @override
  bool get wantKeepAlive => true;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final p = widget.zaMene ? await _service.zaMene() : await _service.popularno();
      if (mounted) {
        setState(() {
          _preporuke = p;
          _greska = null;
        });
      }
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  Future<void> _otvori(Preporuka p) async {
    final rezervisano = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => KaficDetailScreen(kaficId: p.kafic.id)));
    if (rezervisano == true) widget.onRezervisano();
    _ucitaj();
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    if (_preporuke == null) return Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator());

    return RefreshIndicator(
      onRefresh: _ucitaj,
      child: ListView(padding: const EdgeInsets.all(16), children: [
        if (widget.zaMene)
          Padding(
            padding: const EdgeInsets.only(bottom: 12),
            child: Text(
              'Preporuke daje model mašinskog učenja (Matrix Factorization): iz tvojih rezervacija, ocjena, omiljenih i '
              'pregledanih kafića, te ukusa gostiju sličnih tebi, predviđa koliko bi ti se svidio svaki kafić. Kafići koje '
              'još ne poznaješ imaju prednost, a oni u kojima već imaš rezervaciju se ne prikazuju.',
              style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant, fontSize: 13),
            ),
          ),
        if (_preporuke!.isEmpty) const EmptyState(text: 'Trenutno nema preporuka.', icon: Icons.star_outline),
        for (final p in _preporuke!)
          Padding(
            padding: const EdgeInsets.only(bottom: 12),
            child: KaficCard(kafic: p.kafic, objasnjenje: p.objasnjenje, onTap: () => _otvori(p)),
          ),
      ]),
    );
  }
}

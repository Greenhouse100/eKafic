import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/notifikacije_provider.dart';
import 'rezervacije/rezervacija_detail_screen.dart';

/// In-app obavijesti; lista se automatski osvježava kada polling otkrije nove obavijesti.
class ObavijestiScreen extends StatefulWidget {
  const ObavijestiScreen({super.key});

  @override
  State<ObavijestiScreen> createState() => _ObavijestiScreenState();
}

class _ObavijestiScreenState extends State<ObavijestiScreen> {
  static const _pageSize = 30;

  final _service = NotifikacijaService();
  List<Notifikacija>? _items;
  int _ukupno = 0;
  int _page = 1;
  bool _ucitavaJos = false;
  String? _greska;
  int _verzija = -1;

  /// Učitava prvu stranicu (najnovije obavijesti su na vrhu).
  Future<void> _ucitaj() async {
    try {
      final r = await _service.getPage(pageSize: _pageSize);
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
      final r = await _service.getPage(page: _page + 1, pageSize: _pageSize);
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

  Future<void> _otvori(Notifikacija n) async {
    if (!n.procitana) {
      try {
        await _service.oznaciProcitanu(n.id);
        if (!mounted) return;
        setState(() => n.procitana = true);
        context.read<NotifikacijeProvider>().osvjezi();
      } on ApiException catch (e) {
        if (mounted) prikaziPoruku(context, e.message, greska: true);
      }
    }
    if (n.rezervacijaId != null && mounted) {
      await Navigator.push(context, MaterialPageRoute(builder: (_) => RezervacijaDetailScreen(id: n.rezervacijaId!)));
    }
  }

  Future<void> _procitajSve() async {
    try {
      await _service.oznaciSve();
      if (!mounted) return;
      await context.read<NotifikacijeProvider>().osvjezi();
      await _ucitaj();
      if (mounted) prikaziPoruku(context, 'Sve obavijesti su označene kao pročitane.');
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<NotifikacijeProvider>();
    if (provider.verzija != _verzija) {
      _verzija = provider.verzija;
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) _ucitaj();
      });
    }
    final scheme = Theme.of(context).colorScheme;

    return Scaffold(
      appBar: AppBar(
        title: const Text('Obavijesti'),
        actions: [
          TextButton(
            onPressed: provider.brojNeprocitanih > 0 ? _procitajSve : null,
            child: const Text('Označi sve pročitano'),
          ),
        ],
      ),
      body: _items == null
          ? Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator())
          : RefreshIndicator(
              onRefresh: _ucitaj,
              child: _items!.isEmpty
                  ? ListView(children: const [EmptyState(text: 'Nemate obavijesti.', icon: Icons.notifications_none)])
                  : ListView.separated(
                      itemCount: _items!.length + (_items!.length < _ukupno ? 1 : 0),
                      separatorBuilder: (_, _) => const Divider(height: 1),
                      itemBuilder: (_, i) {
                        if (i == _items!.length) {
                          return Padding(
                            padding: const EdgeInsets.all(8),
                            child: TextButton.icon(
                              onPressed: _ucitavaJos ? null : _ucitajJos,
                              icon: _ucitavaJos
                                  ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                                  : const Icon(Icons.expand_more),
                              label: Text('Učitaj starije obavijesti (prikazano ${_items!.length} od $_ukupno)'),
                            ),
                          );
                        }
                        final n = _items![i];
                        return ListTile(
                          tileColor: n.procitana ? null : scheme.surfaceContainerHigh,
                          leading: Icon(
                            n.procitana ? Icons.notifications_none : Icons.notifications_active,
                            color: n.procitana ? scheme.outline : scheme.primary,
                          ),
                          title: Text(n.naslov, style: TextStyle(fontWeight: n.procitana ? FontWeight.normal : FontWeight.bold)),
                          subtitle: Text(n.tekst),
                          trailing: Text(Fmt.relativno(n.datum), style: TextStyle(fontSize: 12, color: scheme.onSurfaceVariant)),
                          onTap: () => _otvori(n),
                        );
                      },
                    ),
            ),
    );
  }
}

import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

import '../../widgets/kafic_card.dart';
import '../kafici/kafic_detail_screen.dart';

class OmiljeniScreen extends StatefulWidget {
  const OmiljeniScreen({super.key});

  @override
  State<OmiljeniScreen> createState() => _OmiljeniScreenState();
}

class _OmiljeniScreenState extends State<OmiljeniScreen> {
  List<KaficListItem>? _kafici;
  String? _greska;

  @override
  void initState() {
    super.initState();
    _ucitaj();
  }

  Future<void> _ucitaj() async {
    try {
      final r = await KaficService().getOmiljeni();
      if (mounted) setState(() => _kafici = r.items);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Omiljeni kafići')),
      body: _kafici == null
          ? Center(child: _greska != null ? ErrorBanner(_greska) : const CircularProgressIndicator())
          : _kafici!.isEmpty
              ? const EmptyState(text: 'Još nemate omiljenih kafića.\nDodajte ih srcem na stranici kafića.', icon: Icons.favorite_border)
              : ListView.separated(
                  padding: const EdgeInsets.all(16),
                  itemCount: _kafici!.length,
                  separatorBuilder: (_, _) => const SizedBox(height: 12),
                  itemBuilder: (_, i) => KaficCard(
                    kafic: _kafici![i],
                    onTap: () async {
                      await Navigator.push(context, MaterialPageRoute(builder: (_) => KaficDetailScreen(kaficId: _kafici![i].id)));
                      _ucitaj();
                    },
                  ),
                ),
    );
  }
}

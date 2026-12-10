import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

/// Analiza gužve kafića: kada je obično najviše, a kada najmanje ljudi, i popunjenost po satima za odabrani dan.
class GuzvaPrikaz extends StatefulWidget {
  const GuzvaPrikaz({super.key, required this.guzva});

  final KaficGuzva guzva;

  @override
  State<GuzvaPrikaz> createState() => _GuzvaPrikazState();
}

class _GuzvaPrikazState extends State<GuzvaPrikaz> {
  int _dan = DateTime.now().weekday;

  @override
  Widget build(BuildContext context) {
    final g = widget.guzva;
    final scheme = Theme.of(context).colorScheme;
    final muted = TextStyle(color: scheme.onSurfaceVariant, fontSize: 12);

    if (!g.imaPodataka) {
      return const EmptyState(text: 'Za ovaj kafić još nema dovoljno podataka o gužvi.', icon: Icons.insights_outlined);
    }

    final dan = g.dani.firstWhere((d) => d.danUSedmici == _dan);
    final maxProcenat = g.dani.expand((d) => d.sati).fold<int>(1, (m, s) => s.procenat > m ? s.procenat : m);

    return ListView(padding: const EdgeInsets.all(16), children: [
      InfoRow(icon: Icons.trending_up, label: 'Najviše ljudi', value: g.najviseGuzve, labelWidth: 110),
      InfoRow(icon: Icons.trending_down, label: 'Najmanje ljudi', value: g.najmanjeGuzve, labelWidth: 110),
      const SizedBox(height: 16),
      Text('Gužva po satima', style: Theme.of(context).textTheme.titleSmall),
      const SizedBox(height: 8),
      Wrap(spacing: 6, runSpacing: 6, children: [
        for (final d in g.dani)
          ChoiceChip(
            label: Text(Fmt.daniKratko[d.danUSedmici - 1]),
            selected: d.danUSedmici == _dan,
            onSelected: (_) => setState(() => _dan = d.danUSedmici),
          ),
      ]),
      const SizedBox(height: 16),
      if (dan.zatvoreno || dan.sati.isEmpty)
        Padding(
          padding: const EdgeInsets.symmetric(vertical: 24),
          child: Text('Kafić ne radi ovog dana (${Fmt.dani[_dan - 1].toLowerCase()}).', textAlign: TextAlign.center, style: muted),
        )
      else
        SizedBox(
          height: 150,
          child: Row(crossAxisAlignment: CrossAxisAlignment.end, children: [
            for (var i = 0; i < dan.sati.length; i++) _stupac(dan.sati[i], maxProcenat, prikaziSat: i % 2 == 0),
          ]),
        ),
      const SizedBox(height: 12),
      Text(
        'Procjena prema rezervacijama i zauzetosti stolova u zadnjih ${g.brojSedmica} sedmica. '
        'Viši stubac znači više ljudi u tom satu.',
        style: muted,
      ),
    ]);
  }

  Widget _stupac(GuzvaSat s, int maxProcenat, {required bool prikaziSat}) {
    final scheme = Theme.of(context).colorScheme;
    final sada = DateTime.now();
    final trenutniSat = _dan == sada.weekday && s.sat == sada.hour;
    final visina = 6 + 110 * s.procenat / maxProcenat;

    return Expanded(
      child: Tooltip(
        message: '${s.sat.toString().padLeft(2, '0')}:00 – ${s.procenat} % popunjeno',
        child: Column(mainAxisAlignment: MainAxisAlignment.end, children: [
          Container(
            height: visina,
            margin: const EdgeInsets.symmetric(horizontal: 2),
            decoration: BoxDecoration(
              color: trenutniSat ? scheme.primary : scheme.primaryContainer,
              borderRadius: const BorderRadius.vertical(top: Radius.circular(4)),
            ),
          ),
          const SizedBox(height: 4),
          SizedBox(
            height: 16,
            child: Text(prikaziSat ? '${s.sat}h' : '', style: TextStyle(fontSize: 10, color: scheme.onSurfaceVariant)),
          ),
        ]),
      ),
    );
  }
}

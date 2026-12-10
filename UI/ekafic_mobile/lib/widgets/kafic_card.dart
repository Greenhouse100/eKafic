import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

/// Kartica kafića (slika, naziv, ocjena, adresa) za liste kafića, preporuke i omiljene.
class KaficCard extends StatelessWidget {
  const KaficCard({super.key, required this.kafic, required this.onTap, this.objasnjenje});

  final KaficListItem kafic;
  final VoidCallback onTap;

  /// Objašnjenje preporuke (prikazuje se ispod podataka o kafiću).
  final String? objasnjenje;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final muted = TextStyle(color: scheme.onSurfaceVariant, fontSize: 13);

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
          ApiImage(
            url: kafic.imaSliku ? KaficService().slikaUrl(kafic.id) : null,
            height: 130,
            borderRadius: 0,
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(12, 10, 12, 12),
            child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Row(children: [
                Expanded(child: Text(kafic.naziv, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600))),
                if (kafic.jeOmiljeni) Icon(Icons.favorite, size: 18, color: scheme.error),
                const SizedBox(width: 6),
                const Icon(Icons.star, size: 16, color: Colors.amber),
                Text(' ${Fmt.ocjena(kafic.prosjecnaOcjena)}'),
              ]),
              const SizedBox(height: 4),
              Row(children: [
                Icon(Icons.place_outlined, size: 15, color: scheme.onSurfaceVariant),
                const SizedBox(width: 4),
                Expanded(child: Text('${kafic.adresa}, ${kafic.gradNaziv}', style: muted)),
              ]),
              const SizedBox(height: 4),
              Text(
                kafic.slobodnihStolovaSada > 0 ? '${kafic.slobodnihStolovaSada} slobodnih stolova sada' : 'Trenutno zatvoreno ili popunjeno',
                style: muted,
              ),
              if (objasnjenje != null) ...[
                const SizedBox(height: 8),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
                  decoration: BoxDecoration(color: scheme.secondaryContainer, borderRadius: BorderRadius.circular(8)),
                  child: Row(children: [
                    Icon(Icons.auto_awesome, size: 16, color: scheme.onSecondaryContainer),
                    const SizedBox(width: 6),
                    Expanded(child: Text(objasnjenje!, style: TextStyle(color: scheme.onSecondaryContainer, fontSize: 13))),
                  ]),
                ),
              ],
            ]),
          ),
        ]),
      ),
    );
  }
}

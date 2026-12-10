import 'package:flutter/material.dart';

/// Okvir ekrana unutar sekcije: naslov, akcije i (za forme) dugme "X" za zatvaranje.
/// Dugme "Nazad" se automatski prikazuje kada je ekran otvoren iz liste.
class DesktopPage extends StatelessWidget {
  const DesktopPage({super.key, required this.title, required this.body, this.actions = const [], this.zatvori = false});

  final String title;
  final Widget body;
  final List<Widget> actions;

  /// Prikazuje "X" u gornjem desnom uglu (forme i detalji).
  final bool zatvori;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
        actions: [
          ...actions,
          if (zatvori)
            IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: () => Navigator.of(context).maybePop()),
          const SizedBox(width: 12),
        ],
        shape: Border(bottom: BorderSide(color: Theme.of(context).dividerColor)),
      ),
      body: Padding(padding: const EdgeInsets.all(20), child: body),
    );
  }
}

/// Polje za pretragu u zaglavlju liste.
class SearchField extends StatelessWidget {
  const SearchField({super.key, required this.hint, required this.onChanged, this.width = 280});

  final String hint;
  final ValueChanged<String> onChanged;
  final double width;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: width,
      child: TextField(
        decoration: InputDecoration(hintText: hint, prefixIcon: const Icon(Icons.search), border: const OutlineInputBorder()),
        onSubmitted: onChanged,
        onChanged: onChanged,
      ),
    );
  }
}

/// Dugme za odabir datuma (DatePicker), sa mogućnošću brisanja vrijednosti.
class DatumPickerButton extends StatelessWidget {
  const DatumPickerButton({super.key, required this.label, required this.value, required this.onChanged, this.obrisiv = true});

  final String label;
  final DateTime? value;
  final ValueChanged<DateTime?> onChanged;
  final bool obrisiv;

  @override
  Widget build(BuildContext context) {
    String two(int v) => v.toString().padLeft(2, '0');
    final text = value == null ? label : '$label: ${two(value!.day)}.${two(value!.month)}.${value!.year}.';
    return Row(mainAxisSize: MainAxisSize.min, children: [
      OutlinedButton.icon(
        icon: const Icon(Icons.calendar_today, size: 16),
        label: Text(text),
        onPressed: () async {
          final odabran = await showDatePicker(
            context: context,
            initialDate: value ?? DateTime.now(),
            firstDate: DateTime(2020),
            lastDate: DateTime(2035),
            helpText: label,
            cancelText: 'Odustani',
            confirmText: 'Odaberi',
          );
          if (odabran != null) onChanged(odabran);
        },
      ),
      if (obrisiv && value != null)
        IconButton(tooltip: 'Ukloni datum', icon: const Icon(Icons.clear, size: 18), onPressed: () => onChanged(null)),
    ]);
  }
}

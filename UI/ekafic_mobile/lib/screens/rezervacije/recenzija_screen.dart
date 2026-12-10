import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

class RecenzijaScreen extends StatefulWidget {
  const RecenzijaScreen({super.key, required this.rezervacija});

  final Rezervacija rezervacija;

  @override
  State<RecenzijaScreen> createState() => _RecenzijaScreenState();
}

class _RecenzijaScreenState extends State<RecenzijaScreen> {
  final _komentar = TextEditingController();
  int _ocjena = 0;
  int _usluga = 0;
  int _atmosfera = 0;
  bool _salje = false;
  String? _greska;

  @override
  void dispose() {
    _komentar.dispose();
    super.dispose();
  }

  Future<void> _objavi() async {
    if (_ocjena == 0 || _usluga == 0 || _atmosfera == 0) {
      setState(() => _greska = 'Odaberite ocjenu od 1 do 5 zvjezdica za ukupni dojam, uslugu i atmosferu.');
      return;
    }
    setState(() {
      _salje = true;
      _greska = null;
    });
    try {
      await RecenzijaService().insert({
        'rezervacijaId': widget.rezervacija.id,
        'ocjena': _ocjena,
        'ocjenaUsluga': _usluga,
        'ocjenaAtmosfera': _atmosfera,
        'komentar': _komentar.text.trim().isEmpty ? null : _komentar.text.trim(),
      });
      if (!mounted) return;
      prikaziPoruku(context, 'Hvala! Vaša recenzija je objavljena.');
      Navigator.pop(context, true);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _salje = false);
    }
  }

  Widget _ocjenaRed(String naziv, int vrijednost, ValueChanged<int> onChanged, {double velicina = 30}) {
    return Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
      Text(naziv),
      StarRating(value: vrijednost.toDouble(), size: velicina, onChanged: (v) => setState(() => onChanged(v))),
      const SizedBox(height: 12),
    ]);
  }

  @override
  Widget build(BuildContext context) {
    final r = widget.rezervacija;
    return Scaffold(
      appBar: AppBar(title: const Text('Ostavi recenziju')),
      body: ListView(padding: const EdgeInsets.all(16), children: [
        Card(
          child: ListTile(
            leading: ApiImage(url: r.kaficImaSliku ? KaficService().slikaUrl(r.kaficId) : null, width: 54, height: 54),
            title: Text(r.kaficNaziv),
            subtitle: Text('Posjeta: ${Fmt.datum(r.pocetak)} · ${r.status.naziv}'),
          ),
        ),
        const SizedBox(height: 20),
        _ocjenaRed('Ukupna ocjena *', _ocjena, (v) => _ocjena = v, velicina: 40),
        _ocjenaRed('Usluga *', _usluga, (v) => _usluga = v),
        _ocjenaRed('Atmosfera *', _atmosfera, (v) => _atmosfera = v),
        TextField(
          controller: _komentar,
          maxLines: 5,
          maxLength: 500,
          decoration: const InputDecoration(labelText: 'Komentar (opcionalno)', alignLabelWithHint: true),
        ),
        ErrorBanner(_greska),
        const SizedBox(height: 8),
        FilledButton(
          onPressed: _salje ? null : _objavi,
          child: const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Text('Objavi recenziju')),
        ),
      ]),
    );
  }
}

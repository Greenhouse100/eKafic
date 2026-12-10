import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

/// Uređivanje vlastitog profila. Lozinka se mijenja samo ako je uključena opcija
/// "Izmijeni lozinku", i tada je potrebno potvrditi trenutnu lozinku.
class ProfilEditScreen extends StatefulWidget {
  const ProfilEditScreen({super.key});

  @override
  State<ProfilEditScreen> createState() => _ProfilEditScreenState();
}

class _ProfilEditScreenState extends State<ProfilEditScreen> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _ime;
  late final TextEditingController _prezime;
  late final TextEditingController _email;
  late final TextEditingController _telefon;
  final _stara = TextEditingController();
  final _nova = TextEditingController();
  final _potvrda = TextEditingController();
  int? _gradId;
  List<Grad> _gradovi = [];
  bool _promjenaLozinke = false;
  bool _cuva = false;
  ApiException? _greska;
  String? _greskaGradova;

  @override
  void initState() {
    super.initState();
    final k = context.read<AuthProvider>().korisnik!;
    _ime = TextEditingController(text: k.ime);
    _prezime = TextEditingController(text: k.prezime);
    _email = TextEditingController(text: k.email);
    _telefon = TextEditingController(text: k.telefon ?? '');
    _gradId = k.gradId;
    _ucitajGradove();
  }

  Future<void> _ucitajGradove() async {
    try {
      final gradovi = await GradService().getAll();
      if (mounted) setState(() => _gradovi = gradovi);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greskaGradova = 'Lista gradova nije učitana: ${e.message}');
    }
  }

  @override
  void dispose() {
    for (final c in [_ime, _prezime, _email, _telefon, _stara, _nova, _potvrda]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _sacuvaj() async {
    setState(() => _greska = null);
    if (!_formKey.currentState!.validate()) return;
    setState(() => _cuva = true);
    try {
      final korisnik = await ProfilService().update({
        'ime': _ime.text.trim(),
        'prezime': _prezime.text.trim(),
        'email': _email.text.trim(),
        'telefon': _telefon.text.trim().isEmpty ? null : _telefon.text.trim(),
        'gradId': _gradId,
        'staraLozinka': _promjenaLozinke ? _stara.text : null,
        'novaLozinka': _promjenaLozinke ? _nova.text : null,
        'novaLozinkaPotvrda': _promjenaLozinke ? _potvrda.text : null,
      });
      if (!mounted) return;
      context.read<AuthProvider>().azurirajKorisnika(korisnik);
      Navigator.pop(context, true);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e);
    } finally {
      if (mounted) setState(() => _cuva = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Uredi profil'),
        actions: [IconButton(tooltip: 'Zatvori', icon: const Icon(Icons.close), onPressed: () => Navigator.pop(context))],
      ),
      body: Form(
        key: _formKey,
        child: ListView(padding: const EdgeInsets.all(16), children: [
          if (_greska != null && _greska!.fieldErrors.isEmpty) ErrorBanner(_greska!.message),
          TextFormField(
            controller: _ime,
            decoration: InputDecoration(labelText: 'Ime *', errorText: _greska?.fieldError('ime')),
            validator: Validators.duzina(2, 50, 'Ime'),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _prezime,
            decoration: InputDecoration(labelText: 'Prezime *', errorText: _greska?.fieldError('prezime')),
            validator: Validators.duzina(2, 50, 'Prezime'),
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _email,
            keyboardType: TextInputType.emailAddress,
            decoration: InputDecoration(labelText: 'E-mail *', errorText: _greska?.fieldError('email')),
            validator: Validators.email,
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _telefon,
            keyboardType: TextInputType.phone,
            decoration: InputDecoration(labelText: 'Telefon', hintText: '+387 61 123 456', errorText: _greska?.fieldError('telefon')),
            validator: Validators.telefonOpcionalno,
          ),
          const SizedBox(height: 12),
          DropdownButtonFormField<int?>(
            key: ValueKey('grad-${_gradovi.length}'),
            initialValue: _gradovi.any((g) => g.id == _gradId) ? _gradId : null,
            decoration: InputDecoration(labelText: 'Grad', errorText: _greska?.fieldError('gradId') ?? _greskaGradova),
            items: [
              const DropdownMenuItem<int?>(value: null, child: Text('Nije odabran')),
              ..._gradovi.map((g) => DropdownMenuItem<int?>(value: g.id, child: Text(g.naziv))),
            ],
            onChanged: (v) => setState(() => _gradId = v),
          ),
          CheckboxListTile(
            contentPadding: EdgeInsets.zero,
            controlAffinity: ListTileControlAffinity.leading,
            title: const Text('Izmijeni lozinku'),
            value: _promjenaLozinke,
            onChanged: (v) => setState(() => _promjenaLozinke = v ?? false),
          ),
          if (_promjenaLozinke) ...[
            TextFormField(
              controller: _stara,
              obscureText: true,
              decoration: InputDecoration(labelText: 'Trenutna lozinka *', errorText: _greska?.fieldError('staraLozinka')),
              validator: Validators.obavezno,
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _nova,
              obscureText: true,
              decoration: InputDecoration(labelText: 'Nova lozinka *', hintText: 'najmanje 6 znakova', errorText: _greska?.fieldError('novaLozinka')),
              validator: Validators.lozinka,
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _potvrda,
              obscureText: true,
              decoration: InputDecoration(labelText: 'Potvrda nove lozinke *', errorText: _greska?.fieldError('novaLozinkaPotvrda')),
              validator: Validators.potvrda(() => _nova.text),
            ),
          ],
          const SizedBox(height: 20),
          FilledButton(
            onPressed: _cuva ? null : _sacuvaj,
            child: const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Text('Sačuvaj promjene')),
          ),
        ]),
      ),
    );
  }
}

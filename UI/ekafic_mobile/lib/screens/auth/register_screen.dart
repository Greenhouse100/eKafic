import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class RegisterScreen extends StatefulWidget {
  const RegisterScreen({super.key});

  @override
  State<RegisterScreen> createState() => _RegisterScreenState();
}

class _RegisterScreenState extends State<RegisterScreen> {
  final _formKey = GlobalKey<FormState>();
  final _ime = TextEditingController();
  final _prezime = TextEditingController();
  final _email = TextEditingController();
  final _korisnickoIme = TextEditingController();
  final _telefon = TextEditingController();
  final _lozinka = TextEditingController();
  final _potvrda = TextEditingController();
  ApiException? _greska;
  bool _cuva = false;

  @override
  void dispose() {
    for (final c in [_ime, _prezime, _email, _korisnickoIme, _telefon, _lozinka, _potvrda]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _registruj() async {
    setState(() => _greska = null);
    if (!_formKey.currentState!.validate()) return;
    setState(() => _cuva = true);
    try {
      await context.read<AuthProvider>().register({
        'ime': _ime.text.trim(),
        'prezime': _prezime.text.trim(),
        'email': _email.text.trim(),
        'korisnickoIme': _korisnickoIme.text.trim(),
        'telefon': _telefon.text.trim().isEmpty ? null : _telefon.text.trim(),
        'lozinka': _lozinka.text,
        'lozinkaPotvrda': _potvrda.text,
      });
      if (!mounted) return;
      prikaziPoruku(context, 'Nalog je uspješno kreiran. Dobrodošli u eKafić!');
      Navigator.of(context).popUntil((r) => r.isFirst);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e);
    } finally {
      if (mounted) setState(() => _cuva = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Registracija')),
      body: Form(
        key: _formKey,
        child: ListView(padding: const EdgeInsets.all(20), children: [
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
            decoration: InputDecoration(labelText: 'E-mail *', hintText: 'ime@domena.ba', errorText: _greska?.fieldError('email')),
            validator: Validators.email,
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _korisnickoIme,
            decoration: InputDecoration(labelText: 'Korisničko ime *', errorText: _greska?.fieldError('korisnickoIme')),
            validator: Validators.korisnickoIme,
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _telefon,
            keyboardType: TextInputType.phone,
            decoration: InputDecoration(labelText: 'Telefon', hintText: '+387 61 123 456', errorText: _greska?.fieldError('telefon')),
            validator: Validators.telefonOpcionalno,
          ),
          const SizedBox(height: 4),
          Text('Grad i sliku profila možete dodati nakon registracije u profilu.',
              style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant, fontSize: 12)),
          const SizedBox(height: 12),
          TextFormField(
            controller: _lozinka,
            obscureText: true,
            decoration: InputDecoration(labelText: 'Lozinka *', hintText: 'najmanje 6 znakova', errorText: _greska?.fieldError('lozinka')),
            validator: Validators.lozinka,
          ),
          const SizedBox(height: 12),
          TextFormField(
            controller: _potvrda,
            obscureText: true,
            decoration: InputDecoration(labelText: 'Potvrda lozinke *', errorText: _greska?.fieldError('lozinkaPotvrda')),
            validator: Validators.potvrda(() => _lozinka.text),
          ),
          const SizedBox(height: 24),
          FilledButton(
            onPressed: _cuva ? null : _registruj,
            child: const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Text('Registruj se')),
          ),
        ]),
      ),
    );
  }
}

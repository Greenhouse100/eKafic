import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';

/// Reset lozinke u dva koraka: zahtjev za kod (šalje se e-mailom) i unos koda s novom lozinkom.
class ForgotPasswordScreen extends StatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  State<ForgotPasswordScreen> createState() => _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends State<ForgotPasswordScreen> {
  final _service = AuthService();
  final _emailForm = GlobalKey<FormState>();
  final _resetForm = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _kod = TextEditingController();
  final _lozinka = TextEditingController();
  final _potvrda = TextEditingController();
  bool _kodPoslan = false;
  bool _radi = false;
  ApiException? _greska;

  @override
  void dispose() {
    for (final c in [_email, _kod, _lozinka, _potvrda]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _posaljiKod() async {
    setState(() => _greska = null);
    if (!_emailForm.currentState!.validate()) return;
    setState(() => _radi = true);
    try {
      final poruka = await _service.forgotPassword(_email.text.trim());
      if (!mounted) return;
      setState(() => _kodPoslan = true);
      prikaziPoruku(context, poruka);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  Future<void> _resetuj() async {
    setState(() => _greska = null);
    if (!_resetForm.currentState!.validate()) return;
    setState(() => _radi = true);
    try {
      final poruka = await _service.resetPassword({
        'email': _email.text.trim(),
        'kod': _kod.text.trim(),
        'novaLozinka': _lozinka.text,
        'novaLozinkaPotvrda': _potvrda.text,
      });
      if (!mounted) return;
      prikaziPoruku(context, poruka);
      Navigator.pop(context);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e);
    } finally {
      if (mounted) setState(() => _radi = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Reset lozinke')),
      body: ListView(padding: const EdgeInsets.all(20), children: [
        if (_greska != null && _greska!.fieldErrors.isEmpty) ErrorBanner(_greska!.message),
        Form(
          key: _emailForm,
          child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
            const Text('Unesite e-mail adresu naloga. Poslat ćemo vam šestocifreni kod za reset lozinke.'),
            const SizedBox(height: 16),
            TextFormField(
              controller: _email,
              enabled: !_kodPoslan,
              keyboardType: TextInputType.emailAddress,
              decoration: InputDecoration(labelText: 'E-mail *', hintText: 'ime@domena.ba', errorText: _greska?.fieldError('email')),
              validator: Validators.email,
            ),
            const SizedBox(height: 12),
            if (!_kodPoslan) FilledButton(onPressed: _radi ? null : _posaljiKod, child: const Text('Pošalji kod')),
          ]),
        ),
        if (_kodPoslan)
          Form(
            key: _resetForm,
            child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
              TextFormField(
                controller: _kod,
                keyboardType: TextInputType.number,
                maxLength: 6,
                decoration: InputDecoration(labelText: 'Kod iz e-maila *', hintText: '123456', errorText: _greska?.fieldError('kod')),
                validator: (v) => RegExp(r'^\d{6}$').hasMatch(v?.trim() ?? '') ? null : 'Kod mora imati tačno 6 cifara (npr. 123456).',
              ),
              TextFormField(
                controller: _lozinka,
                obscureText: true,
                decoration: InputDecoration(labelText: 'Nova lozinka *', errorText: _greska?.fieldError('novaLozinka')),
                validator: Validators.lozinka,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _potvrda,
                obscureText: true,
                decoration: InputDecoration(labelText: 'Potvrda nove lozinke *', errorText: _greska?.fieldError('novaLozinkaPotvrda')),
                validator: Validators.potvrda(() => _lozinka.text),
              ),
              const SizedBox(height: 20),
              FilledButton(onPressed: _radi ? null : _resetuj, child: const Text('Promijeni lozinku')),
              TextButton(onPressed: _radi ? null : _posaljiKod, child: const Text('Pošalji novi kod')),
            ]),
          ),
      ]),
    );
  }
}

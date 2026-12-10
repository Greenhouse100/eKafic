import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

class LoginScreen extends StatefulWidget {
  const LoginScreen({super.key});

  @override
  State<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends State<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _korisnickoIme = TextEditingController();
  final _lozinka = TextEditingController();
  bool _ucitava = false;
  bool _sakrijLozinku = true;
  String? _greska;

  @override
  void dispose() {
    _korisnickoIme.dispose();
    _lozinka.dispose();
    super.dispose();
  }

  Future<void> _prijava() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _ucitava = true;
      _greska = null;
    });
    try {
      await context.read<AuthProvider>().login(_korisnickoIme.text.trim(), _lozinka.text, samoOsoblje: true);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _ucitava = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final istekla = context.watch<AuthProvider>().sesijaJeIstekla;
    return Scaffold(
      backgroundColor: Theme.of(context).colorScheme.surfaceContainerLow,
      body: Center(
        child: SizedBox(
          width: 400,
          child: Card(
            child: Padding(
              padding: const EdgeInsets.all(32),
              child: Form(
                key: _formKey,
                child: Column(mainAxisSize: MainAxisSize.min, crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                  Icon(Icons.local_cafe, size: 56, color: Theme.of(context).colorScheme.primary),
                  const SizedBox(height: 8),
                  Text('eKafić', textAlign: TextAlign.center, style: Theme.of(context).textTheme.headlineMedium),
                  Text('Administracija', textAlign: TextAlign.center, style: Theme.of(context).textTheme.titleMedium),
                  const SizedBox(height: 24),
                  if (istekla && _greska == null) const ErrorBanner('Sesija je istekla. Prijavite se ponovo.'),
                  ErrorBanner(_greska),
                  TextFormField(
                    controller: _korisnickoIme,
                    decoration: const InputDecoration(labelText: 'Korisničko ime', prefixIcon: Icon(Icons.person_outline)),
                    validator: Validators.obavezno,
                    textInputAction: TextInputAction.next,
                  ),
                  const SizedBox(height: 16),
                  TextFormField(
                    controller: _lozinka,
                    obscureText: _sakrijLozinku,
                    decoration: InputDecoration(
                      labelText: 'Lozinka',
                      prefixIcon: const Icon(Icons.lock_outline),
                      suffixIcon: IconButton(
                        tooltip: _sakrijLozinku ? 'Prikaži lozinku' : 'Sakrij lozinku',
                        icon: Icon(_sakrijLozinku ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                        onPressed: () => setState(() => _sakrijLozinku = !_sakrijLozinku),
                      ),
                    ),
                    validator: Validators.obavezno,
                    onFieldSubmitted: (_) => _prijava(),
                  ),
                  const SizedBox(height: 24),
                  FilledButton(
                    onPressed: _ucitava ? null : _prijava,
                    child: Padding(
                      padding: const EdgeInsets.symmetric(vertical: 12),
                      child: _ucitava
                          ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                          : const Text('Prijava'),
                    ),
                  ),
                ]),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

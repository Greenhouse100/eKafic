import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'forgot_password_screen.dart';
import 'register_screen.dart';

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
  bool _sakrij = true;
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
      await context.read<AuthProvider>().login(_korisnickoIme.text.trim(), _lozinka.text, samoMobilni: true);
    } on ApiException catch (e) {
      if (mounted) setState(() => _greska = e.message);
    } finally {
      if (mounted) setState(() => _ucitava = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final istekla = context.watch<AuthProvider>().sesijaJeIstekla;
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: Form(
              key: _formKey,
              child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
                Icon(Icons.local_cafe, size: 72, color: scheme.primary),
                const SizedBox(height: 8),
                Text('eKafić', textAlign: TextAlign.center, style: Theme.of(context).textTheme.headlineLarge),
                Text('Rezerviši svoje mjesto u kafiću', textAlign: TextAlign.center, style: TextStyle(color: scheme.onSurfaceVariant)),
                const SizedBox(height: 32),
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
                  obscureText: _sakrij,
                  decoration: InputDecoration(
                    labelText: 'Lozinka',
                    prefixIcon: const Icon(Icons.lock_outline),
                    suffixIcon: IconButton(
                      icon: Icon(_sakrij ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                      onPressed: () => setState(() => _sakrij = !_sakrij),
                    ),
                  ),
                  validator: Validators.obavezno,
                  onFieldSubmitted: (_) => _prijava(),
                ),
                Align(
                  alignment: Alignment.centerRight,
                  child: TextButton(
                    onPressed: () => Navigator.push(context, MaterialPageRoute(builder: (_) => const ForgotPasswordScreen())),
                    child: const Text('Zaboravili ste lozinku?'),
                  ),
                ),
                const SizedBox(height: 8),
                FilledButton(
                  onPressed: _ucitava ? null : _prijava,
                  child: Padding(
                    padding: const EdgeInsets.symmetric(vertical: 12),
                    child: _ucitava
                        ? const SizedBox(height: 18, width: 18, child: CircularProgressIndicator(strokeWidth: 2))
                        : const Text('Prijava'),
                  ),
                ),
                const SizedBox(height: 12),
                OutlinedButton(
                  onPressed: () => Navigator.push(context, MaterialPageRoute(builder: (_) => const RegisterScreen())),
                  child: const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Text('Napravi novi nalog')),
                ),
              ]),
            ),
          ),
        ),
      ),
    );
  }
}

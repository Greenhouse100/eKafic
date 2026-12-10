import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import 'package:provider/provider.dart';

import 'omiljeni_screen.dart';
import 'profil_edit_screen.dart';

class ProfilScreen extends StatefulWidget {
  const ProfilScreen({super.key});

  @override
  State<ProfilScreen> createState() => _ProfilScreenState();
}

class _ProfilScreenState extends State<ProfilScreen> {
  int _verzijaSlike = DateTime.now().millisecondsSinceEpoch;

  Future<void> _promijeniSliku() async {
    final slika = await ImagePicker().pickImage(source: ImageSource.gallery, maxWidth: 1024, maxHeight: 1024, imageQuality: 85);
    final bytes = await slika?.readAsBytes();
    if (bytes == null || !mounted) return;
    if (bytes.length > maxSlikaBytes) {
      prikaziPoruku(context, 'Slika je prevelika. Dozvoljena veličina je najviše 2 MB.', greska: true);
      return;
    }
    try {
      await ProfilService().updateSlika(bytes);
      final korisnik = await ProfilService().get();
      if (!mounted) return;
      context.read<AuthProvider>().azurirajKorisnika(korisnik);
      setState(() => _verzijaSlike = DateTime.now().millisecondsSinceEpoch);
      prikaziPoruku(context, 'Slika profila je promijenjena.');
    } on ApiException catch (e) {
      if (mounted) prikaziPoruku(context, e.message, greska: true);
    }
  }

  Future<void> _odjava() async {
    if (await potvrdi(context, naslov: 'Odjava', poruka: 'Želite li se odjaviti?', potvrdaTekst: 'Odjavi se') && mounted) {
      await context.read<AuthProvider>().logout();
    }
  }

  @override
  Widget build(BuildContext context) {
    final k = context.watch<AuthProvider>().korisnik;
    if (k == null) return const SizedBox.shrink();
    final scheme = Theme.of(context).colorScheme;

    return Scaffold(
      appBar: AppBar(title: const Text('Profil')),
      body: ListView(padding: const EdgeInsets.all(16), children: [
        Center(
          child: Stack(children: [
            ApiImage(
              url: k.imaSliku ? ApiClient.instance.imageUrl('/korisnici/${k.id}/slika', version: _verzijaSlike) : null,
              width: 110,
              height: 110,
              borderRadius: 55,
              icon: Icons.person,
            ),
            Positioned(
              right: 0,
              bottom: 0,
              child: IconButton.filled(tooltip: 'Promijeni sliku', icon: const Icon(Icons.photo_camera, size: 18), onPressed: _promijeniSliku),
            ),
          ]),
        ),
        const SizedBox(height: 12),
        Text(k.imePrezime, textAlign: TextAlign.center, style: Theme.of(context).textTheme.titleLarge),
        Text('@${k.korisnickoIme}', textAlign: TextAlign.center, style: TextStyle(color: scheme.onSurfaceVariant)),
        const SizedBox(height: 20),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: Column(children: [
              InfoRow(icon: Icons.mail_outline, label: 'E-mail', value: k.email, labelWidth: 90),
              InfoRow(icon: Icons.phone_outlined, label: 'Telefon', value: k.telefon ?? '–', labelWidth: 90),
              InfoRow(icon: Icons.place_outlined, label: 'Grad', value: k.gradNaziv ?? '–', labelWidth: 90),
              InfoRow(icon: Icons.event_available, label: 'Član od', value: Fmt.datum(k.datumRegistracije), labelWidth: 90),
            ]),
          ),
        ),
        const SizedBox(height: 12),
        ListTile(
          leading: const Icon(Icons.edit_outlined),
          title: const Text('Uredi profil i lozinku'),
          trailing: const Icon(Icons.chevron_right),
          onTap: () async {
            final ok = await Navigator.push<bool>(context, MaterialPageRoute(builder: (_) => const ProfilEditScreen()));
            if (ok == true && context.mounted) prikaziPoruku(context, 'Profil je uspješno ažuriran.');
          },
        ),
        ListTile(
          leading: const Icon(Icons.favorite_border),
          title: const Text('Omiljeni kafići'),
          trailing: const Icon(Icons.chevron_right),
          onTap: () => Navigator.push(context, MaterialPageRoute(builder: (_) => const OmiljeniScreen())),
        ),
        const Divider(),
        ListTile(leading: Icon(Icons.logout, color: scheme.error), title: Text('Odjava', style: TextStyle(color: scheme.error)), onTap: _odjava),
      ]),
    );
  }
}

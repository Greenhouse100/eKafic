import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/zahtjevi_provider.dart';
import 'izvjestaji/izvjestaji_screen.dart';
import 'kafici/kafici_list_screen.dart';
import 'korisnici/korisnici_screen.dart';
import 'preporuke/preporuke_model_screen.dart';
import 'referentni/referentni_screen.dart';
import 'rezervacije/rezervacije_list_screen.dart';
import 'stolovi/raspored_screen.dart';

class _Sekcija {
  const _Sekcija(this.naziv, this.ikona, this.builder, {this.prikaziZahtjeve = false});

  final String naziv;
  final IconData ikona;
  final WidgetBuilder builder;

  /// Uz naziv sekcije se prikazuje broj novih zahtjeva za rezervaciju (na čekanju).
  final bool prikaziZahtjeve;
}

/// Glavni raspored: bočni meni + sadržaj. Svaka sekcija ima vlastiti Navigator, pa
/// detalji i forme otvoreni unutar sekcije zadržavaju bočni meni i imaju dugme "Nazad".
/// Administrator vidi sve sekcije, a radnik kafića samo raspored i zauzetost stolova svog kafića.
class MasterScreen extends StatefulWidget {
  const MasterScreen({super.key});

  @override
  State<MasterScreen> createState() => _MasterScreenState();
}

class _MasterScreenState extends State<MasterScreen> {
  static final _adminSekcije = [
    _Sekcija('Rezervacije', Icons.event_note_outlined, (_) => const RezervacijeListScreen(), prikaziZahtjeve: true),
    _Sekcija('Kafići', Icons.local_cafe_outlined, (_) => const KaficiListScreen()),
    _Sekcija('Raspored stolova', Icons.table_restaurant_outlined, (_) => const RasporedScreen()),
    _Sekcija('Korisnici', Icons.people_outline, (_) => const KorisniciScreen()),
    _Sekcija('Referentni podaci', Icons.label_outline, (_) => const ReferentniScreen()),
    _Sekcija('Izvještaji', Icons.description_outlined, (_) => const IzvjestajiScreen()),
    _Sekcija('Sistem preporuke', Icons.auto_awesome_outlined, (_) => const PreporukeModelScreen()),
  ];

  static final _radnikSekcije = [
    _Sekcija('Stolovi i zauzetost', Icons.table_restaurant_outlined, (_) => const RasporedScreen()),
  ];

  late final List<_Sekcija> _sekcije;
  late final List<GlobalKey<NavigatorState>> _navigatorKeys;
  late final ZahtjeviProvider _zahtjevi;
  late final bool _isAdmin;
  int _odabrana = 0;

  @override
  void initState() {
    super.initState();
    _isAdmin = context.read<AuthProvider>().isAdmin;
    _sekcije = _isAdmin ? _adminSekcije : _radnikSekcije;
    _navigatorKeys = List.generate(_sekcije.length, (_) => GlobalKey<NavigatorState>());
    _zahtjevi = context.read<ZahtjeviProvider>();
    if (_isAdmin) _zahtjevi.pokreni();
  }

  @override
  void dispose() {
    _zahtjevi.zaustavi();
    super.dispose();
  }

  void _odaberi(int index) {
    if (index == _odabrana) {
      // Ponovni klik vraća na početni ekran sekcije.
      _navigatorKeys[index].currentState?.popUntil((r) => r.isFirst);
    }
    setState(() => _odabrana = index);
  }

  Future<void> _odjava() async {
    if (await potvrdi(context, naslov: 'Odjava', poruka: 'Želite li se odjaviti iz aplikacije?', potvrdaTekst: 'Odjavi se')) {
      if (mounted) await context.read<AuthProvider>().logout();
    }
  }

  @override
  Widget build(BuildContext context) {
    final korisnik = context.watch<AuthProvider>().korisnik;
    final naCekanju = context.watch<ZahtjeviProvider>().brojNaCekanju;
    final scheme = Theme.of(context).colorScheme;

    return Scaffold(
      body: Row(children: [
        Container(
          width: 230,
          color: scheme.surfaceContainerLow,
          child: Column(crossAxisAlignment: CrossAxisAlignment.stretch, children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 24, 20, 16),
              child: Row(children: [
                Icon(Icons.local_cafe, color: scheme.primary, size: 30),
                const SizedBox(width: 10),
                Text('eKafić', style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.bold)),
              ]),
            ),
            for (var i = 0; i < _sekcije.length; i++)
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 2),
                child: ListTile(
                  selected: i == _odabrana,
                  selectedTileColor: scheme.secondaryContainer,
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(10)),
                  leading: Icon(_sekcije[i].ikona),
                  title: Text(_sekcije[i].naziv),
                  trailing: _isAdmin && _sekcije[i].prikaziZahtjeve && naCekanju > 0
                      ? Tooltip(
                          message: naCekanju == 1 ? '1 zahtjev čeka potvrdu' : '$naCekanju zahtjeva čeka potvrdu',
                          child: Badge(label: Text('$naCekanju')),
                        )
                      : null,
                  onTap: () => _odaberi(i),
                ),
              ),
            const Spacer(),
            const Divider(height: 1),
            // Uži razmaci kako bi ime i uloga stali u bočni meni od 230 px bez lomljenja riječi.
            ListTile(
              contentPadding: const EdgeInsets.symmetric(horizontal: 12),
              horizontalTitleGap: 10,
              leading: const CircleAvatar(radius: 16, child: Icon(Icons.person, size: 18)),
              title: Text(korisnik?.imePrezime ?? '', maxLines: 2, overflow: TextOverflow.ellipsis),
              subtitle: Text(
                korisnik == null
                    ? ''
                    : korisnik.isRadnik
                        ? 'Radnik · ${korisnik.kaficNaziv ?? ''}'
                        : Uloge.naziv(korisnik.uloga),
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
              ),
              trailing: IconButton(
                tooltip: 'Odjava',
                visualDensity: VisualDensity.compact,
                icon: const Icon(Icons.logout),
                onPressed: _odjava,
              ),
            ),
            const SizedBox(height: 8),
          ]),
        ),
        const VerticalDivider(width: 1),
        Expanded(
          child: IndexedStack(
            index: _odabrana,
            children: [
              for (var i = 0; i < _sekcije.length; i++)
                Navigator(
                  key: _navigatorKeys[i],
                  onGenerateRoute: (_) => MaterialPageRoute(builder: _sekcije[i].builder),
                ),
            ],
          ),
        ),
      ]),
    );
  }
}

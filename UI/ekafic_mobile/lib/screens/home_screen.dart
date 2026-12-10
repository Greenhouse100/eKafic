import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import '../providers/notifikacije_provider.dart';
import 'kafici/kafici_screen.dart';
import 'obavijesti_screen.dart';
import 'preporuke_screen.dart';
import 'profil/profil_screen.dart';
import 'rezervacije/moje_rezervacije_screen.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key});

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  int _index = 0;
  late final NotifikacijeProvider _notifikacije;
  final _rezervacijeKey = GlobalKey<MojeRezervacijeScreenState>();

  @override
  void initState() {
    super.initState();
    _notifikacije = context.read<NotifikacijeProvider>()..pokreni();
  }

  @override
  void dispose() {
    _notifikacije.zaustavi();
    super.dispose();
  }

  void _odaberi(int i) {
    setState(() => _index = i);
    if (i == 1) _rezervacijeKey.currentState?.osvjezi();
  }

  @override
  Widget build(BuildContext context) {
    final neprocitane = context.watch<NotifikacijeProvider>().brojNeprocitanih;
    return Scaffold(
      body: IndexedStack(index: _index, children: [
        KaficiScreen(onRezervisano: () => _odaberi(1)),
        MojeRezervacijeScreen(key: _rezervacijeKey),
        PreporukeScreen(onRezervisano: () => _odaberi(1)),
        const ObavijestiScreen(),
        const ProfilScreen(),
      ]),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _index,
        onDestinationSelected: _odaberi,
        destinations: [
          const NavigationDestination(icon: Icon(Icons.local_cafe_outlined), selectedIcon: Icon(Icons.local_cafe), label: 'Kafići'),
          const NavigationDestination(icon: Icon(Icons.event_note_outlined), selectedIcon: Icon(Icons.event_note), label: 'Rezervacije'),
          const NavigationDestination(icon: Icon(Icons.star_outline), selectedIcon: Icon(Icons.star), label: 'Preporuke'),
          NavigationDestination(
            icon: Badge(isLabelVisible: neprocitane > 0, label: Text('$neprocitane'), child: const Icon(Icons.notifications_outlined)),
            selectedIcon: Badge(isLabelVisible: neprocitane > 0, label: Text('$neprocitane'), child: const Icon(Icons.notifications)),
            label: 'Obavijesti',
          ),
          const NavigationDestination(icon: Icon(Icons.person_outline), selectedIcon: Icon(Icons.person), label: 'Profil'),
        ],
      ),
    );
  }
}

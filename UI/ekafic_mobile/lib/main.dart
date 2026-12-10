import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'providers/notifikacije_provider.dart';
import 'screens/auth/login_screen.dart';
import 'screens/home_screen.dart';
import 'screens/radnik/radnik_stolovi_screen.dart';

/// Adresa API-ja; za Android emulator podrazumijevano 10.0.2.2.
/// Može se promijeniti: flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5000
const String apiBaseUrl = String.fromEnvironment('API_BASE_URL', defaultValue: 'http://10.0.2.2:5000');

void main() {
  ApiClient.instance.configure(apiBaseUrl);
  runApp(
    MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => AuthProvider()),
        ChangeNotifierProvider(create: (_) => NotifikacijeProvider()),
      ],
      child: const EKaficMobileApp(),
    ),
  );
}

class EKaficMobileApp extends StatelessWidget {
  const EKaficMobileApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'eKafić',
      debugShowCheckedModeBanner: false,
      theme: ekaficTheme(),
      home: Consumer<AuthProvider>(
        builder: (_, auth, _) => !auth.prijavljen
            ? const LoginScreen()
            // Radnik kafića na telefonu vidi samo stolove svog kafića (zauzet / slobodan).
            : auth.korisnik!.isRadnik
                ? const RadnikStoloviScreen()
                : const HomeScreen(),
      ),
    );
  }
}

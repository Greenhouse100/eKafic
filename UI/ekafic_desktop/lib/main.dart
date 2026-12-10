import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/material.dart';
import 'package:provider/provider.dart';

import 'providers/zahtjevi_provider.dart';
import 'screens/login_screen.dart';
import 'screens/master_screen.dart';

/// Adresa API-ja: flutter run --dart-define=API_BASE_URL=http://localhost:5000
const String apiBaseUrl = String.fromEnvironment('API_BASE_URL', defaultValue: 'http://localhost:5000');

void main() {
  ApiClient.instance.configure(apiBaseUrl);
  runApp(
    MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => AuthProvider()),
        ChangeNotifierProvider(create: (_) => ZahtjeviProvider()),
      ],
      child: const EKaficDesktopApp(),
    ),
  );
}

class EKaficDesktopApp extends StatelessWidget {
  const EKaficDesktopApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'eKafić – Administracija',
      debugShowCheckedModeBanner: false,
      theme: ekaficTheme(),
      home: Consumer<AuthProvider>(
        builder: (_, auth, _) => auth.prijavljen ? const MasterScreen() : const LoginScreen(),
      ),
    );
  }
}

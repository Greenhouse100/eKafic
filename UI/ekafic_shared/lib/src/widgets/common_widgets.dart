import 'package:flutter/material.dart';

import '../api/api_client.dart';
import '../models/models.dart';

/// Slika sa API-ja (učitava se sa JWT headerom). Ako slika ne postoji, prikazuje se placeholder.
class ApiImage extends StatelessWidget {
  const ApiImage({super.key, required this.url, this.width, this.height, this.fit = BoxFit.cover, this.borderRadius = 8, this.icon});

  final String? url;
  final double? width;
  final double? height;
  final BoxFit fit;
  final double borderRadius;
  final IconData? icon;

  @override
  Widget build(BuildContext context) {
    final placeholder = Container(
      width: width,
      height: height,
      color: Theme.of(context).colorScheme.surfaceContainerHighest,
      alignment: Alignment.center,
      child: Icon(icon ?? Icons.local_cafe_outlined, color: Theme.of(context).colorScheme.outline),
    );

    return ClipRRect(
      borderRadius: BorderRadius.circular(borderRadius),
      child: url == null
          ? placeholder
          : Image.network(
              url!,
              width: width,
              height: height,
              fit: fit,
              headers: ApiClient.instance.authHeaders,
              errorBuilder: (_, _, _) => placeholder,
            ),
    );
  }
}

class StatusBadge extends StatelessWidget {
  const StatusBadge(this.status, {super.key});

  final StatusRezervacije status;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final (Color bg, Color fg, IconData icon) = switch (status) {
      StatusRezervacije.naCekanju => (scheme.tertiaryContainer, scheme.onTertiaryContainer, Icons.hourglass_top),
      StatusRezervacije.potvrdjena => (scheme.primaryContainer, scheme.onPrimaryContainer, Icons.check_circle_outline),
      StatusRezervacije.zavrsena => (scheme.secondaryContainer, scheme.onSecondaryContainer, Icons.done_all),
      StatusRezervacije.otkazana => (scheme.surfaceContainerHighest, scheme.onSurfaceVariant, Icons.cancel_outlined),
      StatusRezervacije.odbijena => (scheme.errorContainer, scheme.onErrorContainer, Icons.block),
    };

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(color: bg, borderRadius: BorderRadius.circular(20)),
      child: Row(mainAxisSize: MainAxisSize.min, children: [
        Icon(icon, size: 14, color: fg),
        const SizedBox(width: 4),
        Text(status.naziv, style: TextStyle(color: fg, fontSize: 12, fontWeight: FontWeight.w600)),
      ]),
    );
  }
}

class StarRating extends StatelessWidget {
  const StarRating({super.key, required this.value, this.size = 16, this.onChanged});

  final double value;
  final double size;
  final ValueChanged<int>? onChanged;

  @override
  Widget build(BuildContext context) {
    final color = Colors.amber.shade700;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: List.generate(5, (i) {
        final icon = value >= i + 1 ? Icons.star : (value >= i + 0.5 ? Icons.star_half : Icons.star_border);
        final star = Icon(icon, size: size, color: color);
        return onChanged == null
            ? star
            : InkWell(
                customBorder: const CircleBorder(),
                onTap: () => onChanged!(i + 1),
                child: Padding(padding: const EdgeInsets.all(2), child: star),
              );
      }),
    );
  }
}

/// Red sa ikonom, labelom i vrijednošću (poravnato u dvije kolone).
class InfoRow extends StatelessWidget {
  const InfoRow({super.key, required this.icon, required this.label, required this.value, this.labelWidth = 120});

  final IconData icon;
  final String label;
  final String value;
  final double labelWidth;

  @override
  Widget build(BuildContext context) {
    final muted = Theme.of(context).colorScheme.onSurfaceVariant;
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 5),
      child: Row(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Icon(icon, size: 18, color: muted),
        const SizedBox(width: 8),
        SizedBox(width: labelWidth, child: Text(label, style: TextStyle(color: muted))),
        Expanded(child: Text(value)),
      ]),
    );
  }
}

/// Poruka greške ispod forme (npr. greška koja nije vezana za jedno polje).
class ErrorBanner extends StatelessWidget {
  const ErrorBanner(this.message, {super.key});

  final String? message;

  @override
  Widget build(BuildContext context) {
    if (message == null) return const SizedBox.shrink();
    final scheme = Theme.of(context).colorScheme;
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.symmetric(vertical: 8),
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(color: scheme.errorContainer, borderRadius: BorderRadius.circular(8)),
      child: Row(children: [
        Icon(Icons.error_outline, color: scheme.onErrorContainer),
        const SizedBox(width: 8),
        Expanded(child: Text(message!, style: TextStyle(color: scheme.onErrorContainer))),
      ]),
    );
  }
}

class EmptyState extends StatelessWidget {
  const EmptyState({super.key, required this.text, this.icon = Icons.inbox_outlined});

  final String text;
  final IconData icon;

  @override
  Widget build(BuildContext context) {
    final muted = Theme.of(context).colorScheme.outline;
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          Icon(icon, size: 48, color: muted),
          const SizedBox(height: 12),
          Text(text, textAlign: TextAlign.center, style: TextStyle(color: muted)),
        ]),
      ),
    );
  }
}

/// Paginacija: "Prikazano X–Y od Z" + dugmad za prethodnu/sljedeću stranicu.
class Pager extends StatelessWidget {
  const Pager({super.key, required this.page, required this.pageSize, required this.totalCount, required this.onPage});

  final int page;
  final int pageSize;
  final int totalCount;
  final ValueChanged<int> onPage;

  @override
  Widget build(BuildContext context) {
    final totalPages = totalCount == 0 ? 1 : (totalCount + pageSize - 1) ~/ pageSize;
    final od = totalCount == 0 ? 0 : (page - 1) * pageSize + 1;
    final doZ = (page * pageSize).clamp(0, totalCount);
    return Row(children: [
      Text('Prikazano $od–$doZ od $totalCount', style: TextStyle(color: Theme.of(context).colorScheme.onSurfaceVariant)),
      const Spacer(),
      IconButton(
        tooltip: 'Prethodna stranica',
        onPressed: page > 1 ? () => onPage(page - 1) : null,
        icon: const Icon(Icons.chevron_left),
      ),
      Text('$page / $totalPages'),
      IconButton(
        tooltip: 'Sljedeća stranica',
        onPressed: page < totalPages ? () => onPage(page + 1) : null,
        icon: const Icon(Icons.chevron_right),
      ),
    ]);
  }
}

/// Dijalog za potvrdu nepovratne akcije (brisanje, otkazivanje, slanje zahtjeva...).
Future<bool> potvrdi(BuildContext context,
    {required String naslov, required String poruka, String potvrdaTekst = 'Potvrdi', bool opasno = false}) async {
  final rezultat = await showDialog<bool>(
    context: context,
    builder: (ctx) => AlertDialog(
      title: Text(naslov),
      content: Text(poruka),
      actions: [
        TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Odustani')),
        FilledButton(
          style: opasno ? FilledButton.styleFrom(backgroundColor: Theme.of(ctx).colorScheme.error) : null,
          onPressed: () => Navigator.pop(ctx, true),
          child: Text(potvrdaTekst),
        ),
      ],
    ),
  );
  return rezultat ?? false;
}

void prikaziPoruku(BuildContext context, String poruka, {bool greska = false}) {
  final scheme = Theme.of(context).colorScheme;
  ScaffoldMessenger.of(context)
    ..hideCurrentSnackBar()
    ..showSnackBar(SnackBar(
      content: Text(poruka),
      backgroundColor: greska ? scheme.error : null,
      behavior: SnackBarBehavior.floating,
    ));
}

/// Tema aplikacije: jednostavan i miran izgled – bijela pozadina, jedna kafa-boja za akcente,
/// kartice sa tankim okvirom umjesto sjenki i bez jarkih ili providnih elemenata.
ThemeData ekaficTheme() {
  final scheme = ColorScheme.fromSeed(
    seedColor: const Color(0xFF6F4E37),
    dynamicSchemeVariant: DynamicSchemeVariant.neutral,
  ).copyWith(surface: Colors.white);
  final radius = BorderRadius.circular(10);
  final okvir = BorderSide(color: scheme.outlineVariant);

  return ThemeData(
    colorScheme: scheme,
    useMaterial3: true,
    scaffoldBackgroundColor: Colors.white,
    appBarTheme: AppBarTheme(
      backgroundColor: Colors.white,
      foregroundColor: scheme.onSurface,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleTextStyle: TextStyle(fontSize: 20, fontWeight: FontWeight.w600, color: scheme.onSurface),
    ),
    cardTheme: CardThemeData(
      margin: EdgeInsets.zero,
      elevation: 0,
      color: Colors.white,
      shape: RoundedRectangleBorder(borderRadius: radius, side: okvir),
    ),
    inputDecorationTheme: InputDecorationTheme(
      isDense: true,
      border: OutlineInputBorder(borderRadius: radius),
      enabledBorder: OutlineInputBorder(borderRadius: radius, borderSide: okvir),
    ),
    filledButtonTheme: FilledButtonThemeData(style: FilledButton.styleFrom(shape: RoundedRectangleBorder(borderRadius: radius))),
    outlinedButtonTheme: OutlinedButtonThemeData(style: OutlinedButton.styleFrom(shape: RoundedRectangleBorder(borderRadius: radius))),
    dividerTheme: DividerThemeData(color: scheme.outlineVariant, space: 1),
    chipTheme: ChipThemeData(shape: RoundedRectangleBorder(borderRadius: radius), side: okvir),
    navigationBarTheme: NavigationBarThemeData(
      backgroundColor: Colors.white,
      indicatorColor: scheme.secondaryContainer,
      elevation: 0,
    ),
    dialogTheme: DialogThemeData(backgroundColor: Colors.white, shape: RoundedRectangleBorder(borderRadius: radius)),
    snackBarTheme: const SnackBarThemeData(behavior: SnackBarBehavior.floating),
  );
}

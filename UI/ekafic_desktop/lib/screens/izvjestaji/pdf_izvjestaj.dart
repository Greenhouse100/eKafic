import 'package:ekafic_shared/ekafic_shared.dart';
import 'package:flutter/services.dart';
import 'package:pdf/pdf.dart';
import 'package:pdf/widgets.dart' as pw;

/// Podaci izvještaja u tabelarnom obliku (isti se koriste za pregled u aplikaciji i za PDF).
class IzvjestajTabela {
  IzvjestajTabela({required this.naslov, required this.zaglavlje, required this.redovi, this.graf, this.napomena});

  final String naslov;
  final List<String> zaglavlje;
  final List<List<String>> redovi;

  /// Opcionalno objašnjenje kako su izračunate vrijednosti (prikazuje se ispod tabele).
  final String? napomena;

  /// Opcionalni horizontalni graf: (naziv, vrijednost 0–100).
  final List<(String, double)>? graf;
}

class PdfIzvjestaj {
  PdfIzvjestaj._();

  /// Generiše PDF; koristi DejaVu Sans font kako bi se ispravno prikazala slova č, ć, đ, š, ž.
  static Future<Uint8List> generisi(IzvjestajTabela tabela, {required DateTime od, required DateTime doDatuma, String? grad}) async {
    final regular = pw.Font.ttf(await rootBundle.load('assets/fonts/DejaVuSans.ttf'));
    final bold = pw.Font.ttf(await rootBundle.load('assets/fonts/DejaVuSans-Bold.ttf'));
    final doc = pw.Document(theme: pw.ThemeData.withFont(base: regular, bold: bold), title: tabela.naslov, author: 'eKafić');

    final akcent = PdfColor.fromHex('#6F4E37');

    doc.addPage(pw.MultiPage(
      pageFormat: PdfPageFormat.a4.landscape,
      margin: const pw.EdgeInsets.all(32),
      header: (ctx) => pw.Container(
        padding: const pw.EdgeInsets.only(bottom: 8),
        decoration: pw.BoxDecoration(border: pw.Border(bottom: pw.BorderSide(color: akcent, width: 1.5))),
        child: pw.Row(mainAxisAlignment: pw.MainAxisAlignment.spaceBetween, children: [
          pw.Text('eKafić – Administracija', style: pw.TextStyle(color: akcent, fontWeight: pw.FontWeight.bold)),
          pw.Text('Generisano: ${Fmt.datumVrijeme(DateTime.now())}', style: const pw.TextStyle(fontSize: 9)),
        ]),
      ),
      footer: (ctx) => pw.Align(
        alignment: pw.Alignment.centerRight,
        child: pw.Text('Stranica ${ctx.pageNumber} od ${ctx.pagesCount}', style: const pw.TextStyle(fontSize: 9)),
      ),
      build: (ctx) => [
        pw.SizedBox(height: 12),
        pw.Text(tabela.naslov, style: pw.TextStyle(fontSize: 20, fontWeight: pw.FontWeight.bold)),
        pw.SizedBox(height: 4),
        pw.Text('Period: ${Fmt.datum(od)} – ${Fmt.datum(doDatuma)} · ${grad ?? 'Svi gradovi'}', style: const pw.TextStyle(fontSize: 11)),
        pw.SizedBox(height: 16),
        if (tabela.graf != null && tabela.graf!.isNotEmpty) ...[
          for (final (naziv, vrijednost) in tabela.graf!.take(10))
            pw.Padding(
              padding: const pw.EdgeInsets.only(bottom: 4),
              child: pw.Row(children: [
                pw.SizedBox(width: 170, child: pw.Text(naziv, style: const pw.TextStyle(fontSize: 9), maxLines: 1)),
                pw.Container(width: 3.5 * vrijednost.clamp(0, 100), height: 10, color: akcent),
                pw.SizedBox(width: 6),
                pw.Text('${vrijednost.toStringAsFixed(1)} %', style: const pw.TextStyle(fontSize: 9)),
              ]),
            ),
          pw.SizedBox(height: 16),
        ],
        if (tabela.redovi.isEmpty)
          pw.Text('Nema podataka za odabrani period.')
        else
          pw.TableHelper.fromTextArray(
            headers: tabela.zaglavlje,
            data: tabela.redovi,
            headerStyle: pw.TextStyle(fontWeight: pw.FontWeight.bold, color: PdfColors.white, fontSize: 10),
            headerDecoration: pw.BoxDecoration(color: akcent),
            cellStyle: const pw.TextStyle(fontSize: 10),
            oddRowDecoration: const pw.BoxDecoration(color: PdfColors.grey100),
            cellAlignment: pw.Alignment.centerLeft,
            border: pw.TableBorder.all(color: PdfColors.grey400, width: 0.5),
          ),
        if (tabela.napomena != null) ...[
          pw.SizedBox(height: 10),
          pw.Text(tabela.napomena!, style: const pw.TextStyle(fontSize: 9, color: PdfColors.grey700)),
        ],
      ],
    ));

    return doc.save();
  }
}

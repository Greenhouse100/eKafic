import 'dart:convert';

import 'package:http/http.dart' as http;

/// Greška koju vraća API (standardizovan ErrorResponse: message + errors po polju).
class ApiException implements Exception {
  ApiException(this.message, {this.statusCode, Map<String, List<String>>? fieldErrors})
      : fieldErrors = fieldErrors ?? const {};

  final String message;
  final int? statusCode;
  final Map<String, List<String>> fieldErrors;

  /// Prva poruka za polje (ključ u camelCase formatu, npr. "brojOsoba").
  String? fieldError(String field) {
    final errors = fieldErrors[field];
    return errors == null || errors.isEmpty ? null : errors.first;
  }

  @override
  String toString() => message;
}

/// HTTP klijent za eKafić API. Adresa API-ja se zadaje pri pokretanju aplikacije
/// (flutter run --dart-define=API_BASE_URL=...), a JWT token se dodaje na svaki zahtjev.
class ApiClient {
  ApiClient._();

  static final ApiClient instance = ApiClient._();

  static const Duration _timeout = Duration(seconds: 30);

  final http.Client _http = http.Client();
  String _baseUrl = '';
  String? _token;

  /// Poziva se kada API vrati 401 (npr. istekao token), kako bi aplikacija vratila korisnika na prijavu.
  void Function()? onUnauthorized;

  String get baseUrl => _baseUrl;
  String? get token => _token;

  void configure(String baseUrl) {
    _baseUrl = baseUrl.endsWith('/') ? baseUrl.substring(0, baseUrl.length - 1) : baseUrl;
  }

  void setToken(String? token) => _token = token;

  Map<String, String> get authHeaders => {if (_token != null) 'Authorization': 'Bearer $_token'};

  Uri uri(String path, [Map<String, dynamic>? query]) {
    final params = <String, String>{};
    query?.forEach((key, value) {
      if (value == null) return;
      if (value is String && value.trim().isEmpty) return;
      params[key] = value is DateTime ? formatApiDate(value) : value.toString();
    });
    return Uri.parse('$_baseUrl/api$path').replace(queryParameters: params.isEmpty ? null : params);
  }

  /// URL slike sa API-ja (slike se učitavaju sa autorizacijskim headerom, vidi ApiImage).
  String imageUrl(String path, {int? version}) => '$_baseUrl/api$path${version != null ? '?v=$version' : ''}';

  Future<dynamic> get(String path, [Map<String, dynamic>? query]) =>
      _send(() => _http.get(uri(path, query), headers: _headers()));

  Future<dynamic> post(String path, [Object? body]) =>
      _send(() => _http.post(uri(path), headers: _headers(), body: jsonEncode(body ?? {})));

  Future<dynamic> put(String path, [Object? body]) =>
      _send(() => _http.put(uri(path), headers: _headers(), body: jsonEncode(body ?? {})));

  Future<dynamic> delete(String path) => _send(() => _http.delete(uri(path), headers: _headers()));

  Map<String, String> _headers() => {'Content-Type': 'application/json; charset=utf-8', ...authHeaders};

  Future<dynamic> _send(Future<http.Response> Function() request) async {
    http.Response response;
    try {
      response = await request().timeout(_timeout);
    } catch (_) {
      throw ApiException('Server nije dostupan. Provjerite da li je API pokrenut i pokušajte ponovo.');
    }

    final body = utf8.decode(response.bodyBytes);
    final decoded = body.isEmpty ? null : _tryDecode(body);

    if (response.statusCode >= 200 && response.statusCode < 300) {
      return decoded;
    }

    if (response.statusCode == 401 && _token != null) {
      onUnauthorized?.call();
    }

    throw _toException(response.statusCode, decoded);
  }

  static dynamic _tryDecode(String body) {
    try {
      return jsonDecode(body);
    } catch (_) {
      return null;
    }
  }

  static ApiException _toException(int status, dynamic decoded) {
    final fallback = switch (status) {
      401 => 'Sesija je istekla ili niste prijavljeni. Prijavite se ponovo.',
      403 => 'Nemate pravo pristupa ovoj akciji.',
      404 => 'Traženi zapis nije pronađen.',
      _ => 'Došlo je do greške (kod $status). Pokušajte ponovo.',
    };

    if (decoded is Map<String, dynamic>) {
      final fieldErrors = <String, List<String>>{};
      final errors = decoded['errors'];
      if (errors is Map) {
        errors.forEach((key, value) {
          if (value is List) fieldErrors[key.toString()] = value.map((e) => e.toString()).toList();
        });
      }
      final message = decoded['message']?.toString();
      return ApiException(message == null || message.isEmpty ? fallback : message,
          statusCode: status, fieldErrors: fieldErrors);
    }

    return ApiException(fallback, statusCode: status);
  }
}

/// Trenutak u vremenu (npr. početak rezervacije) šalje se API-ju u UTC-u (ISO 8601 sa oznakom "Z").
String formatApiDate(DateTime d) => d.toUtc().toIso8601String();

/// Kalendarski datum (npr. filter "od–do") šalje se bez vremena, u formatu yyyy-MM-dd.
String formatApiDan(DateTime d) =>
    '${d.year.toString().padLeft(4, '0')}-${d.month.toString().padLeft(2, '0')}-${d.day.toString().padLeft(2, '0')}';

/// Parsira vrijeme iz API-ja (UTC, sa oznakom "Z") i pretvara ga u lokalno vrijeme uređaja.
DateTime parseApiDate(dynamic value) => DateTime.parse(value as String).toLocal();

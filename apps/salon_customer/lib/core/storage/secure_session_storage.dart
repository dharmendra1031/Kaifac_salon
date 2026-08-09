import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class SecureSessionStorage {
  SecureSessionStorage(this._storage);

  static const String _accessTokenKey = 'customer_access_token';
  static const String _localeKey = 'customer_locale';

  final FlutterSecureStorage _storage;

  Future<String?> readAccessToken() async {
    final value = (await _storage.read(key: _accessTokenKey))?.trim();
    if (value == null || value.isEmpty) {
      await _storage.delete(key: _accessTokenKey);
      return null;
    }
    return value;
  }

  Future<void> writeAccessToken(String token) async {
    final normalized = token.trim();
    if (normalized.isEmpty) {
      throw ArgumentError.value(
        token,
        'token',
        'Access token cannot be empty.',
      );
    }
    await _storage.write(key: _accessTokenKey, value: normalized);
  }

  Future<void> clearAccessToken() => _storage.delete(key: _accessTokenKey);

  Future<String?> readLocale() async {
    final value = (await _storage.read(key: _localeKey))?.trim().toLowerCase();
    return value == 'en' || value == 'ar' ? value : null;
  }

  Future<void> writeLocale(String languageCode) {
    final normalized = languageCode.trim().toLowerCase();
    if (normalized != 'en' && normalized != 'ar') {
      throw ArgumentError.value(
        languageCode,
        'languageCode',
        'Language must be en or ar.',
      );
    }
    return _storage.write(key: _localeKey, value: normalized);
  }
}

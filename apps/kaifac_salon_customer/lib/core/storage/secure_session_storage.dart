import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class SecureSessionStorage {
  SecureSessionStorage(this._storage);

  static const String _accessTokenKey = 'customer_access_token';
  static const String _localeKey = 'customer_locale';

  final FlutterSecureStorage _storage;

  Future<String?> readAccessToken() => _storage.read(key: _accessTokenKey);

  Future<void> writeAccessToken(String token) =>
      _storage.write(key: _accessTokenKey, value: token.trim());

  Future<void> clearAccessToken() => _storage.delete(key: _accessTokenKey);

  Future<String?> readLocale() => _storage.read(key: _localeKey);

  Future<void> writeLocale(String languageCode) =>
      _storage.write(key: _localeKey, value: languageCode.trim().toLowerCase());
}

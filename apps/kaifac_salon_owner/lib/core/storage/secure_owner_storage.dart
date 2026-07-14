import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class SecureOwnerStorage {
  SecureOwnerStorage(this._storage);

  static const String _accessTokenKey = 'owner_access_token';
  static const String _expiresAtKey = 'owner_access_token_expires_at';
  static const String _localeKey = 'owner_locale';

  final FlutterSecureStorage _storage;

  Future<String?> readAccessToken() => _storage.read(key: _accessTokenKey);

  Future<DateTime?> readExpiresAtUtc() async {
    final value = await _storage.read(key: _expiresAtKey);
    return value == null ? null : DateTime.tryParse(value)?.toUtc();
  }

  Future<void> saveSession({
    required String accessToken,
    required DateTime expiresAtUtc,
  }) async {
    await _storage.write(key: _accessTokenKey, value: accessToken.trim());
    await _storage.write(
      key: _expiresAtKey,
      value: expiresAtUtc.toUtc().toIso8601String(),
    );
  }

  Future<void> clearSession() async {
    await _storage.delete(key: _accessTokenKey);
    await _storage.delete(key: _expiresAtKey);
  }

  Future<String?> readLocale() => _storage.read(key: _localeKey);

  Future<void> writeLocale(String languageCode) =>
      _storage.write(key: _localeKey, value: languageCode.trim().toLowerCase());
}

import 'package:flutter_secure_storage/flutter_secure_storage.dart';

class SecureOwnerStorage {
  SecureOwnerStorage(this._storage);

  static const String _accessTokenKey = 'owner_access_token';
  static const String _expiresAtKey = 'owner_access_token_expires_at';
  static const String _localeKey = 'owner_locale';

  final FlutterSecureStorage _storage;

  Future<String?> readAccessToken() async {
    final value = (await _storage.read(key: _accessTokenKey))?.trim();
    if (value == null || value.isEmpty) return null;
    return value;
  }

  Future<DateTime?> readExpiresAtUtc() async {
    final value = await _storage.read(key: _expiresAtKey);
    return value == null ? null : DateTime.tryParse(value)?.toUtc();
  }

  Future<void> saveSession({
    required String accessToken,
    required DateTime expiresAtUtc,
  }) async {
    final normalizedToken = accessToken.trim();
    if (normalizedToken.isEmpty) {
      throw ArgumentError.value(
        accessToken,
        'accessToken',
        'Access token cannot be empty.',
      );
    }
    if (!expiresAtUtc.toUtc().isAfter(DateTime.now().toUtc())) {
      throw ArgumentError.value(
        expiresAtUtc,
        'expiresAtUtc',
        'Session expiry must be in the future.',
      );
    }

    await _storage.write(key: _accessTokenKey, value: normalizedToken);
    try {
      await _storage.write(
        key: _expiresAtKey,
        value: expiresAtUtc.toUtc().toIso8601String(),
      );
    } catch (_) {
      try {
        await _storage.delete(key: _accessTokenKey);
      } catch (_) {
        // Restore will reject a token without a valid expiry and clear it later.
      }
      rethrow;
    }
  }

  Future<void> clearSession() async {
    Object? firstError;
    StackTrace? firstStackTrace;
    try {
      await _storage.delete(key: _accessTokenKey);
    } catch (error, stackTrace) {
      firstError = error;
      firstStackTrace = stackTrace;
    }

    try {
      await _storage.delete(key: _expiresAtKey);
    } catch (error, stackTrace) {
      firstError ??= error;
      firstStackTrace ??= stackTrace;
    }

    if (firstError != null) {
      Error.throwWithStackTrace(
        firstError,
        firstStackTrace ?? StackTrace.current,
      );
    }
  }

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

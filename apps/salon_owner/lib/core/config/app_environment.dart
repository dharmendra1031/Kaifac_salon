import 'package:flutter/foundation.dart';

abstract final class AppEnvironment {
  static const String _configuredApiBaseUrl = String.fromEnvironment(
    'API_BASE_URL',
  );

  static String get apiBaseUrl {
    final configured = _configuredApiBaseUrl.trim();
    if (configured.isNotEmpty) {
      final url = Uri.tryParse(configured);
      if (url == null ||
          !url.hasAuthority ||
          (url.scheme != 'http' && url.scheme != 'https')) {
        throw StateError('API_BASE_URL must be a valid HTTP(S) URL.');
      }
      if ((kReleaseMode || kProfileMode) && url.scheme != 'https') {
        throw StateError('Release builds require an HTTPS API_BASE_URL.');
      }
      return configured;
    }

    if (kReleaseMode || kProfileMode) {
      throw StateError(
        'API_BASE_URL must be configured for profile and release builds.',
      );
    }

    if (kIsWeb) return 'http://localhost:5001';
    return defaultTargetPlatform == TargetPlatform.android
        ? 'http://10.0.2.2:5001'
        : 'http://localhost:5001';
  }

  static const bool enableNetworkLogs = bool.fromEnvironment(
    'ENABLE_NETWORK_LOGS',
    defaultValue: false,
  );

  static const String salonCode = String.fromEnvironment('SALON_CODE');
}

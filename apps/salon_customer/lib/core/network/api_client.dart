import 'package:salon_app_core/salon_app_core.dart';

import '../storage/secure_session_storage.dart';

export 'package:salon_app_core/salon_app_core.dart' show ApiFailure;

class ApiClient extends SalonApiClient {
  ApiClient({
    required super.baseUrl,
    required SecureSessionStorage storage,
    super.enableLogs = false,
  }) : super(
         readToken: storage.readAccessToken,
         clearSession: storage.clearAccessToken,
       );
}

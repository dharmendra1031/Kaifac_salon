import 'package:salon_app_core/salon_app_core.dart';

import '../storage/secure_owner_storage.dart';

export 'package:salon_app_core/salon_app_core.dart' show ApiFailure;

class ApiClient extends SalonApiClient {
  ApiClient({
    required super.baseUrl,
    required SecureOwnerStorage storage,
    super.enableLogs = false,
  }) : super(
         readToken: storage.readAccessToken,
         clearSession: storage.clearSession,
         shouldAttachToken: (path) => !path.endsWith('/api/auth/login'),
       );
}

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:get/get.dart';

import '../core/config/app_environment.dart';
import '../core/network/api_client.dart';
import '../core/notifications/push_notification_gateway.dart';
import '../core/storage/secure_owner_storage.dart';
import '../features/session/data/owner_session_repository_impl.dart';
import '../features/session/domain/owner_session_repository.dart';
import '../features/session/presentation/owner_session_controller.dart';
import '../features/dashboard/data/owner_dashboard_repository.dart';
import '../features/dashboard/presentation/owner_dashboard_controller.dart';
import 'owner_branding_controller.dart';

class OwnerInitialBinding extends Bindings {
  @override
  void dependencies() {
    final storage = SecureOwnerStorage(const FlutterSecureStorage());
    Get.put<SecureOwnerStorage>(storage, permanent: true);
    Get.put<ApiClient>(
      ApiClient(
        baseUrl: AppEnvironment.apiBaseUrl,
        storage: storage,
        enableLogs: AppEnvironment.enableNetworkLogs,
      ),
      permanent: true,
    );
    Get.put<OwnerBrandingController>(
      OwnerBrandingController(Get.find()),
      permanent: true,
    );
    Get.put<PushNotificationGateway>(
      DeferredPushNotificationGateway(),
      permanent: true,
    );
    Get.put<OwnerSessionRepository>(
      OwnerSessionRepositoryImpl(Get.find(), storage),
      permanent: true,
    );
    final sessionController = OwnerSessionController(Get.find(), storage);
    Get.put<OwnerSessionController>(
      sessionController,
      permanent: true,
    );
    Get.put<OwnerDashboardRepository>(
      OwnerDashboardRepository(Get.find()),
      permanent: true,
    );
    Get.lazyPut<OwnerDashboardController>(
      () => OwnerDashboardController(Get.find(), sessionController),
      fenix: true,
    );
  }
}

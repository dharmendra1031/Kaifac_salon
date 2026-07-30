import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:get/get.dart';

import '../core/config/app_environment.dart';
import '../core/network/api_client.dart';
import '../core/notifications/push_notification_gateway.dart';
import '../core/storage/secure_session_storage.dart';
import '../features/session/data/customer_session_repository_impl.dart';
import '../features/session/domain/customer_session_repository.dart';
import '../features/session/presentation/customer_session_controller.dart';
import '../features/catalog/data/customer_catalog_repository.dart';
import '../features/catalog/presentation/customer_catalog_controller.dart';
import '../features/profile/data/customer_profile_repository.dart';
import '../features/profile/presentation/customer_profile_controller.dart';

class CustomerInitialBinding extends Bindings {
  @override
  void dependencies() {
    final storage = SecureSessionStorage(const FlutterSecureStorage());
    Get.put<SecureSessionStorage>(storage, permanent: true);
    Get.put<ApiClient>(
      ApiClient(
        baseUrl: AppEnvironment.apiBaseUrl,
        storage: storage,
        enableLogs: AppEnvironment.enableNetworkLogs,
      ),
      permanent: true,
    );
    Get.put<PushNotificationGateway>(
      DeferredPushNotificationGateway(),
      permanent: true,
    );
    Get.put<CustomerSessionRepository>(
      CustomerSessionRepositoryImpl(storage, Get.find()),
      permanent: true,
    );
    Get.put<CustomerSessionController>(
      CustomerSessionController(Get.find(), storage),
      permanent: true,
    );
    Get.put<CustomerCatalogRepository>(
      CustomerCatalogRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerCatalogController>(
      CustomerCatalogController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerProfileRepository>(
      CustomerProfileRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerProfileController>(
      CustomerProfileController(Get.find(), Get.find()),
      permanent: true,
    );
  }
}

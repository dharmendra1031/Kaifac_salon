import 'dart:async';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:get/get.dart';

import '../core/config/app_environment.dart';
import '../core/network/api_client.dart';
import '../core/notifications/push_notification_gateway.dart';
import '../core/storage/secure_session_storage.dart';
import '../features/account/data/customer_account_repository.dart';
import '../features/account/presentation/customer_account_controller.dart';
import '../features/benefits/data/customer_benefit_repository.dart';
import '../features/benefits/presentation/customer_benefit_controller.dart';
import '../features/booking/data/customer_booking_repository.dart';
import '../features/booking/presentation/customer_booking_controller.dart';
import '../features/catalog/data/customer_catalog_repository.dart';
import '../features/catalog/presentation/customer_catalog_controller.dart';
import '../features/loyalty/data/customer_loyalty_repository.dart';
import '../features/loyalty/presentation/customer_loyalty_controller.dart';
import '../features/notifications/data/customer_notification_repository.dart';
import '../features/notifications/presentation/customer_notification_controller.dart';
import '../features/offers/data/customer_offer_repository.dart';
import '../features/offers/presentation/customer_offer_controller.dart';
import '../features/preferences/data/customer_preference_repository.dart';
import '../features/preferences/presentation/customer_preference_controller.dart';
import '../features/profile/data/customer_profile_repository.dart';
import '../features/profile/presentation/customer_profile_controller.dart';
import '../features/session/data/customer_session_repository_impl.dart';
import '../features/session/domain/customer_session_repository.dart';
import '../features/session/presentation/customer_session_controller.dart';
import '../features/startup/presentation/customer_startup_controller.dart';
import 'customer_branding_controller.dart';
import 'customer_navigation_controller.dart';

class CustomerInitialBinding extends Bindings {
  @override
  void dependencies() {
    final storage = SecureSessionStorage(const FlutterSecureStorage());
    Get.put<SecureSessionStorage>(storage, permanent: true);
    Get.put<CustomerNavigationController>(
      CustomerNavigationController(),
      permanent: true,
    );
    Get.put<ApiClient>(
      ApiClient(
        baseUrl: AppEnvironment.apiBaseUrl,
        storage: storage,
        enableLogs: AppEnvironment.enableNetworkLogs,
      ),
      permanent: true,
    );
    Get.put<CustomerBrandingController>(
      CustomerBrandingController(Get.find()),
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
    final sessionController = CustomerSessionController(Get.find(), storage);
    Get.put<CustomerSessionController>(sessionController, permanent: true);
    Get.find<ApiClient>().onUnauthorized = sessionController.handleUnauthorized;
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
    final bookingRepository = CustomerBookingRepository(Get.find());
    Get.put<CustomerBookingRepository>(bookingRepository, permanent: true);
    Get.put<CustomerBookingController>(
      CustomerBookingController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerLoyaltyRepository>(
      CustomerLoyaltyRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerLoyaltyController>(
      CustomerLoyaltyController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerNotificationRepository>(
      CustomerNotificationRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerNotificationController>(
      CustomerNotificationController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerAccountRepository>(
      CustomerAccountRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerAccountController>(
      CustomerAccountController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerPreferenceRepository>(
      CustomerPreferenceRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerPreferenceController>(
      CustomerPreferenceController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerBenefitRepository>(
      CustomerBenefitRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerBenefitController>(
      CustomerBenefitController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerOfferRepository>(
      CustomerOfferRepository(Get.find()),
      permanent: true,
    );
    Get.put<CustomerOfferController>(
      CustomerOfferController(Get.find()),
      permanent: true,
    );
    Get.put<CustomerStartupController>(
      CustomerStartupController(
        session: sessionController,
        catalog: Get.find(),
        branding: Get.find(),
      ),
      permanent: true,
    );

    Future<void> loadPersonalizedData() async {
      final catalogController = Get.find<CustomerCatalogController>();
      await catalogController.load();
      final catalog = catalogController.catalog.value;
      if (catalog == null) return;

      await Future.wait(<Future<void>>[
        Get.find<CustomerProfileController>().load(),
        Get.find<CustomerBookingController>().loadHomeData(
          branchId: catalog.selectedBranchId,
          serviceIds: catalog.categories
              .expand((category) => category.services)
              .where((service) => service.isBookable)
              .map((service) => service.id),
        ),
        Get.find<CustomerLoyaltyController>().load(),
        Get.find<CustomerOfferController>().load(catalog.selectedBranchId),
        Get.find<CustomerPreferenceController>().load('SERVICE'),
      ]);
    }

    bookingRepository.onBookingCreated = () {
      Get.find<CustomerNavigationController>().showBookings();
      unawaited(loadPersonalizedData());
    };

    sessionController.onSessionAuthenticated = loadPersonalizedData;
    sessionController.onSessionCleared = () {
      Get.find<CustomerBookingRepository>().clearPendingCreateKeys();
      Get.find<CustomerProfileController>().clear();
      Get.find<CustomerBookingController>().clear();
      Get.find<CustomerLoyaltyController>().clear();
      Get.find<CustomerNotificationController>().clear();
      Get.find<CustomerAccountController>().clear();
      Get.find<CustomerPreferenceController>().clear();
      Get.find<CustomerBenefitController>().clear();
      Get.find<CustomerOfferController>().clear();
    };
  }
}

import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../features/startup/presentation/customer_splash_page.dart';
import 'customer_branding_controller.dart';
import 'customer_initial_binding.dart';
import 'customer_navigation_controller.dart';
import 'customer_theme.dart';
import 'customer_translations.dart';

class CustomerApp extends StatelessWidget {
  const CustomerApp({super.key});

  @override
  Widget build(BuildContext context) {
    return GetMaterialApp(
      title: 'Salon',
      onGenerateTitle:
          (_) =>
              Get.isRegistered<CustomerBrandingController>()
                  ? Get.find<CustomerBrandingController>().salonName.value
                  : 'Salon',
      routingCallback: (routing) {
        final routeName = routing?.current ?? '';
        if (routeName.contains('CustomerPaymentSuccessPage') &&
            Get.isRegistered<CustomerNavigationController>()) {
          Get.find<CustomerNavigationController>().showBookings();
        }
      },
      builder: (context, child) {
        if (!Get.isRegistered<CustomerBrandingController>()) {
          return child ?? const SizedBox.shrink();
        }
        final branding = Get.find<CustomerBrandingController>();
        return Obx(
          () => Title(
            title: branding.salonName.value,
            color: CustomerColors.espresso,
            child: child ?? const SizedBox.shrink(),
          ),
        );
      },
      debugShowCheckedModeBanner: false,
      initialBinding: CustomerInitialBinding(),
      translations: CustomerTranslations(),
      locale:
          Get.deviceLocale?.languageCode == 'ar'
              ? const Locale('ar')
              : const Locale('en'),
      fallbackLocale: const Locale('en'),
      theme: CustomerTheme.light(),
      home: const CustomerSplashPage(),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:get/get.dart';

import 'owner_branding_controller.dart';
import 'owner_initial_binding.dart';
import 'owner_root_page.dart';
import 'owner_theme.dart';
import 'owner_translations.dart';

class OwnerApp extends StatelessWidget {
  const OwnerApp({super.key});

  @override
  Widget build(BuildContext context) {
    return GetMaterialApp(
      title: 'Salon Owner',
      onGenerateTitle:
          (_) =>
              Get.isRegistered<OwnerBrandingController>()
                  ? '${Get.find<OwnerBrandingController>().salonName.value} Owner'
                  : 'Salon Owner',
      builder: (context, child) {
        if (!Get.isRegistered<OwnerBrandingController>()) {
          return child ?? const SizedBox.shrink();
        }
        final branding = Get.find<OwnerBrandingController>();
        return Obx(
          () => Title(
            title: '${branding.salonName.value} Owner',
            color: OwnerColors.navy,
            child: child ?? const SizedBox.shrink(),
          ),
        );
      },
      debugShowCheckedModeBanner: false,
      initialBinding: OwnerInitialBinding(),
      translations: OwnerTranslations(),
      locale:
          Get.deviceLocale?.languageCode == 'ar'
              ? const Locale('ar')
              : const Locale('en'),
      fallbackLocale: const Locale('en'),
      theme: OwnerTheme.light(),
      home: const OwnerRootPage(),
    );
  }
}

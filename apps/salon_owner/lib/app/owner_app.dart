import 'package:flutter/material.dart';
import 'package:get/get.dart';

import 'owner_initial_binding.dart';
import 'owner_root_page.dart';
import 'owner_theme.dart';
import 'owner_translations.dart';

class OwnerApp extends StatelessWidget {
  const OwnerApp({super.key});

  @override
  Widget build(BuildContext context) {
    return GetMaterialApp(
      title: 'Keifac_BurhanS',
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

import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../features/home/presentation/customer_home_page.dart';
import 'customer_initial_binding.dart';
import 'customer_theme.dart';
import 'customer_translations.dart';

class CustomerApp extends StatelessWidget {
  const CustomerApp({super.key});

  @override
  Widget build(BuildContext context) {
    return GetMaterialApp(
      title: 'Keifac Salon',
      debugShowCheckedModeBanner: false,
      initialBinding: CustomerInitialBinding(),
      translations: CustomerTranslations(),
      locale: Get.deviceLocale?.languageCode == 'ar'
          ? const Locale('ar')
          : const Locale('en'),
      fallbackLocale: const Locale('en'),
      theme: CustomerTheme.light(),
      home: const CustomerHomePage(),
    );
  }
}

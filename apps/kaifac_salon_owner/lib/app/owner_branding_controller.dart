import 'package:flutter/services.dart';
import 'package:get/get.dart';

import '../core/network/api_client.dart';

class OwnerBrandingController extends GetxController {
  OwnerBrandingController(this._api);

  final ApiClient _api;

  final salonName = 'Keifac Salon'.obs;
  final salonCode = 'KEIFAC'.obs;
  final logoUrl = RxnString();
  final businessPhone = RxnString();
  final businessEmail = RxnString();

  @override
  void onInit() {
    super.onInit();
    load();
  }

  Future<void> load() async {
    try {
      final json = await _api.getJson(
        '/api/public/branding?salonCode=KEIFAC',
      );
      final name = (json['salonName'] as String?)?.trim();
      if (name == null || name.isEmpty) return;

      salonName.value = name;
      salonCode.value = (json['salonCode'] as String?)?.trim() ?? 'KEIFAC';
      logoUrl.value = _optional(json['logoUrl']);
      businessPhone.value = _optional(json['businessPhone']);
      businessEmail.value = _optional(json['businessEmail']);

      Get.addTranslations(<String, Map<String, String>>{
        'en': <String, String>{'app_title': name},
        'ar': <String, String>{'app_title': name},
      });
      final currentLocale = Get.locale;
      if (currentLocale != null) Get.updateLocale(currentLocale);

      await SystemChrome.setApplicationSwitcherDescription(
        ApplicationSwitcherDescription(label: '$name Owner'),
      );
    } catch (_) {
      // Owner access remains available when public branding cannot be refreshed.
    }
  }

  static String? _optional(dynamic value) {
    final text = value is String ? value.trim() : '';
    return text.isEmpty ? null : text;
  }
}

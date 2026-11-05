import 'package:flutter/services.dart';
import 'package:get/get.dart';

import '../core/network/api_client.dart';
import '../core/config/app_environment.dart';

class OwnerBrandingController extends GetxController {
  OwnerBrandingController(this._api);

  final ApiClient _api;

  final salonName = 'Salon'.obs;
  final salonCode = 'SALON'.obs;
  final logoUrl = RxnString();
  final isLoaded = false.obs;
  final businessPhone = RxnString();
  final businessEmail = RxnString();

  @override
  void onInit() {
    super.onInit();
    if (AppEnvironment.salonCode.trim().isNotEmpty) load();
  }

  Future<void> load() async {
    try {
      final code = AppEnvironment.salonCode.trim();
      final path = code.isEmpty
          ? '/api/context/branding'
          : '/api/public/branding?${Uri(queryParameters: <String, String>{'salonCode': code}).query}';
      final json = await _api.getJson(path);
      final name = (json['salonName'] as String?)?.trim();
      if (name == null || name.isEmpty) return;

      salonName.value = name;
      salonCode.value = (json['salonCode'] as String?)?.trim() ?? 'SALON';
      logoUrl.value = _logoUrl(json['logoUrl']);
      businessPhone.value = _optional(json['businessPhone']);
      businessEmail.value = _optional(json['businessEmail']);
      isLoaded.value = true;

      await SystemChrome.setApplicationSwitcherDescription(
        ApplicationSwitcherDescription(label: '$name Owner'),
      );
    } catch (_) {
      // Owner access remains available when public branding cannot be refreshed.
    }
  }

  void clear() {
    salonName.value = 'Salon';
    salonCode.value = 'SALON';
    logoUrl.value = null;
    businessPhone.value = null;
    businessEmail.value = null;
    isLoaded.value = false;
  }

  static String? _optional(dynamic value) {
    final text = value is String ? value.trim() : '';
    return text.isEmpty ? null : text;
  }

  static String? _logoUrl(dynamic value) {
    final path = _optional(value);
    if (path == null) return null;
    final uri = Uri.tryParse(path);
    if (uri == null) return null;
    if (uri.hasScheme) return uri.toString();
    return Uri.parse(AppEnvironment.apiBaseUrl).resolve(path).toString();
  }
}

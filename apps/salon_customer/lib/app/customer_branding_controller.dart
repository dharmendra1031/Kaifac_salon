import 'package:flutter/services.dart';
import 'package:get/get.dart';

import '../core/network/api_client.dart';

class CustomerBrandingController extends GetxController {
  CustomerBrandingController(this._api);

  final ApiClient _api;

  final salonName = 'Salon'.obs;
  final salonCode = 'SALON'.obs;
  final logoUrl = RxnString();
  final businessPhone = RxnString();
  final businessEmail = RxnString();
  final isLoading = false.obs;
  final errorMessage = RxnString();
  Future<bool>? _pendingLoad;

  @override
  void onInit() {
    super.onInit();
    _applyTranslations('Salon');
  }

  Future<bool> load() {
    final pending = _pendingLoad;
    if (pending != null) return pending;
    final operation = _load();
    _pendingLoad = operation;
    return operation.whenComplete(() => _pendingLoad = null);
  }

  Future<bool> _load() async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final json = await _api.getJson('/api/public/branding');
      final name = (json['salonName'] as String?)?.trim();
      if (name == null || name.isEmpty) {
        errorMessage.value = 'invalid_branding_response'.tr;
        return false;
      }

      salonName.value = name;
      salonCode.value = (json['salonCode'] as String?)?.trim() ?? 'SALON';
      logoUrl.value = _optional(json['logoUrl']);
      businessPhone.value = _optional(json['businessPhone']);
      businessEmail.value = _optional(json['businessEmail']);

      _applyTranslations(name);

      await _updateApplicationLabel(name);
      return true;
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
      return false;
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
      return false;
    } finally {
      isLoading.value = false;
    }
  }

  Future<void> _updateApplicationLabel(String name) async {
    try {
      await SystemChrome.setApplicationSwitcherDescription(
        ApplicationSwitcherDescription(label: name),
      );
    } catch (_) {
      // Branding remains valid when a platform cannot update its task label.
    }
  }

  void _applyTranslations(String name) {
    Get.appendTranslations(<String, Map<String, String>>{
      'en': <String, String>{
        'welcome_to_salon': 'Welcome to $name',
        'app_title': name,
        'service_description_fallback':
            'A professional salon service delivered by the $name team.',
        'account_more_title': 'Your $name account',
        'contact_title': 'Contact $name',
        'terms_body':
            'By using $name services, you agree to provide accurate booking information, follow appointment and cancellation policies, and use payment services lawfully. Service availability, pricing and policies may vary by branch.',
        'privacy_body':
            '$name uses account, booking and contact information to provide appointments, payments, rewards and customer support. We protect this information and retain it only as required for service and legal obligations.',
        'server_unavailable': 'Unable to connect to the $name server.',
      },
      'ar': <String, String>{
        'welcome_to_salon': 'مرحبًا بك في $name',
        'app_title': name,
        'service_description_fallback':
            'خدمة صالون احترافية يقدمها فريق $name.',
        'account_more_title': 'حسابك في $name',
        'contact_title': 'تواصل مع $name',
        'terms_body':
            'باستخدام خدمات $name، فإنك توافق على تقديم معلومات حجز دقيقة واتباع سياسات المواعيد والإلغاء واستخدام خدمات الدفع بصورة قانونية. قد تختلف الخدمات والأسعار والسياسات حسب الفرع.',
        'privacy_body':
            'يستخدم $name معلومات الحساب والحجز والتواصل لتقديم المواعيد والمدفوعات والمكافآت ودعم العملاء، مع حماية هذه المعلومات والاحتفاظ بها حسب الحاجة للخدمة والالتزامات القانونية.',
        'server_unavailable': 'تعذر الاتصال بخادم $name.',
      },
    });
    final currentLocale = Get.locale;
    if (currentLocale != null && Get.context != null) {
      Get.updateLocale(currentLocale);
    }
  }

  static String? _optional(dynamic value) {
    final text = value is String ? value.trim() : '';
    return text.isEmpty ? null : text;
  }
}

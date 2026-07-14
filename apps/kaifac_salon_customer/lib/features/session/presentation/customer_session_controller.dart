import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../core/storage/secure_session_storage.dart';
import '../domain/customer_session_repository.dart';

class CustomerSessionController extends GetxController {
  CustomerSessionController(this._repository, this._storage);

  final CustomerSessionRepository _repository;
  final SecureSessionStorage _storage;

  final RxBool isInitializing = true.obs;
  final RxBool hasAuthenticatedSession = false.obs;

  @override
  Future<void> onInit() async {
    super.onInit();
    await initialize();
  }

  Future<void> initialize() async {
    final token = await _repository.restoreAccessToken();
    hasAuthenticatedSession.value = token != null && token.isNotEmpty;

    final savedLocale = await _storage.readLocale();
    if (savedLocale == 'ar') {
      Get.updateLocale(const Locale('ar'));
    } else if (savedLocale == 'en') {
      Get.updateLocale(const Locale('en'));
    }

    isInitializing.value = false;
  }

  Future<void> changeLanguage(String languageCode) async {
    final normalized = languageCode == 'ar' ? 'ar' : 'en';
    await _storage.writeLocale(normalized);
    Get.updateLocale(Locale(normalized));
  }

  Future<void> clearSession() async {
    await _repository.clearSession();
    hasAuthenticatedSession.value = false;
  }
}

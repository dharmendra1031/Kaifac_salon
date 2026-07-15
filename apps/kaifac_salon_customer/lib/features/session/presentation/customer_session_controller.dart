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
  final RxnString initializationError = RxnString();

  @override
  void onInit() {
    super.onInit();
    initialize();
  }

  Future<void> initialize() async {
    isInitializing.value = true;
    initializationError.value = null;
    try {
      try {
        final token = await _repository.restoreAccessToken();
        hasAuthenticatedSession.value = token != null && token.isNotEmpty;
      } catch (_) {
        hasAuthenticatedSession.value = false;
        initializationError.value = 'session_restore_failed'.tr;
      }

      try {
        final savedLocale = await _storage.readLocale();
        if (savedLocale == 'ar') {
          Get.updateLocale(const Locale('ar'));
        } else if (savedLocale == 'en') {
          Get.updateLocale(const Locale('en'));
        }
      } catch (_) {
        // Locale storage failure must not invalidate an otherwise valid session.
      }
    } finally {
      isInitializing.value = false;
    }
  }

  Future<void> changeLanguage(String languageCode) async {
    final normalized = languageCode == 'ar' ? 'ar' : 'en';
    Get.updateLocale(Locale(normalized));
    try {
      await _storage.writeLocale(normalized);
    } catch (_) {
      // Language switching remains available even when secure storage is blocked.
    }
  }

  Future<void> clearSession() async {
    try {
      await _repository.clearSession();
    } finally {
      hasAuthenticatedSession.value = false;
    }
  }
}

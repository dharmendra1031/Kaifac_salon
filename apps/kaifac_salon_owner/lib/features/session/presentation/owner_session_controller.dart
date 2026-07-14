import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../../../core/storage/secure_owner_storage.dart';
import '../domain/owner_session.dart';
import '../domain/owner_session_repository.dart';

class OwnerSessionController extends GetxController {
  OwnerSessionController(this._repository, this._storage);

  final OwnerSessionRepository _repository;
  final SecureOwnerStorage _storage;

  final loginController = TextEditingController();
  final passwordController = TextEditingController();
  final RxBool isInitializing = true.obs;
  final RxBool isSubmitting = false.obs;
  final Rxn<OwnerSession> session = Rxn<OwnerSession>();
  final RxnString errorMessage = RxnString();

  @override
  Future<void> onInit() async {
    super.onInit();
    await initialize();
  }

  Future<void> initialize() async {
    final savedLocale = await _storage.readLocale();
    if (savedLocale == 'ar') {
      Get.updateLocale(const Locale('ar'));
    } else if (savedLocale == 'en') {
      Get.updateLocale(const Locale('en'));
    }

    try {
      session.value = await _repository.restoreSession();
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isInitializing.value = false;
    }
  }

  Future<void> login() async {
    if (isSubmitting.value) return;

    final login = loginController.text.trim();
    final password = passwordController.text;
    if (login.isEmpty || password.isEmpty) {
      errorMessage.value = 'login_required'.tr;
      return;
    }

    isSubmitting.value = true;
    errorMessage.value = null;
    try {
      session.value = await _repository.login(login: login, password: password);
      passwordController.clear();
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isSubmitting.value = false;
    }
  }

  Future<void> logout() async {
    await _repository.logout();
    session.value = null;
    passwordController.clear();
  }

  Future<void> changeLanguage(String languageCode) async {
    final normalized = languageCode == 'ar' ? 'ar' : 'en';
    await _storage.writeLocale(normalized);
    Get.updateLocale(Locale(normalized));
  }

  @override
  void onClose() {
    loginController.dispose();
    passwordController.dispose();
    super.onClose();
  }
}

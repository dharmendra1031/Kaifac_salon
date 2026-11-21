import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../app/owner_branding_controller.dart';
import '../../../core/config/app_environment.dart';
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
  final RxBool isSwitchingBranch = false.obs;
  final Rxn<OwnerSession> session = Rxn<OwnerSession>();
  final RxnString errorMessage = RxnString();

  @override
  void onInit() {
    super.onInit();
    initialize();
  }

  Future<void> initialize() async {
    isInitializing.value = true;
    errorMessage.value = null;
    session.value = null;
    try {
      try {
        final savedLocale = await _storage.readLocale();
        if (savedLocale == 'ar') {
          Get.updateLocale(const Locale('ar'));
        } else if (savedLocale == 'en') {
          Get.updateLocale(const Locale('en'));
        }
      } catch (_) {
        // Session restoration must continue when locale persistence is unavailable.
      }

      session.value = await _repository.restoreSession();
      if (session.value != null &&
          Get.isRegistered<OwnerBrandingController>()) {
        await Get.find<OwnerBrandingController>().load();
      }
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message.tr;
    } catch (_) {
      errorMessage.value = 'session_restore_failed'.tr;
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
      if (Get.isRegistered<OwnerBrandingController>()) {
        await Get.find<OwnerBrandingController>().load();
      }
    } on ApiFailure catch (failure) {
      if (failure.statusCode == null) {
        final server = Uri.parse(AppEnvironment.apiBaseUrl).origin;
        errorMessage.value =
            '${failure.message.tr}\n${'api_connection_hint'.tr} $server';
      } else {
        errorMessage.value = failure.message.tr;
      }
    } catch (_) {
      errorMessage.value = 'unexpected_error'.tr;
    } finally {
      passwordController.clear();
      isSubmitting.value = false;
    }
  }

  Future<void> logout() async {
    errorMessage.value = null;
    try {
      await _repository.logout();
    } catch (_) {
      errorMessage.value = 'logout_failed'.tr;
    } finally {
      session.value = null;
      if (Get.isRegistered<OwnerBrandingController>()) {
        Get.find<OwnerBrandingController>().clear();
      }
      passwordController.clear();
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

  Future<bool> switchBranch(int branchId) async {
    final current = session.value;
    if (current == null ||
        branchId <= 0 ||
        !current.user.branches.any((branch) => branch.branchId == branchId) ||
        current.user.currentBranchId == branchId ||
        isSwitchingBranch.value) {
      return false;
    }
    isSwitchingBranch.value = true;
    errorMessage.value = null;
    try {
      session.value = await _repository.switchBranch(branchId);
      return true;
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message.tr;
      return false;
    } catch (_) {
      errorMessage.value = 'unexpected_error'.tr;
      return false;
    } finally {
      isSwitchingBranch.value = false;
    }
  }

  @override
  void onClose() {
    loginController.dispose();
    passwordController.dispose();
    super.onClose();
  }
}

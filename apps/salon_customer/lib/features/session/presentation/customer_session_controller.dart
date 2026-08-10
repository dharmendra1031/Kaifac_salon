import 'dart:async';

import 'package:flutter/material.dart';
import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../../../core/storage/secure_session_storage.dart';
import '../domain/customer_session_repository.dart';

class CustomerSessionController extends GetxController {
  CustomerSessionController(this._repository, this._storage);

  final CustomerSessionRepository _repository;
  final SecureSessionStorage _storage;

  final RxBool isInitializing = true.obs;
  final RxBool hasAuthenticatedSession = false.obs;
  final RxnString initializationError = RxnString();
  final RxBool isSubmitting = false.obs;
  final RxnString authenticationError = RxnString();
  VoidCallback? onSessionCleared;

  Future<void> Function()? _onSessionAuthenticated;
  int _authenticatedRevision = 0;
  int _notifiedRevision = 0;

  set onSessionAuthenticated(Future<void> Function()? callback) {
    _onSessionAuthenticated = callback;
    unawaited(_notifySessionAuthenticated());
  }

  Future<void> initialize() async {
    isInitializing.value = true;
    initializationError.value = null;
    authenticationError.value = null;
    try {
      try {
        final token = await _repository.restoreAccessToken();
        if (token == null || token.isEmpty) {
          hasAuthenticatedSession.value = false;
        } else {
          await _repository.validateCurrentSession();
          _markAuthenticated();
          await _notifySessionAuthenticated();
        }
      } on ApiFailure catch (failure) {
        if (failure.statusCode == 401 || failure.statusCode == 403) {
          try {
            await _repository.clearSession();
          } catch (_) {
            // Session state must still be rejected when local cleanup fails.
          }
          _markSignedOut();
          authenticationError.value =
              failure.statusCode == 403
                  ? 'customer_account_required'.tr
                  : 'session_expired'.tr;
        } else {
          _markSignedOut();
          initializationError.value = 'session_restore_failed'.tr;
        }
      } catch (_) {
        _markSignedOut();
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
      authenticationError.value = null;
      _markSignedOut();
    }
  }

  void clearAuthenticationError() => authenticationError.value = null;

  void handleUnauthorized() {
    authenticationError.value = 'session_expired'.tr;
    _markSignedOut();
  }

  Future<bool> signIn(String login, String password) =>
      _authenticate(() => _repository.signIn(login.trim(), password));

  Future<bool> activate(String activationCode, String password) =>
      _authenticate(
        () =>
            _repository.activate(activationCode.trim().toUpperCase(), password),
      );

  Future<CustomerSignupOptions?> loadSignupOptions(String salonCode) async {
    authenticationError.value = null;
    try {
      return await _repository.loadSignupOptions(salonCode.trim());
    } on ApiFailure catch (failure) {
      authenticationError.value = failure.message.tr;
      return null;
    } catch (_) {
      authenticationError.value = 'request_failed'.tr;
      return null;
    }
  }

  Future<CustomerSignupOtpChallenge?> requestSignupOtp(
    String salonCode,
    String mobile,
  ) async {
    authenticationError.value = null;
    try {
      return await _repository.requestSignupOtp(salonCode.trim(), mobile.trim());
    } on ApiFailure catch (failure) {
      authenticationError.value = failure.message.tr;
      return null;
    } catch (_) {
      authenticationError.value = 'request_failed'.tr;
      return null;
    }
  }

  Future<String?> verifySignupOtp(String challengeId, String code) async {
    authenticationError.value = null;
    try {
      final registrationToken =
          await _repository.verifySignupOtp(challengeId, code.trim());
      if (registrationToken.trim().isEmpty) {
        authenticationError.value = 'invalid_signup_response'.tr;
        return null;
      }
      return registrationToken;
    } on ApiFailure catch (failure) {
      authenticationError.value = failure.message.tr;
      return null;
    } catch (_) {
      authenticationError.value = 'request_failed'.tr;
      return null;
    }
  }

  Future<bool> completeMobileSignup(CustomerMobileSignupDraft draft) =>
      _authenticate(() => _repository.completeMobileSignup(draft));

  Future<bool> _authenticate(Future<void> Function() operation) async {
    if (isSubmitting.value) return false;
    isSubmitting.value = true;
    authenticationError.value = null;
    try {
      await operation();
      _markAuthenticated();
      await _notifySessionAuthenticated();
      return true;
    } on ApiFailure catch (failure) {
      authenticationError.value = failure.message.tr;
      return false;
    } catch (_) {
      authenticationError.value = 'request_failed'.tr;
      return false;
    } finally {
      isSubmitting.value = false;
    }
  }

  void _markAuthenticated() {
    hasAuthenticatedSession.value = true;
    _authenticatedRevision += 1;
  }

  Future<void> _notifySessionAuthenticated() async {
    final callback = _onSessionAuthenticated;
    if (!hasAuthenticatedSession.value ||
        callback == null ||
        _notifiedRevision >= _authenticatedRevision) {
      return;
    }

    final revision = _authenticatedRevision;
    _notifiedRevision = revision;
    try {
      await callback();
    } catch (_) {
      // Authentication remains valid when optional personalized data fails to load.
    }
  }

  void _markSignedOut() {
    hasAuthenticatedSession.value = false;
    onSessionCleared?.call();
  }
}

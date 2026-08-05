import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_account_repository.dart';

class CustomerAccountController extends GetxController {
  CustomerAccountController(this._repository);

  final CustomerAccountRepository _repository;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  String? challengeId;
  String? resetToken;
  int _generation = 0;

  Future<bool> requestReset(String login) async {
    final id = await _run(() => _repository.requestReset(login));
    if (id == null || id.isEmpty) return false;
    challengeId = id;
    resetToken = null;
    return true;
  }

  Future<bool> verifyReset(String code) async {
    final id = challengeId;
    if (id == null) return false;
    final token = await _run(
      () => _repository.verifyReset(challengeId: id, code: code),
    );
    if (token == null || token.isEmpty) return false;
    resetToken = token;
    return true;
  }

  Future<bool> completeReset(String password) async {
    final id = challengeId;
    final token = resetToken;
    if (id == null || token == null) return false;
    final succeeded = await _run(() async {
      await _repository.completeReset(
        challengeId: id,
        resetToken: token,
        newPassword: password,
      );
      return true;
    });
    if (succeeded != true) return false;
    challengeId = null;
    resetToken = null;
    return true;
  }

  Future<bool> changePassword(String current, String next) async =>
      await _run(() async {
        await _repository.changePassword(
          currentPassword: current,
          newPassword: next,
        );
        return true;
      }) ??
      false;

  Future<bool> deactivate(String password, String reason) async =>
      await _run(() async {
        await _repository.deactivate(password: password, reason: reason);
        return true;
      }) ??
      false;

  Future<T?> _run<T>(Future<T> Function() action) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final result = await action();
      return generation == _generation ? result : null;
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
      return null;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    challengeId = null;
    resetToken = null;
    isLoading.value = false;
    errorMessage.value = null;
  }
}

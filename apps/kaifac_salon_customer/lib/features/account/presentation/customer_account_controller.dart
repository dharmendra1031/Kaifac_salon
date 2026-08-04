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

  Future<bool> requestReset(String login) => _run(() async {
    challengeId = await _repository.requestReset(login);
    return challengeId!.isNotEmpty;
  });

  Future<bool> verifyReset(String code) => _run(() async {
    final id = challengeId;
    if (id == null) return false;
    resetToken = await _repository.verifyReset(challengeId: id, code: code);
    return resetToken!.isNotEmpty;
  });

  Future<bool> completeReset(String password) => _run(() async {
    final id = challengeId;
    final token = resetToken;
    if (id == null || token == null) return false;
    await _repository.completeReset(
      challengeId: id,
      resetToken: token,
      newPassword: password,
    );
    challengeId = null;
    resetToken = null;
    return true;
  });

  Future<bool> changePassword(String current, String next) => _run(() async {
    await _repository.changePassword(
      currentPassword: current,
      newPassword: next,
    );
    return true;
  });

  Future<bool> deactivate(String password, String reason) => _run(() async {
    await _repository.deactivate(password: password, reason: reason);
    return true;
  });

  Future<bool> _run(Future<bool> Function() action) async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      return await action();
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
      return false;
    } finally {
      isLoading.value = false;
    }
  }
}

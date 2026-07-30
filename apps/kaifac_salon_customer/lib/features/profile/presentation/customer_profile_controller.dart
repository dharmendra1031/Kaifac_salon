import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../../session/presentation/customer_session_controller.dart';
import '../data/customer_profile_repository.dart';
import '../domain/customer_profile.dart';

class CustomerProfileController extends GetxController {
  CustomerProfileController(this._repository, this._session);

  final CustomerProfileRepository _repository;
  final CustomerSessionController _session;
  final Rxn<CustomerProfile> profile = Rxn<CustomerProfile>();
  final RxBool isLoading = false.obs;
  final RxBool isSaving = false.obs;
  final RxnString errorMessage = RxnString();
  late final Worker _sessionWorker;

  @override
  void onInit() {
    super.onInit();
    _sessionWorker = ever<bool>(_session.hasAuthenticatedSession, (isAuthenticated) {
      if (isAuthenticated) {
        load();
      } else {
        clear();
      }
    });
    if (_session.hasAuthenticatedSession.value) load();
  }

  @override
  void onClose() {
    _sessionWorker.dispose();
    super.onClose();
  }

  Future<void> load() async {
    if (!_session.hasAuthenticatedSession.value || isLoading.value) return;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      profile.value = await _repository.load();
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        await _session.clearSession();
        profile.value = null;
      } else {
        errorMessage.value = failure.message.tr;
      }
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
    } finally {
      isLoading.value = false;
    }
  }

  Future<bool> save(CustomerProfileDraft draft) async {
    if (isSaving.value) return false;
    isSaving.value = true;
    errorMessage.value = null;
    try {
      profile.value = await _repository.update(draft);
      return true;
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        await _session.clearSession();
        profile.value = null;
      }
      errorMessage.value = failure.message.tr;
      return false;
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
      return false;
    } finally {
      isSaving.value = false;
    }
  }

  void clear() {
    profile.value = null;
    errorMessage.value = null;
  }
}

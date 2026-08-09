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
  int _generation = 0;

  @override
  void onInit() {
    super.onInit();
    _sessionWorker = ever<bool>(_session.hasAuthenticatedSession, (
      isAuthenticated,
    ) {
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
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.load();
      if (generation != _generation ||
          !_session.hasAuthenticatedSession.value) {
        return;
      }
      profile.value = loaded;
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        await _session.clearSession();
        profile.value = null;
      } else if (generation == _generation) {
        errorMessage.value = failure.message.tr;
      }
    } catch (_) {
      if (generation == _generation) errorMessage.value = 'request_failed'.tr;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  Future<bool> save(CustomerProfileDraft draft) async {
    if (isSaving.value) return false;
    final generation = _generation;
    isSaving.value = true;
    errorMessage.value = null;
    try {
      final saved = await _repository.update(draft);
      if (generation != _generation ||
          !_session.hasAuthenticatedSession.value) {
        return false;
      }
      profile.value = saved;
      return true;
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        await _session.clearSession();
        profile.value = null;
      }
      if (generation == _generation) errorMessage.value = failure.message.tr;
      return false;
    } catch (_) {
      if (generation == _generation) errorMessage.value = 'request_failed'.tr;
      return false;
    } finally {
      if (generation == _generation) isSaving.value = false;
    }
  }

  void clear() {
    _generation += 1;
    profile.value = null;
    isLoading.value = false;
    isSaving.value = false;
    errorMessage.value = null;
  }
}

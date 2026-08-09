import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_notification_repository.dart';
import '../domain/customer_notification_models.dart';

class CustomerNotificationController extends GetxController {
  CustomerNotificationController(this._repository);

  final CustomerNotificationRepository _repository;
  final notifications = <CustomerNotification>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> load() async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.load();
      if (generation != _generation) return;
      notifications.assignAll(loaded);
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  Future<void> markRead(CustomerNotification notification) async {
    if (notification.isRead) return;
    await _mutate(() => _repository.markRead(notification.id));
  }

  Future<void> markAllRead() async {
    await _mutate(_repository.markAllRead);
  }

  Future<void> _mutate(Future<void> Function() action) async {
    errorMessage.value = null;
    try {
      await action();
      await load();
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } catch (_) {
      errorMessage.value = 'request_failed'.tr;
    }
  }

  void clear() {
    _generation += 1;
    notifications.clear();
    isLoading.value = false;
    errorMessage.value = null;
  }
}

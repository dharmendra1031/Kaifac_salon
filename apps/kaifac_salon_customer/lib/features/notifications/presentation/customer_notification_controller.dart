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

  Future<void> load() async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      notifications.assignAll(await _repository.load());
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isLoading.value = false;
    }
  }

  Future<void> markRead(CustomerNotification notification) async {
    if (notification.isRead) return;
    await _repository.markRead(notification.id);
    await load();
  }

  Future<void> markAllRead() async {
    await _repository.markAllRead();
    await load();
  }
}

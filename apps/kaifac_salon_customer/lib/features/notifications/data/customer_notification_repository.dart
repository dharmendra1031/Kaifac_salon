import '../../../core/network/api_client.dart';
import '../domain/customer_notification_models.dart';

class CustomerNotificationRepository {
  CustomerNotificationRepository(this._api);

  final ApiClient _api;

  Future<List<CustomerNotification>> load() async {
    final json = await _api.getJson(
      '/api/customer-app/notifications?page=1&pageSize=100',
    );
    final items = json['items'];
    return items is List
        ? items
            .whereType<Map<String, dynamic>>()
            .map(CustomerNotification.fromJson)
            .toList(growable: false)
        : const <CustomerNotification>[];
  }

  Future<void> markRead(String id) async {
    await _api.postJson('/api/customer-app/notifications/$id/read', const {});
  }

  Future<void> markAllRead() async {
    await _api.postJson('/api/customer-app/notifications/read-all', const {});
  }

  Future<void> registerDevice({
    required String installationId,
    required String platform,
    required String pushToken,
    String? appVersion,
  }) async {
    await _api.putJson(
      '/api/customer-app/devices/$installationId',
      <String, dynamic>{
        'platform': platform,
        'pushToken': pushToken,
        'appVersion': appVersion,
      },
    );
  }
}

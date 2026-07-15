abstract interface class PushNotificationGateway {
  Future<void> initialize();

  Future<String?> getDeviceToken();

  Future<void> clearDeviceToken();
}

class DeferredPushNotificationGateway implements PushNotificationGateway {
  @override
  Future<void> clearDeviceToken() async {}

  @override
  Future<String?> getDeviceToken() async => null;

  @override
  Future<void> initialize() async {}
}

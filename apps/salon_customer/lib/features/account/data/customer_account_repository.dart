import '../../../core/network/api_client.dart';

class CustomerAccountRepository {
  CustomerAccountRepository(this._api);

  final ApiClient _api;

  Future<String> requestReset(String login) async {
    final json = await _api.postJson(
      '/api/customer-app/password-reset/request',
      <String, dynamic>{'login': login},
    );
    return json['challengeId']?.toString() ?? '';
  }

  Future<String> verifyReset({
    required String challengeId,
    required String code,
  }) async {
    final json = await _api.postJson(
      '/api/customer-app/password-reset/verify',
      <String, dynamic>{'challengeId': challengeId, 'code': code},
    );
    return json['resetToken']?.toString() ?? '';
  }

  Future<void> completeReset({
    required String challengeId,
    required String resetToken,
    required String newPassword,
  }) async {
    await _api.postJson(
      '/api/customer-app/password-reset/complete',
      <String, dynamic>{
        'challengeId': challengeId,
        'resetToken': resetToken,
        'newPassword': newPassword,
      },
    );
  }

  Future<void> changePassword({
    required String currentPassword,
    required String newPassword,
  }) async {
    await _api.postJson('/api/customer-app/password/change', <String, dynamic>{
      'currentPassword': currentPassword,
      'newPassword': newPassword,
    });
  }

  Future<void> deactivate({
    required String password,
    required String reason,
  }) async {
    await _api.postJson(
      '/api/customer-app/account/deactivate',
      <String, dynamic>{'password': password, 'reason': reason},
    );
  }
}

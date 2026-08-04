import '../../../core/storage/secure_session_storage.dart';
import '../../../core/network/api_client.dart';
import '../domain/customer_session_repository.dart';

class CustomerSessionRepositoryImpl implements CustomerSessionRepository {
  CustomerSessionRepositoryImpl(this._storage, this._api);

  final SecureSessionStorage _storage;
  final ApiClient _api;

  @override
  Future<void> clearSession() => _storage.clearAccessToken();

  @override
  Future<String?> restoreAccessToken() => _storage.readAccessToken();

  @override
  Future<void> saveAccessToken(String accessToken) =>
      _storage.writeAccessToken(accessToken);

  @override
  Future<void> signIn(String login, String password) async {
    final response = await _api.postJson('/api/auth/login', <String, dynamic>{
      'login': login,
      'password': password,
    });
    await _saveCustomerSession(response);
  }

  @override
  Future<void> activate(String activationCode, String password) async {
    final response = await _api.postJson(
      '/api/customer-app/activate',
      <String, dynamic>{'activationCode': activationCode, 'password': password},
    );
    await _saveCustomerSession(response);
  }

  Future<void> _saveCustomerSession(Map<String, dynamic> response) async {
    final user = response['user'];
    final userType =
        user is Map<String, dynamic>
            ? user['userType']?.toString().toUpperCase()
            : null;
    if (userType != 'CUSTOMER') {
      throw const ApiFailure(message: 'customer_account_required');
    }
    final token = response['accessToken']?.toString() ?? '';
    if (token.trim().isEmpty) {
      throw const ApiFailure(message: 'invalid_authentication_response');
    }
    await saveAccessToken(token);
  }
}

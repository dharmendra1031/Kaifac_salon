import '../../../core/storage/secure_session_storage.dart';
import '../../../core/network/api_client.dart';
import '../domain/customer_session_repository.dart';

class CustomerSessionRepositoryImpl implements CustomerSessionRepository {
  CustomerSessionRepositoryImpl(this._storage, this._api);

  final SecureSessionStorage _storage;
  final ApiClient _api;

  @override
  Future<CustomerSignupOptions> loadSignupOptions(String salonCode) async {
    final query = Uri(queryParameters: <String, String>{'salonCode': salonCode}).query;
    final json = await _api.getJson('/api/customer-app/signup/options?$query');
    return CustomerSignupOptions(
      mobileOtpEnabled: json['mobileOtpEnabled'] == true,
      activationCodeEnabled: json['activationCodeEnabled'] == true,
    );
  }

  @override
  Future<CustomerSignupOtpChallenge> requestSignupOtp(String salonCode, String mobile) async {
    final json = await _api.postJson('/api/customer-app/signup/otp/request',
      <String, dynamic>{'salonCode': salonCode, 'mobile': mobile});
    final expiresAtUtc = DateTime.tryParse(json['expiresAtUtc']?.toString() ?? '');
    final resendAvailableAtUtc = DateTime.tryParse(json['resendAvailableAtUtc']?.toString() ?? '');
    if (expiresAtUtc == null || resendAvailableAtUtc == null) {
      throw const ApiFailure(message: 'invalid_signup_response');
    }
    return CustomerSignupOtpChallenge(
      challengeId: json['challengeId']?.toString() ?? '',
      expiresAtUtc: expiresAtUtc.toUtc(),
      resendAvailableAtUtc: resendAvailableAtUtc.toUtc(),
      testCode: json['testCode']?.toString(),
    );
  }

  @override
  Future<String> verifySignupOtp(String challengeId, String code) async {
    final json = await _api.postJson('/api/customer-app/signup/otp/verify',
      <String, dynamic>{'challengeId': challengeId, 'code': code});
    return json['registrationToken']?.toString() ?? '';
  }

  @override
  Future<void> completeMobileSignup(CustomerMobileSignupDraft draft) async {
    String? optional(String? value) => value == null || value.trim().isEmpty ? null : value.trim();
    final response = await _api.postJson('/api/customer-app/signup/complete', <String, dynamic>{
      'challengeId': draft.challengeId,
      'registrationToken': draft.registrationToken,
      'password': draft.password,
      'fullName': optional(draft.fullName),
      'whatsApp': optional(draft.whatsApp),
      'email': optional(draft.email),
      'gender': optional(draft.gender),
      'dateOfBirth': draft.dateOfBirth?.toIso8601String().split('T').first,
      'preferredLanguageCode': null,
    });
    await _saveCustomerSession(response);
  }

  @override
  Future<void> clearSession() => _storage.clearAccessToken();

  @override
  Future<String?> restoreAccessToken() => _storage.readAccessToken();

  @override
  Future<void> validateCurrentSession() async {
    final response = await _api.getJson('/api/auth/me');
    final userType = response['userType']?.toString().trim().toUpperCase();
    if (userType != 'CUSTOMER') {
      await clearSession();
      throw const ApiFailure(
        statusCode: 403,
        message: 'customer_account_required',
      );
    }
  }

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

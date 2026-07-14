import '../../../core/network/api_client.dart';
import '../../../core/storage/secure_owner_storage.dart';
import '../domain/owner_session.dart';
import '../domain/owner_session_repository.dart';

class OwnerSessionRepositoryImpl implements OwnerSessionRepository {
  OwnerSessionRepositoryImpl(this._apiClient, this._storage);

  final ApiClient _apiClient;
  final SecureOwnerStorage _storage;

  @override
  Future<OwnerSession> login({
    required String login,
    required String password,
  }) async {
    final json = await _apiClient.postJson('/api/auth/login', <String, dynamic>{
      'login': login.trim(),
      'password': password,
    });

    final token = json['accessToken']?.toString() ?? '';
    final expiresAt = DateTime.tryParse(json['expiresAtUtc']?.toString() ?? '');
    final userJson = json['user'];
    if (token.isEmpty || expiresAt == null || userJson is! Map<String, dynamic>) {
      throw const ApiFailure(message: 'The login response is incomplete.');
    }

    final session = OwnerSession(
      accessToken: token,
      expiresAtUtc: expiresAt.toUtc(),
      user: OwnerUser.fromJson(userJson),
    );
    await _storage.saveSession(
      accessToken: session.accessToken,
      expiresAtUtc: session.expiresAtUtc,
    );
    return session;
  }

  @override
  Future<void> logout() => _storage.clearSession();

  @override
  Future<OwnerSession?> restoreSession() async {
    final token = await _storage.readAccessToken();
    final expiresAt = await _storage.readExpiresAtUtc();
    if (token == null || token.isEmpty || expiresAt == null) {
      await _storage.clearSession();
      return null;
    }

    if (!expiresAt.isAfter(DateTime.now().toUtc())) {
      await _storage.clearSession();
      return null;
    }

    try {
      final userJson = await _apiClient.getJson('/api/auth/me');
      return OwnerSession(
        accessToken: token,
        expiresAtUtc: expiresAt,
        user: OwnerUser.fromJson(userJson),
      );
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        await _storage.clearSession();
        return null;
      }
      rethrow;
    }
  }
}

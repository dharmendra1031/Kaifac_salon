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

    return _saveLoginResponse(json);
  }

  @override
  Future<OwnerSession> switchBranch(int branchId) async {
    final json = await _apiClient.postJson(
      '/api/auth/switch-branch',
      <String, dynamic>{'branchId': branchId},
    );
    return _saveLoginResponse(json);
  }

  Future<OwnerSession> _saveLoginResponse(Map<String, dynamic> json) async {
    final token =
        json['accessToken'] is String
            ? (json['accessToken'] as String).trim()
            : '';
    final expiresAt = DateTime.tryParse(json['expiresAtUtc']?.toString() ?? '');
    final userJson = json['user'];
    if (token.isEmpty ||
        expiresAt == null ||
        !expiresAt.toUtc().isAfter(DateTime.now().toUtc()) ||
        userJson is! Map<String, dynamic>) {
      throw const ApiFailure(
        message: 'The login response is incomplete or expired.',
      );
    }

    late final OwnerUser user;
    try {
      user = OwnerUser.fromJson(userJson);
    } on FormatException {
      throw const ApiFailure(
        message: 'The login response contains invalid user data.',
      );
    }

    if (!_isOwner(user)) {
      throw const ApiFailure(statusCode: 403, message: 'owner_access_required');
    }

    final session = OwnerSession(
      accessToken: token,
      expiresAtUtc: expiresAt.toUtc(),
      user: user,
    );
    try {
      await _storage.saveSession(
        accessToken: session.accessToken,
        expiresAtUtc: session.expiresAtUtc,
      );
    } catch (_) {
      throw const ApiFailure(
        statusCode: 0,
        message: 'secure_storage_unavailable',
      );
    }
    return session;
  }

  @override
  Future<void> logout() => _storage.clearSession();

  @override
  Future<OwnerSession?> restoreSession() async {
    final token = await _storage.readAccessToken();
    final expiresAt = await _storage.readExpiresAtUtc();
    if (token == null || token.trim().isEmpty || expiresAt == null) {
      await _storage.clearSession();
      return null;
    }

    if (!expiresAt.isAfter(DateTime.now().toUtc())) {
      await _storage.clearSession();
      return null;
    }

    try {
      final userJson = await _apiClient.getJson('/api/auth/me');
      final user = OwnerUser.fromJson(userJson);
      if (!_isOwner(user)) {
        await _storage.clearSession();
        return null;
      }
      return OwnerSession(
        accessToken: token.trim(),
        expiresAtUtc: expiresAt,
        user: user,
      );
    } on FormatException {
      await _storage.clearSession();
      return null;
    } on ApiFailure catch (failure) {
      if (failure.statusCode == 401) {
        await _storage.clearSession();
        return null;
      }
      rethrow;
    }
  }

  static bool _isOwner(OwnerUser user) {
    final userType = user.userType.toUpperCase();
    return userType == 'OWNER' ||
        userType == 'SALON_OWNER' ||
        user.roles.any((role) => role.toUpperCase() == 'OWNER');
  }
}

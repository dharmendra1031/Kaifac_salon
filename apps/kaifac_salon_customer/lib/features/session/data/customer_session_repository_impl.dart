import '../../../core/storage/secure_session_storage.dart';
import '../domain/customer_session_repository.dart';

class CustomerSessionRepositoryImpl implements CustomerSessionRepository {
  CustomerSessionRepositoryImpl(this._storage);

  final SecureSessionStorage _storage;

  @override
  Future<void> clearSession() => _storage.clearAccessToken();

  @override
  Future<String?> restoreAccessToken() => _storage.readAccessToken();

  @override
  Future<void> saveAccessToken(String accessToken) =>
      _storage.writeAccessToken(accessToken);
}

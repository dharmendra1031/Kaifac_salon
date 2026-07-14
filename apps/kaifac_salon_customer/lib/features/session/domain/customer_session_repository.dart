abstract interface class CustomerSessionRepository {
  Future<String?> restoreAccessToken();

  Future<void> saveAccessToken(String accessToken);

  Future<void> clearSession();
}

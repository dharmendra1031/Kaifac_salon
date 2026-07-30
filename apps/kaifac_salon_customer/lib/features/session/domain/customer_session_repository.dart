abstract interface class CustomerSessionRepository {
  Future<String?> restoreAccessToken();

  Future<void> saveAccessToken(String accessToken);

  Future<void> signIn(String login, String password);

  Future<void> activate(String activationCode, String password);

  Future<void> clearSession();
}

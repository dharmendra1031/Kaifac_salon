import 'owner_session.dart';

abstract interface class OwnerSessionRepository {
  Future<OwnerSession?> restoreSession();

  Future<OwnerSession> login({
    required String login,
    required String password,
  });

  Future<void> logout();

  Future<OwnerSession> switchBranch(String branchId);
}

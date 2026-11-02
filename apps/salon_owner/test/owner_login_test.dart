import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:salon_owner/core/network/api_client.dart';
import 'package:salon_owner/core/storage/secure_owner_storage.dart';
import 'package:salon_owner/features/session/data/owner_session_repository_impl.dart';

class TestStorage extends SecureOwnerStorage {
  TestStorage() : super(const FlutterSecureStorage());

  String? token;
  DateTime? expiry;
  bool rejectSave = false;

  @override
  Future<void> saveSession({
    required String accessToken,
    required DateTime expiresAtUtc,
  }) async {
    if (rejectSave) throw StateError('Storage unavailable');
    token = accessToken;
    expiry = expiresAtUtc;
  }

  @override
  Future<String?> readAccessToken() async => token;

  @override
  Future<DateTime?> readExpiresAtUtc() async => expiry;

  @override
  Future<void> clearSession() async {
    token = null;
    expiry = null;
  }
}

class TestApiClient extends ApiClient {
  TestApiClient(SecureOwnerStorage storage)
    : super(baseUrl: 'https://example.test', storage: storage);

  Map<String, dynamic>? response;
  ApiFailure? failure;
  String? lastPath;
  Map<String, dynamic>? lastBody;

  @override
  Future<Map<String, dynamic>> postJson(
    String path,
    Map<String, dynamic> body,
  ) async {
    lastPath = path;
    lastBody = body;
    if (failure != null) throw failure!;
    return response!;
  }

  @override
  Future<Map<String, dynamic>> getJson(String path) async {
    lastPath = path;
    return response!['user'] as Map<String, dynamic>;
  }
}

Map<String, dynamic> loginResponse({
  int branchId = 2,
  String role = 'OWNER',
  String userType = 'OWNER',
}) => <String, dynamic>{
  'accessToken': 'test-session-token',
  'expiresAtUtc':
      DateTime.now().toUtc().add(const Duration(hours: 1)).toIso8601String(),
  'user': <String, dynamic>{
    'userId': 11,
    'salonId': 3,
    'defaultBranchId': 1,
    'currentBranchId': branchId,
    'fullName': 'Salon Owner',
    'userType': userType,
    'roles': <String>[role],
    'permissions': <String>['services.view'],
    'branches': <Map<String, dynamic>>[
      <String, dynamic>{
        'branchId': 1,
        'code': 'MAIN',
        'name': 'Main Branch',
        'timeZoneId': 'Asia/Kuwait',
        'isDefault': true,
      },
      <String, dynamic>{
        'branchId': 2,
        'code': 'TWO',
        'name': 'Second Branch',
        'timeZoneId': 'Asia/Kuwait',
        'isDefault': false,
      },
    ],
  },
};

void main() {
  test('login sends credentials and persists numeric owner session', () async {
    final storage = TestStorage();
    final api = TestApiClient(storage)..response = loginResponse();
    final repository = OwnerSessionRepositoryImpl(api, storage);

    final session = await repository.login(
      login: ' owner@example.com ',
      password: 'test-password',
    );

    expect(api.lastPath, '/api/auth/login');
    expect(api.lastBody, <String, dynamic>{
      'login': 'owner@example.com',
      'password': 'test-password',
    });
    expect(session.user.userId, 11);
    expect(session.user.salonId, 3);
    expect(session.user.currentBranchId, 2);
    expect(storage.token, 'test-session-token');

    final restored = await repository.restoreSession();
    expect(restored?.user.currentBranchId, 2);
    expect(api.lastPath, '/api/auth/me');
  });

  test('invalid credentials do not store a session', () async {
    final storage = TestStorage();
    final api = TestApiClient(storage)
      ..failure = const ApiFailure(
        statusCode: 401,
        message: 'Invalid login details',
      );
    final repository = OwnerSessionRepositoryImpl(api, storage);

    await expectLater(
      repository.login(login: 'owner@example.com', password: 'wrong'),
      throwsA(
        isA<ApiFailure>().having(
          (error) => error.statusCode,
          'statusCode',
          401,
        ),
      ),
    );
    expect(storage.token, isNull);
  });

  test('non-owner credentials cannot open the owner app', () async {
    final storage = TestStorage();
    final api = TestApiClient(storage)
      ..response = loginResponse(role: 'CASHIER', userType: 'ADMIN');
    final repository = OwnerSessionRepositoryImpl(api, storage);

    await expectLater(
      repository.login(login: 'staff@example.com', password: 'valid'),
      throwsA(
        isA<ApiFailure>().having(
          (error) => error.statusCode,
          'statusCode',
          403,
        ),
      ),
    );
    expect(storage.token, isNull);
  });

  test('branch switch sends numeric ID and rotates session', () async {
    final storage = TestStorage();
    final api = TestApiClient(storage)..response = loginResponse(branchId: 1);
    final repository = OwnerSessionRepositoryImpl(api, storage);

    await repository.login(login: 'owner@example.com', password: 'valid');
    api.response = loginResponse(branchId: 2);

    final switched = await repository.switchBranch(2);
    expect(api.lastPath, '/api/auth/switch-branch');
    expect(api.lastBody, <String, dynamic>{'branchId': 2});
    expect(switched.user.currentBranchId, 2);
    expect(storage.token, switched.accessToken);
  });

  test(
    'secure-storage failure is reported instead of a generic error',
    () async {
      final storage = TestStorage()..rejectSave = true;
      final api = TestApiClient(storage)..response = loginResponse();
      final repository = OwnerSessionRepositoryImpl(api, storage);

      await expectLater(
        repository.login(login: 'owner@example.com', password: 'valid'),
        throwsA(
          isA<ApiFailure>().having(
            (error) => error.message,
            'message',
            'secure_storage_unavailable',
          ),
        ),
      );
      expect(storage.token, isNull);
    },
  );
}

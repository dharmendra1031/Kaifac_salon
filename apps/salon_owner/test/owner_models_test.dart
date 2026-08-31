import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:salon_owner/core/network/api_client.dart';
import 'package:salon_owner/core/storage/secure_owner_storage.dart';
import 'package:salon_owner/features/dashboard/domain/owner_dashboard_report.dart';
import 'package:salon_owner/features/session/data/owner_session_repository_impl.dart';
import 'package:salon_owner/features/session/domain/owner_session.dart';

void main() {
  test('owner session parses the active branch and accessible branches', () {
    final user = OwnerUser.fromJson(<String, dynamic>{
      'userId': '11111111-1111-4111-8111-111111111111',
      'salonId': '22222222-2222-4222-8222-222222222222',
      'defaultBranchId': '33333333-3333-4333-8333-333333333333',
      'currentBranchId': '44444444-4444-4444-8444-444444444444',
      'fullName': 'Owner User',
      'userType': 'OWNER',
      'roles': <String>['OWNER'],
      'permissions': <String>['reports.view'],
      'branches': <Map<String, dynamic>>[
        <String, dynamic>{
          'branchId': '44444444-4444-4444-8444-444444444444',
          'code': 'MAIN',
          'name': 'Main Branch',
          'timeZoneId': 'Asia/Kolkata',
          'isDefault': false,
        },
      ],
    });

    expect(user.currentBranchId, user.branches.single.branchId);
    expect(user.branches.single.name, 'Main Branch');
  });

  test('operational report parses financial and drill-down values', () {
    final report = DashboardReport.fromJson(<String, dynamic>{
      'branchName': 'Main Branch',
      'from': '2026-07-24',
      'to': '2026-07-30',
      'currencyCode': 'INR',
      'currencyDecimalDigits': 2,
      'grossSales': 1200.5,
      'discounts': 50,
      'tax': 90,
      'refunds': 100,
      'netSales': 1050.5,
      'invoiceCount': 12,
      'appointmentCount': 9,
      'lowStockProductCount': 3,
      'appointmentStatuses': <Map<String, dynamic>>[
        <String, dynamic>{'code': 'COMPLETED', 'value': 0, 'count': 7},
      ],
      'paymentMethods': <Map<String, dynamic>>[
        <String, dynamic>{'code': 'CASH', 'value': 800, 'count': 8},
      ],
      'topServices': <Map<String, dynamic>>[],
      'topEmployees': <Map<String, dynamic>>[],
    });

    expect(report.netSales, 1050.5);
    expect(report.appointmentStatuses.single.count, 7);
    expect(report.paymentMethods.single.value, 800);
  });

  test('owner repository accepts SALON_OWNER user type alias', () async {
    final storage = _MemoryOwnerStorage();
    final api = _OwnerLoginApi(storage);
    final repository = OwnerSessionRepositoryImpl(api, storage);

    final session = await repository.login(
      login: 'owner@example.com',
      password: 'Password1',
    );

    expect(session.user.userType, 'SALON_OWNER');
    expect(session.user.roles, contains('OWNER'));
    expect(await storage.readAccessToken(), 'token');
  });
}

class _OwnerLoginApi extends ApiClient {
  _OwnerLoginApi(SecureOwnerStorage storage)
    : super(baseUrl: 'http://127.0.0.1', storage: storage);

  @override
  Future<Map<String, dynamic>> postJson(
    String path,
    Map<String, dynamic> body,
  ) async {
    expect(path, '/api/auth/login');
    expect(body['login'], 'owner@example.com');
    expect(body['password'], 'Password1');

    return <String, dynamic>{
      'accessToken': 'token',
      'expiresAtUtc': DateTime.now().toUtc().add(
        const Duration(hours: 1),
      ).toIso8601String(),
      'user': <String, dynamic>{
        'userId': '11111111-1111-4111-8111-111111111111',
        'salonId': '22222222-2222-4222-8222-222222222222',
        'defaultBranchId': '33333333-3333-4333-8333-333333333333',
        'currentBranchId': '33333333-3333-4333-8333-333333333333',
        'fullName': 'Salon Owner',
        'userType': 'SALON_OWNER',
        'roles': <String>['OWNER'],
        'permissions': <String>['reports.view'],
        'branches': <Map<String, dynamic>>[
          <String, dynamic>{
            'branchId': '33333333-3333-4333-8333-333333333333',
            'code': 'MAIN',
            'name': 'Main Branch',
            'timeZoneId': 'Asia/Kolkata',
            'isDefault': true,
          },
        ],
      },
    };
  }
}

class _MemoryOwnerStorage extends SecureOwnerStorage {
  _MemoryOwnerStorage() : super(_UnavailableSecureStorage());

  String? _accessToken;
  DateTime? _expiresAtUtc;

  @override
  Future<void> saveSession({
    required String accessToken,
    required DateTime expiresAtUtc,
  }) async {
    _accessToken = accessToken;
    _expiresAtUtc = expiresAtUtc.toUtc();
  }

  @override
  Future<String?> readAccessToken() async => _accessToken;

  @override
  Future<DateTime?> readExpiresAtUtc() async => _expiresAtUtc;

  @override
  Future<void> clearSession() async {
    _accessToken = null;
    _expiresAtUtc = null;
  }
}

class _UnavailableSecureStorage implements FlutterSecureStorage {
  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

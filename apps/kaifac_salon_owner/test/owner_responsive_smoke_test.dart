import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_owner/app/owner_theme.dart';
import 'package:kaifac_salon_owner/app/owner_translations.dart';
import 'package:kaifac_salon_owner/core/network/api_client.dart';
import 'package:kaifac_salon_owner/core/storage/secure_owner_storage.dart';
import 'package:kaifac_salon_owner/features/dashboard/data/owner_dashboard_repository.dart';
import 'package:kaifac_salon_owner/features/dashboard/domain/owner_dashboard_report.dart';
import 'package:kaifac_salon_owner/features/dashboard/presentation/owner_dashboard_controller.dart';
import 'package:kaifac_salon_owner/features/dashboard/presentation/owner_dashboard_page.dart';
import 'package:kaifac_salon_owner/features/session/domain/owner_session.dart';
import 'package:kaifac_salon_owner/features/session/domain/owner_session_repository.dart';
import 'package:kaifac_salon_owner/features/session/presentation/owner_login_page.dart';
import 'package:kaifac_salon_owner/features/session/presentation/owner_session_controller.dart';

class _SignedOutRepository implements OwnerSessionRepository {
  _SignedOutRepository([this.session]);

  final OwnerSession? session;

  @override
  Future<OwnerSession?> restoreSession() async => session;

  @override
  Future<OwnerSession> login({
    required String login,
    required String password,
  }) => throw UnimplementedError();

  @override
  Future<void> logout() async {}

  @override
  Future<OwnerSession> switchBranch(String branchId) =>
      throw UnimplementedError();
}

class _DashboardRepository extends OwnerDashboardRepository {
  _DashboardRepository(SecureOwnerStorage storage)
    : super(ApiClient(baseUrl: 'http://127.0.0.1', storage: storage));

  @override
  Future<DashboardReport> load(DateTime from, DateTime to) async =>
      DashboardReport(
        branchName: 'Central Salon',
        from: from,
        to: to,
        currencyCode: 'KWD',
        currencyDecimalDigits: 3,
        grossSales: 1560,
        discounts: 60,
        tax: 0,
        refunds: 20,
        netSales: 1480,
        invoiceCount: 42,
        appointmentCount: 38,
        lowStockProductCount: 3,
        appointmentStatuses: const <DashboardValue>[
          DashboardValue(code: 'COMPLETED', value: 0, count: 31),
        ],
        paymentMethods: const <DashboardValue>[
          DashboardValue(code: 'CARD', value: 980, count: 25),
        ],
        topServices: const <DashboardValue>[
          DashboardValue(code: 'HAIRCUT', value: 520, count: 16),
        ],
        topEmployees: const <DashboardValue>[
          DashboardValue(code: 'AMAL', value: 720, count: 20),
        ],
      );
}

OwnerSession _ownerSession() => OwnerSession(
  accessToken: 'token',
  expiresAtUtc: DateTime.now().add(const Duration(hours: 1)),
  user: const OwnerUser(
    userId: '11111111-1111-4111-8111-111111111111',
    salonId: '22222222-2222-4222-8222-222222222222',
    defaultBranchId: '33333333-3333-4333-8333-333333333333',
    currentBranchId: '33333333-3333-4333-8333-333333333333',
    fullName: 'Salon Owner',
    userType: 'SALON_OWNER',
    roles: <String>['Owner'],
    permissions: <String>['reports.view'],
    branches: <OwnerBranch>[
      OwnerBranch(
        branchId: '33333333-3333-4333-8333-333333333333',
        code: 'MAIN',
        name: 'Central Salon',
        timeZoneId: 'Asia/Kuwait',
        isDefault: true,
      ),
    ],
  ),
);

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  tearDown(Get.reset);

  testWidgets('owner login remains usable on compact mobile with large text', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(320, 568);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    FlutterSecureStorage.setMockInitialValues(<String, String>{});
    Get.put(
      OwnerSessionController(
        _SignedOutRepository(),
        SecureOwnerStorage(const FlutterSecureStorage()),
      ),
    );

    await tester.pumpWidget(
      GetMaterialApp(
        translations: OwnerTranslations(),
        locale: const Locale('en'),
        theme: OwnerTheme.light(),
        builder:
            (context, child) => MediaQuery(
              data: MediaQuery.of(
                context,
              ).copyWith(textScaler: const TextScaler.linear(1.3)),
              child: child!,
            ),
        home: const OwnerLoginPage(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Owner login'), findsOneWidget);
    expect(find.text('Sign in'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('owner dashboard remains responsive on compact mobile', (
    tester,
  ) async {
    tester.view.physicalSize = const Size(320, 568);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.resetPhysicalSize);
    addTearDown(tester.view.resetDevicePixelRatio);

    FlutterSecureStorage.setMockInitialValues(<String, String>{});
    final storage = SecureOwnerStorage(const FlutterSecureStorage());
    final sessionController = OwnerSessionController(
      _SignedOutRepository(_ownerSession()),
      storage,
    );
    Get.put(sessionController);
    Get.put(
      OwnerDashboardController(
        _DashboardRepository(storage),
        sessionController,
      ),
    );

    await tester.pumpWidget(
      GetMaterialApp(
        translations: OwnerTranslations(),
        locale: const Locale('en'),
        theme: OwnerTheme.light(),
        home: const OwnerDashboardPage(),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Salon Owner'), findsOneWidget);
    expect(find.text('Net sales'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}

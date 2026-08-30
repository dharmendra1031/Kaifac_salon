import 'package:flutter/material.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:salon_customer/app/customer_branding_controller.dart';
import 'package:salon_customer/app/customer_theme.dart';
import 'package:salon_customer/app/customer_translations.dart';
import 'package:salon_customer/core/network/api_client.dart';
import 'package:salon_customer/core/storage/secure_session_storage.dart';
import 'package:salon_customer/features/session/domain/customer_session_repository.dart';
import 'package:salon_customer/features/session/presentation/customer_auth_pages.dart';
import 'package:salon_customer/features/session/presentation/customer_session_controller.dart';

void main() {
  late _FakeSessionRepository repository;

  setUp(() {
    FlutterSecureStorage.setMockInitialValues(<String, String>{});
    repository = _FakeSessionRepository();
    final storage = SecureSessionStorage(const FlutterSecureStorage());
    Get.put(
      CustomerSessionController(repository, storage),
    );
    final api = ApiClient(baseUrl: 'http://localhost:5001', storage: storage);
    Get.put<ApiClient>(api);
    Get.put<CustomerBrandingController>(CustomerBrandingController(api));
  });

  tearDown(Get.reset);

  Widget app(Widget home) => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: home,
  );

  testWidgets('sign-in screen validates and submits credentials', (
    tester,
  ) async {
    await tester.pumpWidget(app(const CustomerSignInPage()));
    await tester.pumpAndSettle();

    expect(find.text('Sign in securely'), findsOneWidget);
    expect(find.text('Forgot password?'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
    await tester.pump();
    expect(find.text('This field is required.'), findsOneWidget);

    await tester.enterText(
      find.byKey(const ValueKey<String>('login-field')),
      '+96550124567',
    );
    await tester.enterText(
      find.byKey(const ValueKey<String>('password-field')),
      'Password1',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Sign in'));
    await tester.pumpAndSettle();

    expect(repository.lastLogin, '+96550124567');
    expect(repository.lastPassword, 'Password1');
  });

  testWidgets('sign-up screen uses activation and confirms password', (
    tester,
  ) async {
    await tester.pumpWidget(app(const CustomerSignUpPage()));
    await tester.pumpAndSettle();

    expect(find.text('Join Salon'), findsOneWidget);
    expect(find.text('Continue with mobile OTP'), findsOneWidget);
    await tester.tap(find.text('Use salon activation code'));
    await tester.pumpAndSettle();
    expect(find.text('Activate your account'), findsOneWidget);

    await tester.enterText(
      find.byKey(const ValueKey<String>('activation-code-field')),
      'cust-101',
    );
    await tester.enterText(
      find.byKey(const ValueKey<String>('password-field')),
      'Password1',
    );
    await tester.enterText(
      find.byKey(const ValueKey<String>('confirm-password-field')),
      'Different1',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Activate account'));
    await tester.pump();
    expect(find.text('Passwords do not match'), findsOneWidget);

    await tester.enterText(
      find.byKey(const ValueKey<String>('confirm-password-field')),
      'Password1',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Activate account'));
    await tester.pumpAndSettle();

    expect(repository.lastActivationCode, 'CUST-101');
    expect(repository.lastPassword, 'Password1');
  });

  testWidgets('sign-in and sign-up screens link to each other', (tester) async {
    await tester.pumpWidget(app(const CustomerSignInPage()));
    await tester.pumpAndSettle();

    final signUpLink = find.widgetWithText(TextButton, 'Sign up');
    await tester.ensureVisible(signUpLink);
    await tester.pumpAndSettle();
    await tester.tap(signUpLink);
    await tester.pumpAndSettle();
    expect(find.byType(CustomerSignUpPage), findsOneWidget);

    final signInLink = find.widgetWithText(TextButton, 'Sign in');
    await tester.ensureVisible(signInLink);
    await tester.pumpAndSettle();
    await tester.tap(signInLink);
    await tester.pumpAndSettle();
    expect(find.byType(CustomerSignInPage), findsOneWidget);
  });
}

class _FakeSessionRepository implements CustomerSessionRepository {
  String? lastLogin;
  String? lastActivationCode;
  String? lastPassword;

  @override
  Future<CustomerSignupOptions> loadSignupOptions(String salonCode) async =>
      const CustomerSignupOptions(
        mobileOtpEnabled: true,
        activationCodeEnabled: true,
      );

  @override
  Future<CustomerSignupOtpChallenge> requestSignupOtp(
    String salonCode,
    String mobile,
  ) async {
    final now = DateTime.now().toUtc();
    return CustomerSignupOtpChallenge(
      challengeId: 'challenge',
      expiresAtUtc: now.add(const Duration(minutes: 10)),
      resendAvailableAtUtc: now.add(const Duration(seconds: 30)),
      testCode: '123456',
    );
  }

  @override
  Future<String> verifySignupOtp(String challengeId, String code) async =>
      'token';

  @override
  Future<void> completeMobileSignup(CustomerMobileSignupDraft draft) async {}

  @override
  Future<void> activate(String activationCode, String password) async {
    lastActivationCode = activationCode;
    lastPassword = password;
  }

  @override
  Future<void> clearSession() async {}

  @override
  Future<String?> restoreAccessToken() async => null;

  @override
  Future<void> validateCurrentSession() async {}

  @override
  Future<void> saveAccessToken(String accessToken) async {}

  @override
  Future<void> signIn(String login, String password) async {
    lastLogin = login;
    lastPassword = password;
  }
}

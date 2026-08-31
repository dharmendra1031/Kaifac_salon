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
import 'package:salon_customer/features/session/presentation/customer_mobile_signup_pages.dart';
import 'package:salon_customer/features/session/presentation/customer_session_controller.dart';

void main() {
  late _FakeSignupRepository repository;
  late CustomerSessionController session;

  setUp(() {
    FlutterSecureStorage.setMockInitialValues(<String, String>{});
    repository = _FakeSignupRepository();
    final storage = SecureSessionStorage(const FlutterSecureStorage());
    session = CustomerSessionController(repository, storage);
    Get.put<CustomerSessionController>(session);

    final api = ApiClient(baseUrl: 'http://localhost:5001', storage: storage);
    final branding = CustomerBrandingController(api);
    branding.salonName.value = 'Kaifac Salon';
    branding.salonCode.value = 'KAIFAC';
    Get.put<CustomerBrandingController>(branding);
  });

  tearDown(Get.reset);

  Widget app() => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: const CustomerMobileSignupPage(),
  );

  testWidgets('mobile OTP signup completes and authenticates the customer', (
    tester,
  ) async {
    await tester.pumpWidget(app());
    await tester.pumpAndSettle();

    await tester.enterText(
      find.byKey(const ValueKey<String>('signup-mobile')),
      '50123456',
    );
    await tester.tap(find.widgetWithText(FilledButton, 'Send OTP'));
    await tester.pumpAndSettle();

    expect(repository.lastSalonCode, 'KAIFAC');
    expect(repository.lastMobile, '50123456');
    expect(find.text('Enter verification code'), findsOneWidget);
    expect(find.text('Local test OTP'), findsOneWidget);

    final otpField = tester.widget<TextField>(
      find.byKey(const ValueKey<String>('signup-otp')),
    );
    expect(otpField.controller?.text, '123456');

    await tester.tap(find.widgetWithText(FilledButton, 'Verify & continue'));
    await tester.pumpAndSettle();

    expect(repository.lastChallengeId, 'challenge-1');
    expect(repository.lastOtp, '123456');
    expect(find.text('Secure your account'), findsOneWidget);

    await tester.enterText(
      find.byKey(const ValueKey<String>('signup-password')),
      'Password1',
    );
    await tester.enterText(
      find.byType(TextFormField).at(1),
      'Password1',
    );
    final createAccountButton = find.widgetWithText(
      FilledButton,
      'Create account & sign in',
    );
    await tester.ensureVisible(createAccountButton);
    await tester.pumpAndSettle();
    await tester.tap(createAccountButton);
    await tester.pumpAndSettle();

    expect(repository.completedDraft, isNotNull);
    expect(repository.completedDraft?.challengeId, 'challenge-1');
    expect(repository.completedDraft?.registrationToken, 'registration-token');
    expect(repository.completedDraft?.password, 'Password1');
    expect(session.hasAuthenticatedSession.value, isTrue);
  });
}

class _FakeSignupRepository implements CustomerSessionRepository {
  String? lastSalonCode;
  String? lastMobile;
  String? lastChallengeId;
  String? lastOtp;
  CustomerMobileSignupDraft? completedDraft;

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
    lastSalonCode = salonCode;
    lastMobile = mobile;
    final now = DateTime.now().toUtc();
    return CustomerSignupOtpChallenge(
      challengeId: 'challenge-1',
      expiresAtUtc: now.add(const Duration(minutes: 10)),
      resendAvailableAtUtc: now,
      testCode: '123456',
    );
  }

  @override
  Future<String> verifySignupOtp(String challengeId, String code) async {
    lastChallengeId = challengeId;
    lastOtp = code;
    return 'registration-token';
  }

  @override
  Future<void> completeMobileSignup(CustomerMobileSignupDraft draft) async {
    completedDraft = draft;
  }

  @override
  Future<void> activate(String activationCode, String password) async {}

  @override
  Future<void> clearSession() async {}

  @override
  Future<String?> restoreAccessToken() async => null;

  @override
  Future<void> validateCurrentSession() async {}

  @override
  Future<void> saveAccessToken(String accessToken) async {}

  @override
  Future<void> signIn(String login, String password) async {}
}

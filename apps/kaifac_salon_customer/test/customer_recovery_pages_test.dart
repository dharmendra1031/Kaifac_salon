import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/session/presentation/customer_recovery_pages.dart';

void main() {
  tearDown(Get.reset);

  Widget app(Widget home) => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: home,
  );

  testWidgets('moves through phone, OTP and new-password recovery', (
    tester,
  ) async {
    await tester.pumpWidget(app(const CustomerForgotPasswordPage()));
    await tester.pumpAndSettle();

    expect(find.text('Forgot your password?'), findsOneWidget);
    await tester.enterText(find.byType(TextFormField), '+96550124567');
    await tester.tap(
      find.widgetWithText(FilledButton, 'Send verification code'),
    );
    await tester.pumpAndSettle();

    expect(find.byType(CustomerOtpVerificationPage), findsOneWidget);
    for (var index = 0; index < 4; index++) {
      await tester.enterText(
        find.byKey(ValueKey<String>('otp-$index')),
        '$index',
      );
    }
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Verify & continue'));
    await tester.pumpAndSettle();

    expect(find.byType(CustomerCreatePasswordPage), findsOneWidget);
    expect(find.text('Create a new password'), findsOneWidget);
  });

  testWidgets('renders reusable offline and payment-timeout states', (
    tester,
  ) async {
    var retried = false;
    await tester.pumpWidget(
      app(
        CustomerErrorStatePage(
          type: CustomerErrorStateType.offline,
          onPrimaryAction: () => retried = true,
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('No internet connection'), findsNWidgets(2));
    await tester.tap(find.widgetWithText(FilledButton, 'Try again'));
    expect(retried, isTrue);

    await tester.pumpWidget(
      app(
        const CustomerErrorStatePage(
          type: CustomerErrorStateType.paymentTimeout,
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Payment timed out'), findsNWidgets(2));
    expect(find.text('Retry payment'), findsOneWidget);
  });

  testWidgets('renders no-slot and payment-failure states', (tester) async {
    for (final type in <CustomerErrorStateType>[
      CustomerErrorStateType.noSlots,
      CustomerErrorStateType.paymentFailed,
    ]) {
      await tester.pumpWidget(
        GetMaterialApp(
          translations: CustomerTranslations(),
          locale: const Locale('en'),
          theme: CustomerTheme.light(),
          home: CustomerErrorStatePage(type: type),
        ),
      );
      await tester.pump();
      expect(find.byType(CustomerErrorStatePage), findsOneWidget);
      expect(tester.takeException(), isNull);
    }
  });
}

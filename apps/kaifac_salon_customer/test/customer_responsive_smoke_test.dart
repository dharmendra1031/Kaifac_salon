import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_booking_management_pages.dart';
import 'package:kaifac_salon_customer/features/engagement/presentation/customer_engagement_pages.dart';

void main() {
  tearDown(Get.reset);

  Widget app(Widget home) => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    builder:
        (context, child) => MediaQuery(
          data: MediaQuery.of(
            context,
          ).copyWith(textScaler: const TextScaler.linear(1.3)),
          child: child!,
        ),
    home: home,
  );

  Future<void> verifyCompact(WidgetTester tester, Widget page) async {
    await tester.binding.setSurfaceSize(const Size(320, 568));
    await tester.pumpWidget(app(page));
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
  }

  testWidgets('primary customer destinations fit compact Android screens', (
    tester,
  ) async {
    addTearDown(() => tester.binding.setSurfaceSize(null));

    await verifyCompact(tester, const CustomerBookingsPage());
    await verifyCompact(tester, const CustomerOffersPage());
    await verifyCompact(tester, const CustomerNotificationsPage());
  });

  testWidgets('account and support pages tolerate larger text', (tester) async {
    addTearDown(() => tester.binding.setSurfaceSize(null));

    await verifyCompact(tester, const CustomerLoyaltyPage());
    await verifyCompact(tester, const CustomerFavoritesPage(staff: false));
    await verifyCompact(tester, const CustomerHelpPage());
    await verifyCompact(
      tester,
      const CustomerLegalPage(
        title: 'Privacy policy',
        body: 'Your privacy and account information remain protected.',
      ),
    );
  });
}

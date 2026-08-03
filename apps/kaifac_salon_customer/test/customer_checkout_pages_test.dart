import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/booking/domain/customer_booking_models.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_checkout_pages.dart';
import 'package:kaifac_salon_customer/features/catalog/domain/customer_catalog.dart';

void main() {
  const service = CustomerCatalogService(
    id: 'service-1',
    nameEnglish: 'Haircut & Styling',
    nameArabic: 'قص وتصفيف الشعر',
    durationMinutes: 45,
    price: 12,
  );
  const catalog = CustomerCatalog(
    salonName: 'Keifac Salon',
    currencyCode: 'KWD',
    currencySymbol: 'KWD',
    currencyDecimalDigits: 3,
    selectedBranchId: 'branch-1',
    branches: <CustomerCatalogBranch>[],
    categories: <CustomerCatalogCategory>[],
  );
  const staff = CustomerBookingStaff(
    id: 'maya-ali',
    name: 'Maya Ali',
    role: 'Colour specialist',
  );

  tearDown(Get.reset);

  testWidgets('applies coupon and completes the payment-state flow', (
    tester,
  ) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: CustomerBookingSummaryPage(
          service: service,
          catalog: catalog,
          staff: staff,
          date: DateTime(2026, 8, 3),
          time: '10:00 AM',
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Review your booking'), findsOneWidget);
    expect(find.text('Maya Ali'), findsOneWidget);
    expect(find.text('KWD 12.000'), findsNWidgets(2));

    await tester.tap(find.text('Apply coupon'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerCouponPage), findsOneWidget);

    await tester.tap(find.widgetWithText(TextButton, 'Use'));
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Apply coupon'));
    await tester.pumpAndSettle();

    expect(find.text('10% discount applied'), findsOneWidget);
    expect(find.text('KWD 10.800'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Continue to payment'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerPaymentMethodPage), findsOneWidget);
    expect(find.text('Choose how to pay'), findsOneWidget);

    await tester.tap(find.text('Pay at salon'));
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Pay now · KWD 10.800'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerPaymentSuccessPage), findsOneWidget);
    expect(find.text('Payment successful'), findsOneWidget);
  });
}

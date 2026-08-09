import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:salon_customer/app/customer_theme.dart';
import 'package:salon_customer/app/customer_translations.dart';
import 'package:salon_customer/features/booking/domain/customer_booking_models.dart';
import 'package:salon_customer/features/booking/presentation/customer_checkout_pages.dart';
import 'package:salon_customer/features/catalog/domain/customer_catalog.dart';
import 'package:salon_customer/features/offers/domain/customer_offer_models.dart';

void main() {
  const service = CustomerCatalogService(
    id: 'service-1',
    nameEnglish: 'Haircut & Styling',
    nameArabic: 'قص وتصفيف الشعر',
    durationMinutes: 45,
    price: 12,
  );
  const catalog = CustomerCatalog(
    salonName: 'Salon',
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

  testWidgets('validates coupon and completes the booking flow', (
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
          couponValidator:
              (code, branchId, serviceIds) async => CustomerCouponValidation(
                isValid: true,
                code: code,
                eligibleSubtotal: 12,
                discountAmount: 1.2,
                totalAfterDiscount: 10.8,
              ),
          bookingAction: () async {},
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Review your booking'), findsOneWidget);
    expect(find.text('Maya Ali'), findsOneWidget);
    await tester.drag(find.byType(ListView), const Offset(0, -260));
    await tester.pumpAndSettle();
    expect(find.text('KWD 12.000'), findsNWidgets(2));

    await tester.drag(find.byType(ListView), const Offset(0, 260));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Apply coupon'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerCouponPage), findsOneWidget);

    await tester.enterText(find.byType(TextField), 'TEST10');
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Apply coupon'));
    await tester.pumpAndSettle();

    expect(find.text('TEST10'), findsOneWidget);
    await tester.drag(find.byType(ListView), const Offset(0, -300));
    await tester.pumpAndSettle();
    expect(find.text('KWD 10.800'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Continue to payment'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerPaymentMethodPage), findsOneWidget);
    expect(find.text('Choose how to pay'), findsOneWidget);

    expect(find.text('Credit or debit card'), findsNothing);
    expect(find.text('Local bank payment'), findsNothing);
    await tester.tap(
      find.widgetWithText(
        FilledButton,
        'Confirm booking · Pay KWD 10.800 at salon',
      ),
    );
    await tester.pumpAndSettle();
    expect(find.byType(CustomerPaymentSuccessPage), findsOneWidget);
    expect(find.text('Booking confirmed'), findsOneWidget);
  });

  testWidgets('hides coupon action without hiding booking details', (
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
          policy: const CustomerBookingPolicy(couponsEnabled: false),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Haircut & Styling'), findsOneWidget);
    expect(find.text('Maya Ali'), findsOneWidget);
    expect(find.text('Apply coupon'), findsNothing);
  });
}

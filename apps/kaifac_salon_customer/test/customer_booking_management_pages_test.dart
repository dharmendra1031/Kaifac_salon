import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_booking_management_pages.dart';

void main() {
  tearDown(Get.reset);

  testWidgets('manages upcoming and past booking actions', (tester) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: CustomerBookingsPage(
          bookingsOverride: <CustomerBookingPreview>[
            CustomerBookingPreview(
              id: 'KFAC-24081',
              serviceName: 'Haircut & Styling',
              stylistName: 'Maya Ali',
              date: DateTime.now().add(const Duration(days: 2)),
              time: '10:00:00',
              priceLabel: 'KWD 12.000',
              isUpcoming: true,
            ),
            CustomerBookingPreview(
              id: 'KFAC-24082',
              serviceName: 'Hair Spa',
              stylistName: 'Emma Johnson',
              date: DateTime.now().add(const Duration(days: 9)),
              time: '11:30:00',
              priceLabel: 'KWD 18.000',
              isUpcoming: true,
            ),
            CustomerBookingPreview(
              id: 'KFAC-23944',
              serviceName: 'Hair Spa',
              stylistName: 'Emma Johnson',
              date: DateTime.now().subtract(const Duration(days: 14)),
              time: '14:00:00',
              priceLabel: 'KWD 18.000',
              isUpcoming: false,
            ),
          ],
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('My bookings'), findsOneWidget);
    expect(find.text('Haircut & Styling'), findsOneWidget);
    expect(find.text('Hair Spa'), findsOneWidget);

    await tester.tap(find.text('Haircut & Styling'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerBookingDetailsPage), findsOneWidget);
    expect(find.text('Confirmed'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Reschedule booking'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerRescheduleBookingPage), findsOneWidget);
    expect(find.byType(CalendarDatePicker), findsOneWidget);
    expect(
      tester
          .widget<FilledButton>(
            find.widgetWithText(FilledButton, 'Confirm reschedule'),
          )
          .onPressed,
      isNull,
    );

    await tester.pageBack();
    await tester.pumpAndSettle();
    await tester.pageBack();
    await tester.pumpAndSettle();

    await tester.tap(find.text('Past'));
    await tester.pumpAndSettle();
    expect(find.text('Hair Spa'), findsOneWidget);
    await tester.tap(find.text('Hair Spa'));
    await tester.pumpAndSettle();
    expect(find.text('Completed'), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Rate & review'));
    await tester.pumpAndSettle();
    expect(find.byType(CustomerBookingReviewPage), findsOneWidget);
    expect(find.text('How was your visit?'), findsOneWidget);

    await tester.tap(find.byTooltip('5'));
    await tester.pump();
    expect(
      tester
          .widget<FilledButton>(
            find.widgetWithText(FilledButton, 'Submit review'),
          )
          .onPressed,
      isNotNull,
    );
  });

  testWidgets('explains empty upcoming bookings', (tester) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: const CustomerBookingsPage(
          bookingsOverride: <CustomerBookingPreview>[],
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('No upcoming bookings'), findsOneWidget);
    expect(
      find.textContaining('date, time and status'),
      findsOneWidget,
    );
  });
}

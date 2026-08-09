import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:salon_customer/app/customer_theme.dart';
import 'package:salon_customer/app/customer_translations.dart';
import 'package:salon_customer/features/booking/presentation/customer_booking_flow_pages.dart';
import 'package:salon_customer/features/booking/domain/customer_booking_models.dart';
import 'package:salon_customer/features/catalog/domain/customer_catalog.dart';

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

  tearDown(Get.reset);

  testWidgets('moves from staff selection through date to time selection', (
    tester,
  ) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: CustomerStaffSelectionPage(
          service: service,
          catalog: catalog,
          staffOverride: <CustomerBookingStaff>[
            CustomerBookingStaff(
              id: 'employee-1',
              name: 'Maya Ali',
              role: 'STYLIST',
            ),
          ],
          slotsOverride: <CustomerBookingSlot>[
            CustomerBookingSlot(
              date: DateTime(2026, 8, 5),
              startTime: '09:00:00',
              endTime: '09:45:00',
              assignments: const <CustomerBookingAssignment>[
                CustomerBookingAssignment(
                  serviceId: 'service-1',
                  employeeId: 'employee-1',
                  employeeName: 'Maya Ali',
                ),
              ],
            ),
          ],
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Choose your stylist'), findsOneWidget);
    expect(find.text('Any available stylist'), findsOneWidget);
    expect(find.text('Maya Ali'), findsOneWidget);

    await tester.tap(find.text('Maya Ali'));
    await tester.tap(find.widgetWithText(FilledButton, 'Continue'));
    await tester.pumpAndSettle();

    expect(find.byType(CustomerDateSelectionPage), findsOneWidget);
    expect(find.text('Select a date'), findsOneWidget);
    expect(find.byType(CalendarDatePicker), findsOneWidget);

    await tester.tap(find.widgetWithText(FilledButton, 'Continue'));
    await tester.pumpAndSettle();

    expect(find.byType(CustomerTimeSelectionPage), findsOneWidget);
    expect(find.text('Select a time'), findsOneWidget);
    expect(find.text('Morning'), findsOneWidget);
    expect(find.text('09:00:00'), findsOneWidget);
    expect(
      tester
          .widget<FilledButton>(find.widgetWithText(FilledButton, 'Continue'))
          .onPressed,
      isNull,
    );

    await tester.tap(find.text('09:00:00'));
    await tester.pumpAndSettle();
    expect(
      tester
          .widget<FilledButton>(find.widgetWithText(FilledButton, 'Continue'))
          .onPressed,
      isNotNull,
    );
  });

  testWidgets('keeps continue disabled until booking policy is loaded', (
    tester,
  ) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: const CustomerStaffSelectionPage(
          service: service,
          catalog: catalog,
          staffOverride: <CustomerBookingStaff>[],
        ),
      ),
    );

    expect(
      tester
          .widget<FilledButton>(find.widgetWithText(FilledButton, 'Continue'))
          .onPressed,
      isNull,
    );
  });
}

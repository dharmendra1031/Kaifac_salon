import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:salon_owner/app/owner_translations.dart';
import 'package:salon_owner/features/dashboard/domain/owner_dashboard_report.dart';
import 'package:salon_owner/features/dashboard/presentation/owner_dashboard_sections.dart';

void main() {
  final report = DashboardReport(
    branchName: 'Main',
    from: DateTime(2026, 10, 27),
    to: DateTime(2026, 11, 2),
    currencyCode: 'KWD',
    currencyDecimalDigits: 3,
    grossSales: 5,
    discounts: 1,
    tax: 0,
    refunds: 0,
    netSales: 4,
    invoiceCount: 1,
    appointmentCount: 0,
    lowStockProductCount: 0,
    appointmentStatuses: const <DashboardValue>[],
    paymentMethods: const <DashboardValue>[
      DashboardValue(code: 'CASH', value: 5, count: 1),
    ],
    topServices: const <DashboardValue>[],
    topEmployees: const <DashboardValue>[],
  );

  for (final width in <double>[320, 390, 768, 1024]) {
    testWidgets('premium metrics fit a ${width.toInt()}px viewport', (
      tester,
    ) async {
      await tester.binding.setSurfaceSize(Size(width, 900));
      addTearDown(() => tester.binding.setSurfaceSize(null));

      await tester.pumpWidget(
        GetMaterialApp(
          translations: OwnerTranslations(),
          locale: const Locale('en'),
          fallbackLocale: const Locale('en'),
          home: Scaffold(
            body: SingleChildScrollView(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  children: <Widget>[
                    OwnerMetricGrid(report: report),
                    const SizedBox(height: 16),
                    OwnerSalesBreakdown(report: report),
                    const SizedBox(height: 16),
                    OwnerPaymentMix(report: report),
                  ],
                ),
              ),
            ),
          ),
        ),
      );
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      expect(find.text('Net sales'), findsWidgets);
      expect(find.text('KWD 4.000'), findsWidgets);
    });
  }

  testWidgets('Arabic dashboard labels are translated', (tester) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: OwnerTranslations(),
        locale: const Locale('ar'),
        home: Scaffold(body: OwnerMetricGrid(report: report)),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('صافي المبيعات'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}

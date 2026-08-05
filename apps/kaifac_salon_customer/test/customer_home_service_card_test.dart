import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/catalog/domain/customer_catalog.dart';
import 'package:kaifac_salon_customer/features/home/presentation/customer_home_page.dart';
import 'package:kaifac_salon_customer/features/booking/domain/customer_booking_models.dart';

void main() {
  const catalog = CustomerCatalog(
    salonName: 'Keifac Salon',
    currencyCode: 'INR',
    currencySymbol: '₹',
    currencyDecimalDigits: 2,
    selectedBranchId: 'branch-1',
    branches: <CustomerCatalogBranch>[],
    categories: <CustomerCatalogCategory>[],
  );

  Future<void> pumpCards(
    WidgetTester tester, {
    required Size size,
    required double textScale,
  }) async {
    await tester.binding.setSurfaceSize(size);
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        builder:
            (context, child) => MediaQuery(
              data: MediaQuery.of(
                context,
              ).copyWith(textScaler: TextScaler.linear(textScale)),
              child: child!,
            ),
        home: Scaffold(
          body: SizedBox(
            height: 270,
            child: ListView(
              scrollDirection: Axis.horizontal,
              children: <Widget>[
                CustomerHomeServiceCard(
                  width: 156,
                  catalog: catalog,
                  recommended: true,
                  recommendationLabel: 'Saved',
                  nextSlot: CustomerBookingSlot(
                    date: DateTime.now(),
                    startTime: '15:30',
                    endTime: '16:00',
                    assignments: const <CustomerBookingAssignment>[],
                  ),
                  service: CustomerCatalogService(
                    id: 'haircut',
                    nameEnglish: 'Classic Haircut',
                    nameArabic: '',
                    durationMinutes: 30,
                    price: 450,
                    averageRating: 4.8,
                    reviewCount: 24,
                    isBookable: true,
                  ),
                ),
                CustomerHomeServiceCard(
                  width: 190,
                  catalog: catalog,
                  service: CustomerCatalogService(
                    id: 'spa',
                    nameEnglish: 'Nourishing Hair Spa',
                    nameArabic: '',
                    durationMinutes: 75,
                    price: 1400,
                    isBookable: false,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
    await tester.pumpAndSettle();
  }

  testWidgets('service cards render real rating and availability states', (
    tester,
  ) async {
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await pumpCards(tester, size: const Size(390, 844), textScale: 1);

    expect(find.text('4.8 (24)'), findsOneWidget);
    expect(find.textContaining('Today,'), findsOneWidget);
    expect(find.text('Saved'), findsOneWidget);
    expect(find.text('Unavailable'), findsOneWidget);
    expect(find.text('Book'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('service cards fit compact screens with larger text', (
    tester,
  ) async {
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await pumpCards(tester, size: const Size(320, 568), textScale: 1.3);

    expect(find.text('Classic Haircut'), findsOneWidget);
    expect(find.text('Unavailable'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('service cards remain bounded on wide phones', (tester) async {
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await pumpCards(tester, size: const Size(600, 960), textScale: 1);

    expect(find.byType(CustomerHomeServiceCard), findsNWidgets(2));
    expect(tester.takeException(), isNull);
  });
}

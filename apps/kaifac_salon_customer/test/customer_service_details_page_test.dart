import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/catalog/domain/customer_catalog.dart';
import 'package:kaifac_salon_customer/features/catalog/presentation/customer_service_details_page.dart';

void main() {
  const service = CustomerCatalogService(
    id: 'service-1',
    nameEnglish: 'Haircut & Styling',
    nameArabic: 'قص وتصفيف الشعر',
    descriptionEnglish: 'A precision haircut and professional styling.',
    descriptionArabic: 'قص دقيق وتصفيف احترافي للشعر.',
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

  tearDown(Get.reset);

  testWidgets('renders Figma-aligned service details in English', (
    tester,
  ) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: const CustomerServiceDetailsPage(
          service: service,
          catalog: catalog,
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byType(CustomerServiceDetailsPage), findsOneWidget);
    await tester.drag(find.byType(ListView), const Offset(0, -420));
    await tester.pumpAndSettle();
    expect(find.text('Haircut & Styling'), findsNWidgets(2));
    expect(find.text('About this service'), findsOneWidget);
    expect(find.text('45 minutes'), findsOneWidget);
    expect(find.text('KWD 12.000'), findsOneWidget);
    expect(find.text('Book this service'), findsOneWidget);
  });

  testWidgets('renders Arabic copy with RTL direction', (tester) async {
    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('ar'),
        theme: CustomerTheme.light(),
        home: const CustomerServiceDetailsPage(
          service: service,
          catalog: catalog,
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.byType(CustomerServiceDetailsPage), findsOneWidget);
    await tester.drag(find.byType(ListView), const Offset(0, -420));
    await tester.pumpAndSettle();
    expect(find.text('قص وتصفيف الشعر'), findsNWidgets(2));
    expect(find.text('حول هذه الخدمة'), findsOneWidget);
    expect(find.text('Book this service'), findsOneWidget);
    final directions = tester.widgetList<Directionality>(
      find.byType(Directionality),
    );
    expect(
      directions.any((value) => value.textDirection == TextDirection.rtl),
      isTrue,
    );
  });
}

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_shell_page.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';

void main() {
  testWidgets('bottom navigation keeps each primary destination available', (
    tester,
  ) async {
    await tester.binding.setSurfaceSize(const Size(320, 640));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    final pages = List<Widget>.generate(
      4,
      (index) => Center(child: Text('page-$index')),
    );

    await tester.pumpWidget(
      GetMaterialApp(
        translations: CustomerTranslations(),
        locale: const Locale('en'),
        theme: CustomerTheme.light(),
        home: CustomerShellPage(pages: pages),
      ),
    );

    expect(find.text('page-0'), findsOneWidget);
    for (final label in <String>['Home', 'Bookings', 'Offers', 'Profile']) {
      expect(find.text(label), findsOneWidget);
    }

    await tester.tap(find.text('Offers'));
    await tester.pumpAndSettle();
    expect(find.text('page-2'), findsOneWidget);

    await tester.tap(find.text('Profile'));
    await tester.pumpAndSettle();
    expect(find.text('page-3'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}

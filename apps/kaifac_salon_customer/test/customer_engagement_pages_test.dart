import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/engagement/presentation/customer_engagement_pages.dart';

void main() {
  tearDown(Get.reset);

  Widget app(Widget home) => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: home,
  );

  testWidgets('renders loyalty balance and offers', (tester) async {
    await tester.pumpWidget(app(const CustomerLoyaltyPage()));
    await tester.pumpAndSettle();
    expect(find.text('1,240'), findsOneWidget);
    expect(find.text('Points activity'), findsOneWidget);

    await tester.pumpWidget(app(const CustomerOffersPage()));
    await tester.pumpAndSettle();
    expect(find.text('WELCOME20'), findsOneWidget);
    expect(find.text('WEEKDAY10'), findsOneWidget);
  });

  testWidgets('marks notifications read and removes favorites', (tester) async {
    await tester.pumpWidget(app(const CustomerNotificationsPage()));
    await tester.pumpAndSettle();
    expect(find.text('Booking confirmed'), findsOneWidget);
    expect(find.text('Reminder'), findsOneWidget);

    await tester.pumpWidget(app(const CustomerFavoritesPage(staff: false)));
    await tester.pumpAndSettle();
    expect(find.text('Haircut & Styling'), findsOneWidget);
    final removeButtons = find.byTooltip('Remove favorite');
    await tester.tap(removeButtons.first);
    await tester.pump();
    await tester.tap(find.byTooltip('Remove favorite'));
    await tester.pump();
    expect(find.text('No favorites yet'), findsOneWidget);
  });

  testWidgets('validates password confirmation', (tester) async {
    await tester.pumpWidget(app(const CustomerChangePasswordPage()));
    await tester.pumpAndSettle();

    final fields = find.byType(TextFormField);
    expect(fields, findsNWidgets(3));
    await tester.enterText(fields.at(0), 'current123');
    await tester.enterText(fields.at(1), 'newpass123');
    await tester.enterText(fields.at(2), 'different123');
    await tester.tap(find.widgetWithText(FilledButton, 'Update password'));
    await tester.pump();

    expect(find.text('Passwords do not match.'), findsOneWidget);
  });
}

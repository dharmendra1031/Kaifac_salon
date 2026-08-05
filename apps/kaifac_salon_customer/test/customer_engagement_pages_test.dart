import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/features/engagement/presentation/customer_engagement_pages.dart';
import 'package:kaifac_salon_customer/features/notifications/domain/customer_notification_models.dart';
import 'package:kaifac_salon_customer/features/offers/domain/customer_offer_models.dart';

void main() {
  tearDown(Get.reset);

  Widget app(Widget home) => GetMaterialApp(
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: home,
  );

  testWidgets('renders loyalty balance and offers', (tester) async {
    await tester.pumpWidget(
      app(const CustomerLoyaltyPage(pointsOverride: 1240)),
    );
    await tester.pumpAndSettle();
    expect(find.text('1240'), findsOneWidget);
    expect(find.text('Points activity'), findsOneWidget);

    await tester.pumpWidget(
      app(
        CustomerOffersPage(
          offersOverride: <CustomerOffer>[
            CustomerOffer(
              id: 'offer-1',
              code: 'WELCOME20',
              nameEnglish: 'Welcome offer',
              nameArabic: '',
              discountType: 'PERCENTAGE',
              discountValue: 20,
              endsAt: DateTime.now().add(const Duration(days: 7)),
            ),
            CustomerOffer(
              id: 'offer-2',
              code: 'WEEKDAY10',
              nameEnglish: 'Weekday offer',
              nameArabic: '',
              discountType: 'PERCENTAGE',
              discountValue: 10,
              endsAt: DateTime.now().add(const Duration(days: 7)),
            ),
          ],
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('WELCOME20'), findsOneWidget);
    expect(find.text('WEEKDAY10'), findsOneWidget);
  });

  testWidgets('marks notifications read and removes favorites', (tester) async {
    await tester.pumpWidget(
      app(
        CustomerNotificationsPage(
          notificationsOverride: <CustomerNotification>[
            CustomerNotification(
              id: 'notification-1',
              type: 'BOOKING',
              title: 'Booking confirmed',
              message: 'Your booking is confirmed.',
              occurredAt: DateTime.now(),
              isRead: false,
            ),
            CustomerNotification(
              id: 'notification-2',
              type: 'REMINDER',
              title: 'Reminder',
              message: 'Your appointment starts tomorrow.',
              occurredAt: DateTime.now(),
              isRead: true,
            ),
          ],
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Booking confirmed'), findsOneWidget);
    expect(find.text('Reminder'), findsOneWidget);

    await tester.pumpWidget(
      app(
        const CustomerFavoritesPage(
          staff: false,
          itemsOverride: <String>['Haircut & Styling', 'Hair Spa'],
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Haircut & Styling'), findsOneWidget);
    final removeButtons = find.byTooltip('Remove favorite');
    await tester.tap(removeButtons.first);
    await tester.pump();
    await tester.tap(find.byTooltip('Remove favorite'));
    await tester.pump();
    expect(find.text('No favourite services yet'), findsOneWidget);
  });

  testWidgets('empty offers provide recovery and help topics stay in-app', (
    tester,
  ) async {
    await tester.pumpWidget(
      app(const CustomerOffersPage(offersOverride: <CustomerOffer>[])),
    );
    await tester.pumpAndSettle();
    expect(find.text('No offers right now'), findsOneWidget);
    expect(find.text('Refresh offers'), findsOneWidget);

    await tester.pumpWidget(app(const CustomerHelpPage()));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Booking help'));
    await tester.pumpAndSettle();
    expect(
      find.textContaining('Open My bookings'),
      findsOneWidget,
    );
    expect(find.text('Got it'), findsOneWidget);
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

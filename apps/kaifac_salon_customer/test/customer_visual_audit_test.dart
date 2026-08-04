import 'dart:async';
import 'dart:io';
import 'dart:ui' as ui;

import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:kaifac_salon_customer/app/customer_theme.dart';
import 'package:kaifac_salon_customer/app/customer_translations.dart';
import 'package:kaifac_salon_customer/app/customer_shell_page.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_booking_management_pages.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_booking_flow_pages.dart';
import 'package:kaifac_salon_customer/features/booking/presentation/customer_checkout_pages.dart';
import 'package:kaifac_salon_customer/features/booking/domain/customer_booking_models.dart';
import 'package:kaifac_salon_customer/features/benefits/presentation/customer_benefits_page.dart';
import 'package:kaifac_salon_customer/features/catalog/domain/customer_catalog.dart';
import 'package:kaifac_salon_customer/features/catalog/presentation/customer_service_details_page.dart';
import 'package:kaifac_salon_customer/features/engagement/presentation/customer_engagement_pages.dart';
import 'package:kaifac_salon_customer/features/session/presentation/customer_recovery_pages.dart';

void main() {
  const service = CustomerCatalogService(
    id: 'service-1',
    nameEnglish: 'Haircut & Styling',
    nameArabic: 'قص وتصفيف الشعر',
    descriptionEnglish: 'A precision haircut and professional styling.',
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
  final booking = CustomerBookingPreview(
    id: 'KFAC-24081',
    serviceName: 'Haircut & Styling',
    stylistName: 'Maya Ali',
    date: DateTime(2026, 8, 12),
    time: '3:00 PM',
    priceLabel: 'KWD 12.000',
    isUpcoming: true,
  );
  final captureKey = GlobalKey();
  final outputDirectory = Directory('../../.artifacts/mobile-audit');
  var fontsLoaded = false;

  Future<void> loadAuditFonts(WidgetTester tester) async {
    if (fontsLoaded) return;
    await tester.runAsync(() async {
      final textBytes = await File('C:/Windows/Fonts/arial.ttf').readAsBytes();
      final iconBytes =
          await File(
            'C:/src/flutter/bin/cache/artifacts/material_fonts/MaterialIcons-Regular.otf',
          ).readAsBytes();
      await (FontLoader('AuditArial')
        ..addFont(Future.value(ByteData.sublistView(textBytes)))).load();
      await (FontLoader('Roboto')
        ..addFont(Future.value(ByteData.sublistView(textBytes)))).load();
      await (FontLoader('MaterialIcons')
        ..addFont(Future.value(ByteData.sublistView(iconBytes)))).load();
    });
    fontsLoaded = true;
  }

  Future<void> capture(WidgetTester tester, String name) async {
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 800));
    await tester.runAsync(() async {
      final boundary =
          captureKey.currentContext!.findRenderObject()!
              as RenderRepaintBoundary;
      final image = await boundary.toImage(pixelRatio: 1);
      final data = await image.toByteData(format: ui.ImageByteFormat.png);
      await outputDirectory.create(recursive: true);
      await File(
        '${outputDirectory.path}/$name.png',
      ).writeAsBytes(data!.buffer.asUint8List());
    });
  }

  Widget app(Widget home) => RepaintBoundary(
    key: captureKey,
    child: GetMaterialApp(
      translations: CustomerTranslations(),
      locale: const Locale('en'),
      theme: CustomerTheme.light().copyWith(
        textTheme: CustomerTheme.light().textTheme.apply(
          fontFamily: 'AuditArial',
        ),
        primaryTextTheme: CustomerTheme.light().primaryTextTheme.apply(
          fontFamily: 'AuditArial',
        ),
      ),
      home: home,
    ),
  );

  tearDown(Get.reset);

  testWidgets('captures primary customer destinations at Android phone size', (
    tester,
  ) async {
    await tester.binding.setSurfaceSize(const Size(390, 844));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await loadAuditFonts(tester);
    await tester.pumpWidget(
      app(
        const CustomerShellPage(
          pages: <Widget>[
            SizedBox(),
            CustomerBookingsPage(),
            CustomerOffersPage(),
            CustomerNotificationsPage(),
          ],
        ),
      ),
    );
    for (final destination in <(String, String)>[
      ('Bookings', '02-bookings'),
      ('Offers', '03-offers'),
      ('Profile', '04-notifications'),
    ]) {
      await tester.tap(find.text(destination.$1));
      await capture(tester, destination.$2);
    }
  });

  testWidgets('captures recovery, account, and exception screens', (
    tester,
  ) async {
    await tester.binding.setSurfaceSize(const Size(390, 844));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await loadAuditFonts(tester);
    final pages = <(String, Widget)>[
      ('28-benefits', const CustomerBenefitsPage()),
      ('21-forgot-password', const CustomerForgotPasswordPage()),
      ('22-otp', const CustomerOtpVerificationPage(phone: '+965 5012 4567')),
      ('23-create-password', const CustomerCreatePasswordPage()),
      ('24-change-password', const CustomerChangePasswordPage()),
      ('29-loyalty', const CustomerLoyaltyPage()),
      ('30-favourite-services', const CustomerFavoritesPage(staff: false)),
      ('31-favourite-staff', const CustomerFavoritesPage(staff: true)),
      ('32-help', const CustomerHelpPage()),
      ('33-contact', const CustomerContactPage()),
      (
        '34-terms',
        const CustomerLegalPage(
          title: 'Terms & conditions',
          body:
              'These terms explain booking, cancellation, payment, and account responsibilities.',
        ),
      ),
      (
        '35-privacy',
        const CustomerLegalPage(
          title: 'Privacy policy',
          body: 'Your privacy and account information remain protected.',
        ),
      ),
      for (final entry in CustomerErrorStateType.values.indexed)
        (
          '${36 + entry.$1}-error-${entry.$2.name}',
          CustomerErrorStatePage(type: entry.$2, onPrimaryAction: _noop),
        ),
    ];
    for (final page in pages) {
      await tester.pumpWidget(app(page.$2));
      await capture(tester, page.$1);
      expect(tester.takeException(), isNull, reason: page.$1);
    }
  });

  testWidgets('captures service, booking, and checkout journey screens', (
    tester,
  ) async {
    await tester.binding.setSurfaceSize(const Size(390, 844));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await loadAuditFonts(tester);
    final processingCompleter = Completer<void>();
    final pages = <(String, Widget)>[
      (
        '01-service-details',
        const CustomerServiceDetailsPage(service: service, catalog: catalog),
      ),
      (
        '02-select-staff',
        const CustomerStaffSelectionPage(service: service, catalog: catalog),
      ),
      (
        '03-select-date',
        const CustomerDateSelectionPage(
          service: service,
          catalog: catalog,
          staff: staff,
        ),
      ),
      (
        '04-select-time',
        CustomerTimeSelectionPage(
          service: service,
          catalog: catalog,
          staff: staff,
          date: DateTime(2026, 8, 12),
        ),
      ),
      (
        '06-booking-summary',
        CustomerBookingSummaryPage(
          service: service,
          catalog: catalog,
          staff: staff,
          date: DateTime(2026, 8, 12),
          time: '3:00 PM',
        ),
      ),
      ('07-apply-coupon', const CustomerCouponPage()),
      (
        '08-payment-method',
        const CustomerPaymentMethodPage(
          total: 12,
          currencySymbol: 'KWD',
          currencyDecimalDigits: 3,
        ),
      ),
      (
        '09-payment-processing',
        CustomerPaymentProcessingPage(
          bookingAction: () => processingCompleter.future,
        ),
      ),
      ('10-payment-success', const CustomerPaymentSuccessPage()),
      ('16-booking-details', CustomerBookingDetailsPage(booking: booking)),
      ('17-reschedule', CustomerRescheduleBookingPage(booking: booking)),
      ('18-cancel-booking', CustomerCancelBookingPage(booking: booking)),
      ('20-rate-review', CustomerBookingReviewPage(booking: booking)),
    ];
    for (final page in pages) {
      await tester.pumpWidget(app(page.$2));
      await capture(tester, page.$1);
      expect(tester.takeException(), isNull, reason: page.$1);
    }
  });
}

void _noop() {}

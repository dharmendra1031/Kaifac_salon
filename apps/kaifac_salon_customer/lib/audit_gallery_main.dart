import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';

import 'app/customer_initial_binding.dart';
import 'app/customer_theme.dart';
import 'app/customer_translations.dart';
import 'features/benefits/presentation/customer_benefits_page.dart';
import 'features/booking/domain/customer_booking_models.dart';
import 'features/booking/presentation/customer_booking_flow_pages.dart';
import 'features/booking/presentation/customer_booking_management_pages.dart';
import 'features/booking/presentation/customer_checkout_pages.dart';
import 'features/catalog/domain/customer_catalog.dart';
import 'features/catalog/presentation/customer_service_details_page.dart';
import 'features/engagement/presentation/customer_engagement_pages.dart';
import 'features/home/presentation/customer_home_page.dart';
import 'features/notifications/domain/customer_notification_models.dart';
import 'features/offers/domain/customer_offer_models.dart';
import 'features/session/presentation/customer_recovery_pages.dart';

void main() => runApp(const _AuditGalleryApp());

class _AuditGalleryApp extends StatelessWidget {
  const _AuditGalleryApp();

  @override
  Widget build(BuildContext context) => GetMaterialApp(
    debugShowCheckedModeBanner: false,
    initialBinding: CustomerInitialBinding(),
    translations: CustomerTranslations(),
    locale: const Locale('en'),
    fallbackLocale: const Locale('en'),
    theme: CustomerTheme.light(),
    home: const _AuditGallery(),
  );
}

class _AuditGallery extends StatefulWidget {
  const _AuditGallery();

  @override
  State<_AuditGallery> createState() => _AuditGalleryState();
}

class _AuditGalleryState extends State<_AuditGallery> {
  static final _pendingBooking = Completer<void>();
  static final _date = DateTime(2026, 8, 12);
  static const _service = CustomerCatalogService(
    id: 'service-1',
    nameEnglish: 'Haircut & Styling',
    nameArabic: 'قص وتصفيف الشعر',
    descriptionEnglish: 'A precision haircut and professional styling.',
    descriptionArabic: 'قص شعر دقيق وتصفيف احترافي.',
    durationMinutes: 45,
    price: 1200,
  );
  static const _catalog = CustomerCatalog(
    salonName: 'Kaifac Salon',
    currencyCode: 'INR',
    currencySymbol: '₹',
    currencyDecimalDigits: 2,
    selectedBranchId: 'branch-1',
    branches: <CustomerCatalogBranch>[
      CustomerCatalogBranch(
        id: 'branch-1',
        code: 'GGM',
        name: 'Kaifac Salon Gurugram',
      ),
    ],
    categories: <CustomerCatalogCategory>[],
  );
  static const _staff = CustomerBookingStaff(
    id: 'staff-1',
    name: 'Maya Ali',
    role: 'Senior stylist',
    serviceIds: <String>['service-1'],
  );
  static final _slot = CustomerBookingSlot(
    date: _date,
    startTime: '3:00 PM',
    endTime: '3:45 PM',
    assignments: const <CustomerBookingAssignment>[
      CustomerBookingAssignment(
        serviceId: 'service-1',
        employeeId: 'staff-1',
        employeeName: 'Maya Ali',
      ),
    ],
  );
  static final _upcomingBooking = CustomerBookingPreview(
    id: 'KFAC-24081',
    serviceName: 'Haircut & Styling',
    stylistName: 'Maya Ali',
    date: _date,
    time: '3:00 PM',
    priceLabel: '₹1,200',
    isUpcoming: true,
    slotsOverride: <CustomerBookingSlot>[_slot],
  );
  static final _pastBooking = CustomerBookingPreview(
    id: 'KFAC-23952',
    serviceName: 'Haircut & Styling',
    stylistName: 'Maya Ali',
    date: DateTime(2026, 7, 28),
    time: '2:00 PM',
    priceLabel: '₹1,200',
    isUpcoming: false,
  );

  late final List<({String name, Widget Function() build})> _screens = <
    ({String name, Widget Function() build})
  >[
    (name: '01-home', build: () => const CustomerHomePage()),
    (
      name: '02-bookings-populated',
      build:
          () => CustomerBookingsPage(
            bookingsOverride: <CustomerBookingPreview>[
              _upcomingBooking,
              _pastBooking,
            ],
          ),
    ),
    (
      name: '03-offers-populated',
      build:
          () => CustomerOffersPage(
            offersOverride: <CustomerOffer>[
              CustomerOffer(
                id: 'offer-1',
                code: 'WELCOME20',
                nameEnglish: 'Welcome offer',
                nameArabic: 'عرض الترحيب',
                descriptionEnglish: 'Save on your first salon visit.',
                discountType: 'PERCENTAGE',
                discountValue: 20,
                endsAt: DateTime(2026, 12, 31),
              ),
            ],
          ),
    ),
    (name: '04-profile', build: () => const CustomerMorePage()),
    (name: '05-benefits', build: () => const CustomerBenefitsPage()),
    (
      name: '06-loyalty',
      build: () => const CustomerLoyaltyPage(pointsOverride: 1240),
    ),
    (
      name: '07-notifications-populated',
      build:
          () => CustomerNotificationsPage(
            notificationsOverride: <CustomerNotification>[
              CustomerNotification(
                id: 'notification-1',
                type: 'REMINDER',
                title: 'Appointment reminder',
                message: 'Your appointment is tomorrow at 3:00 PM.',
                occurredAt: DateTime(2026, 8, 11, 9),
                isRead: false,
              ),
              CustomerNotification(
                id: 'notification-2',
                type: 'OFFER',
                title: 'A new offer is available',
                message: 'Use WELCOME20 on your next visit.',
                occurredAt: DateTime(2026, 8, 10, 10),
                isRead: true,
              ),
            ],
          ),
    ),
    (
      name: '08-favorite-services',
      build:
          () => const CustomerFavoritesPage(
            staff: false,
            itemsOverride: <String>['Haircut & Styling', 'Hair Spa'],
          ),
    ),
    (
      name: '09-favorite-staff',
      build:
          () => const CustomerFavoritesPage(
            staff: true,
            itemsOverride: <String>['Maya Ali', 'Aarav Sharma'],
          ),
    ),
    (
      name: '10-change-password',
      build: () => const CustomerChangePasswordPage(),
    ),
    (name: '11-help', build: () => const CustomerHelpPage()),
    (name: '12-contact', build: () => const CustomerContactPage()),
    (
      name: '13-terms',
      build:
          () => const CustomerLegalPage(
            title: 'Terms & conditions',
            body:
                'These terms explain booking, cancellation, payment, and account responsibilities.',
          ),
    ),
    (
      name: '14-privacy',
      build:
          () => const CustomerLegalPage(
            title: 'Privacy policy',
            body: 'Your privacy and account information remain protected.',
          ),
    ),
    (
      name: '15-service-details',
      build:
          () => const CustomerServiceDetailsPage(
            service: _service,
            catalog: _catalog,
          ),
    ),
    (
      name: '16-select-staff',
      build:
          () => CustomerStaffSelectionPage(
            service: _service,
            catalog: _catalog,
            staffOverride: const <CustomerBookingStaff>[_staff],
            slotsOverride: <CustomerBookingSlot>[_slot],
          ),
    ),
    (
      name: '17-select-date',
      build:
          () => CustomerDateSelectionPage(
            service: _service,
            catalog: _catalog,
            staff: _staff,
            slotsOverride: <CustomerBookingSlot>[_slot],
          ),
    ),
    (
      name: '18-select-time',
      build:
          () => CustomerTimeSelectionPage(
            service: _service,
            catalog: _catalog,
            staff: _staff,
            date: _date,
            slotsOverride: <CustomerBookingSlot>[_slot],
          ),
    ),
    (
      name: '19-booking-summary',
      build:
          () => CustomerBookingSummaryPage(
            service: _service,
            catalog: _catalog,
            staff: _staff,
            date: _date,
            time: '3:00 PM',
            bookingAction: () => _pendingBooking.future,
          ),
    ),
    (name: '20-apply-coupon', build: () => const CustomerCouponPage()),
    (
      name: '21-payment-method',
      build:
          () => CustomerPaymentMethodPage(
            total: 1200,
            currencySymbol: '₹',
            currencyDecimalDigits: 2,
            bookingAction: () => _pendingBooking.future,
          ),
    ),
    (
      name: '22-payment-processing',
      build:
          () => CustomerPaymentProcessingPage(
            bookingAction: () => _pendingBooking.future,
          ),
    ),
    (
      name: '23-payment-success',
      build: () => const CustomerPaymentSuccessPage(),
    ),
    (
      name: '24-booking-details-upcoming',
      build: () => CustomerBookingDetailsPage(booking: _upcomingBooking),
    ),
    (
      name: '25-booking-details-completed',
      build: () => CustomerBookingDetailsPage(booking: _pastBooking),
    ),
    (
      name: '26-reschedule',
      build: () => CustomerRescheduleBookingPage(booking: _upcomingBooking),
    ),
    (
      name: '27-cancel-booking',
      build: () => CustomerCancelBookingPage(booking: _upcomingBooking),
    ),
    (
      name: '28-rate-review',
      build: () => CustomerBookingReviewPage(booking: _pastBooking),
    ),
    (
      name: '29-forgot-password',
      build: () => const CustomerForgotPasswordPage(),
    ),
    (
      name: '30-otp',
      build:
          () => const CustomerOtpVerificationPage(phone: '+91 98765 43210'),
    ),
    (
      name: '31-create-password',
      build: () => const CustomerCreatePasswordPage(),
    ),
    for (final entry in CustomerErrorStateType.values.indexed)
      (
        name: '${(32 + entry.$1).toString().padLeft(2, '0')}-error-${entry.$2.name}',
        build:
            () => CustomerErrorStatePage(
              type: entry.$2,
              onPrimaryAction: () {},
            ),
      ),
  ];

  int _index = 0;
  final FocusNode _focusNode = FocusNode(debugLabel: 'audit-gallery');

  @override
  void dispose() {
    _focusNode.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => Focus(
    autofocus: true,
    focusNode: _focusNode,
    onKeyEvent: (node, event) {
      if (event is! KeyDownEvent) return KeyEventResult.ignored;
      if (event.logicalKey == LogicalKeyboardKey.arrowRight) {
        setState(() => _index = (_index + 1) % _screens.length);
        return KeyEventResult.handled;
      }
      if (event.logicalKey == LogicalKeyboardKey.arrowLeft) {
        setState(
          () => _index = (_index - 1 + _screens.length) % _screens.length,
        );
        return KeyEventResult.handled;
      }
      return KeyEventResult.ignored;
    },
    child: KeyedSubtree(
      key: ValueKey<int>(_index),
      child: _screens[_index].build(),
    ),
  );
}

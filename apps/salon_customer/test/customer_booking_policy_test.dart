import 'package:flutter_test/flutter_test.dart';
import 'package:get/get.dart';
import 'package:salon_customer/features/booking/domain/customer_booking_models.dart';
import 'package:salon_customer/features/booking/presentation/customer_checkout_pages.dart';

void main() {
  test('booking policy parses backend-controlled flow options', () {
    final policy = CustomerBookingPolicy.fromJson(<String, dynamic>{
      'onlineBookingEnabled': false,
      'staffSelectionMode': 'required',
      'allowAnyEmployee': false,
      'paymentMode': 'both',
      'depositType': 'percentage',
      'depositValue': 25,
      'confirmationMode': 'approval_required',
      'minimumNoticeMinutes': 120,
      'maximumAdvanceDays': 30,
      'cancellationNoticeMinutes': 240,
      'rescheduleNoticeMinutes': 180,
      'couponsEnabled': false,
      'loyaltyEnabled': false,
    });

    expect(policy.onlineBookingEnabled, isFalse);
    expect(policy.requiresStaff, isTrue);
    expect(policy.allowAnyEmployee, isFalse);
    expect(policy.allowsAnyStaffChoice, isFalse);
    expect(policy.allowsPayAtSalon, isTrue);
    expect(policy.allowsOnlinePayment, isTrue);
    expect(policy.depositType, 'PERCENTAGE');
    expect(policy.depositValue, 25);
    expect(policy.requiresDeposit, isTrue);
    expect(policy.confirmationMode, 'APPROVAL_REQUIRED');
    expect(policy.minimumNoticeMinutes, 120);
    expect(policy.maximumAdvanceDays, 30);
    expect(policy.cancellationNoticeMinutes, 240);
    expect(policy.rescheduleNoticeMinutes, 180);
    expect(policy.couponsEnabled, isFalse);
    expect(policy.loyaltyEnabled, isFalse);
  });

  test('booking policy keeps backward-compatible defaults', () {
    final policy = CustomerBookingPolicy.fromJson(null);

    expect(policy.onlineBookingEnabled, isTrue);
    expect(policy.staffSelectionMode, 'OPTIONAL');
    expect(policy.allowAnyEmployee, isTrue);
    expect(policy.paymentMode, 'PAY_AT_SALON');
    expect(policy.maximumAdvanceDays, 90);
    expect(policy.allowsAnyStaffChoice, isTrue);
  });

  test('required or hidden staff modes never expose the any-staff choice', () {
    expect(
      const CustomerBookingPolicy(
        staffSelectionMode: 'REQUIRED',
      ).allowsAnyStaffChoice,
      isFalse,
    );
    expect(
      const CustomerBookingPolicy(
        staffSelectionMode: 'HIDDEN',
      ).allowsAnyStaffChoice,
      isFalse,
    );
  });

  testWidgets('debug checkout offers an explicitly labelled test payment', (
    tester,
  ) async {
    await tester.pumpWidget(
      const GetMaterialApp(
        home: CustomerPaymentMethodPage(
          total: 800,
          currencySymbol: '₹',
          currencyDecimalDigits: 2,
          policy: CustomerBookingPolicy(paymentMode: 'BOTH'),
        ),
      ),
    );

    expect(find.text('Test online payment'), findsOneWidget);
    expect(find.textContaining('No real charge'), findsOneWidget);
    expect(find.text('pay_at_salon'), findsOneWidget);
  });
}

import 'package:flutter_test/flutter_test.dart';
import 'package:salon_customer/features/catalog/domain/customer_catalog.dart';
import 'package:salon_customer/features/profile/domain/customer_profile.dart';

void main() {
  test('parses branch-specific customer catalog', () {
    final catalog = CustomerCatalog.fromJson(<String, dynamic>{
      'salonName': 'SALON',
      'currencyCode': 'AED',
      'currencySymbol': 'AED',
      'currencyDecimalDigits': 2,
      'timeZoneId': 'Asia/Dubai',
      'dateFormat': 'dd/MM/yyyy',
      'timeFormat': 'HH:mm',
      'weekStartDay': 6,
      'isTaxEnabled': true,
      'pricesIncludeTax': true,
      'selectedBranchId': 'branch-1',
      'branches': <Map<String, dynamic>>[
        <String, dynamic>{'id': 'branch-1', 'code': 'MAIN', 'name': 'Main'},
      ],
      'categories': <Map<String, dynamic>>[
        <String, dynamic>{
          'id': 'category-1',
          'nameEnglish': 'Hair',
          'nameArabic': 'الشعر',
          'services': <Map<String, dynamic>>[
            <String, dynamic>{
              'id': 'service-1',
              'nameEnglish': 'Haircut',
              'nameArabic': 'قص الشعر',
              'durationMinutes': 45,
              'price': 125.5,
              'averageRating': 4.75,
              'reviewCount': 18,
              'isBookable': true,
            },
          ],
        },
      ],
    });

    expect(catalog.selectedBranchId, 'branch-1');
    expect(catalog.timeZoneId, 'Asia/Dubai');
    expect(catalog.weekStartDay, 6);
    expect(catalog.isTaxEnabled, isTrue);
    expect(catalog.pricesIncludeTax, isTrue);
    expect(catalog.hasRequiredAppSettings, isTrue);
    expect(catalog.branches.single.name, 'Main');
    expect(catalog.categories.single.services.single.price, 125.5);
    expect(catalog.categories.single.services.single.durationMinutes, 45);
    expect(catalog.categories.single.services.single.averageRating, 4.75);
    expect(catalog.categories.single.services.single.reviewCount, 18);
    expect(catalog.categories.single.services.single.isBookable, isTrue);
  });

  test('parses customer profile and serializes editable draft', () {
    final profile = CustomerProfile.fromJson(<String, dynamic>{
      'id': 'customer-1',
      'code': 'CUS-001',
      'fullName': 'Customer One',
      'mobile': '919876543210',
      'email': 'customer@example.com',
      'dateOfBirth': '1990-04-03',
      'versionNumber': 4,
    });
    final payload = CustomerProfileDraft.fromProfile(profile).toJson();

    expect(profile.dateOfBirth, DateTime(1990, 4, 3));
    expect(payload['email'], 'customer@example.com');
    expect(payload['dateOfBirth'], '1990-04-03');
    expect(payload['versionNumber'], 4);
  });
}

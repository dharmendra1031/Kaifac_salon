import 'package:flutter_test/flutter_test.dart';
import 'package:salon_owner/features/session/domain/owner_session.dart';

void main() {
  Map<String, dynamic> ownerJson() => <String, dynamic>{
    'userId': 15,
    'salonId': 3,
    'defaultBranchId': 105,
    'currentBranchId': 109,
    'fullName': 'Owner',
    'userType': 'OWNER',
    'email': 'owner@example.com',
    'roles': <String>['OWNER'],
    'permissions': <String>['services.view'],
    'branches': <Map<String, dynamic>>[
      <String, dynamic>{
        'branchId': 105,
        'code': 'A',
        'name': 'Branch A',
        'timeZoneId': 'Asia/Kuwait',
        'isDefault': true,
      },
      <String, dynamic>{
        'branchId': 109,
        'code': 'B',
        'name': 'Branch B',
        'timeZoneId': 'Asia/Kuwait',
        'isDefault': false,
      },
    ],
  };

  test('owner session accepts numeric IDs and current branch', () {
    final owner = OwnerUser.fromJson(ownerJson());
    expect(owner.userId, 15);
    expect(owner.salonId, 3);
    expect(owner.defaultBranchId, 105);
    expect(owner.currentBranchId, 109);
    expect(owner.branches.map((branch) => branch.branchId), <int>[105, 109]);
  });

  test('owner session rejects UUID and string identifiers', () {
    for (final invalid in <dynamic>[
      '93aae367-d4cf-449b-a1aa-3b3eb7005a8a',
      '109',
      0,
      -1,
    ]) {
      final json = ownerJson()..['currentBranchId'] = invalid;
      expect(() => OwnerUser.fromJson(json), throwsFormatException);
    }
  });

  test('owner session rejects an invalid branch assignment', () {
    final json = ownerJson();
    json['branches'] = <Map<String, dynamic>>[
      <String, dynamic>{
        'branchId': '105',
        'code': 'A',
        'name': 'Branch A',
        'timeZoneId': 'Asia/Kuwait',
        'isDefault': true,
      },
    ];
    expect(() => OwnerUser.fromJson(json), throwsFormatException);
  });
}

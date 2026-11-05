import 'package:flutter_test/flutter_test.dart';
import 'package:salon_owner/features/session/domain/owner_session.dart';

void main() {
  test('parses numeric identifiers from the backend login response', () {
    final user = OwnerUser.fromJson(<String, dynamic>{
      'userId': 12,
      'salonId': 3,
      'defaultBranchId': 7,
      'currentBranchId': 7,
      'fullName': 'Owner',
      'userType': 'OWNER',
      'roles': <String>['OWNER'],
      'permissions': <String>[],
      'branches': <Map<String, dynamic>>[
        <String, dynamic>{
          'branchId': 7,
          'code': 'MAIN',
          'name': 'Main branch',
          'timeZoneId': 'Asia/Kolkata',
          'isDefault': true,
        },
      ],
    });

    expect(user.salonId, '3');
    expect(user.currentBranchId, '7');
    expect(user.branches.single.branchId, '7');
  });

  test('rejects invalid branch identifiers', () {
    expect(
      () => OwnerUser.requiredIdentifier(0, 'branchId'),
      throwsFormatException,
    );
  });
}

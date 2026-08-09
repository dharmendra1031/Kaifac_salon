class OwnerBranch {
  const OwnerBranch({
    required this.branchId,
    required this.code,
    required this.name,
    required this.timeZoneId,
    required this.isDefault,
  });

  final String branchId;
  final String code;
  final String name;
  final String timeZoneId;
  final bool isDefault;

  factory OwnerBranch.fromJson(Map<String, dynamic> json) => OwnerBranch(
    branchId: OwnerUser.requiredIdentifier(json['branchId'], 'branchId'),
    code: OwnerUser.requiredText(json['code'], 'branch code'),
    name: OwnerUser.requiredText(json['name'], 'branch name'),
    timeZoneId: OwnerUser.requiredText(json['timeZoneId'], 'branch timeZoneId'),
    isDefault: json['isDefault'] == true,
  );
}

class OwnerUser {
  const OwnerUser({
    required this.userId,
    required this.salonId,
    required this.defaultBranchId,
    required this.currentBranchId,
    required this.fullName,
    required this.userType,
    required this.roles,
    required this.permissions,
    required this.branches,
    this.email,
    this.phone,
  });

  final String userId;
  final String salonId;
  final String defaultBranchId;
  final String currentBranchId;
  final String fullName;
  final String userType;
  final String? email;
  final String? phone;
  final List<String> roles;
  final List<String> permissions;
  final List<OwnerBranch> branches;

  factory OwnerUser.fromJson(Map<String, dynamic> json) {
    final userId = _requiredIdentifier(json['userId'], 'userId');
    final salonId = _requiredIdentifier(json['salonId'], 'salonId');
    final defaultBranchId = _requiredIdentifier(
      json['defaultBranchId'],
      'defaultBranchId',
    );
    final currentBranchId = _requiredIdentifier(
      json['currentBranchId'],
      'currentBranchId',
    );
    final fullName = _requiredText(json['fullName'], 'fullName');
    final userType = _requiredText(json['userType'], 'userType');

    return OwnerUser(
      userId: userId,
      salonId: salonId,
      defaultBranchId: defaultBranchId,
      currentBranchId: currentBranchId,
      fullName: fullName,
      userType: userType,
      email: _optionalText(json['email']),
      phone: _optionalText(json['phone']),
      roles: _stringList(json['roles'], 'roles'),
      permissions: _stringList(json['permissions'], 'permissions'),
      branches: _branchList(json['branches']),
    );
  }

  static final RegExp _identifierPattern = RegExp(
    r'^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[1-5][0-9a-fA-F]{3}-[89abAB][0-9a-fA-F]{3}-[0-9a-fA-F]{12}$',
  );

  static String _requiredIdentifier(dynamic value, String field) {
    final normalized = value is String ? value.trim() : '';
    if (!_identifierPattern.hasMatch(normalized)) {
      throw FormatException('The owner session field $field is invalid.');
    }
    return normalized;
  }

  static String _requiredText(dynamic value, String field) {
    final normalized = value is String ? value.trim() : '';
    if (normalized.isEmpty) {
      throw FormatException('The owner session field $field is required.');
    }
    return normalized;
  }

  static String? _optionalText(dynamic value) {
    final normalized = value is String ? value.trim() : '';
    return normalized.isEmpty ? null : normalized;
  }

  static List<String> _stringList(dynamic value, String field) {
    if (value is! List) {
      throw FormatException('The owner session field $field must be a list.');
    }

    final result = <String>[];
    for (final item in value) {
      if (item is! String || item.trim().isEmpty) {
        throw FormatException(
          'The owner session field $field contains an invalid value.',
        );
      }
      result.add(item.trim());
    }
    return List<String>.unmodifiable(result);
  }

  static List<OwnerBranch> _branchList(dynamic value) {
    if (value is! List || value.isEmpty) {
      throw const FormatException(
        'The owner session must contain accessible branches.',
      );
    }
    return List<OwnerBranch>.unmodifiable(
      value.map((item) {
        if (item is! Map<String, dynamic>) {
          throw const FormatException(
            'The owner session contains an invalid branch.',
          );
        }
        return OwnerBranch.fromJson(item);
      }),
    );
  }

  static String requiredIdentifier(dynamic value, String field) =>
      _requiredIdentifier(value, field);
  static String requiredText(dynamic value, String field) =>
      _requiredText(value, field);
}

class OwnerSession {
  const OwnerSession({
    required this.accessToken,
    required this.expiresAtUtc,
    required this.user,
  });

  final String accessToken;
  final DateTime expiresAtUtc;
  final OwnerUser user;
}

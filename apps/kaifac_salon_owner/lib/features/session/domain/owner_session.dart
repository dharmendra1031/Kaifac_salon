class OwnerUser {
  const OwnerUser({
    required this.userId,
    required this.salonId,
    required this.defaultBranchId,
    required this.fullName,
    required this.userType,
    required this.roles,
    required this.permissions,
    this.email,
    this.phone,
  });

  final String userId;
  final String salonId;
  final String defaultBranchId;
  final String fullName;
  final String userType;
  final String? email;
  final String? phone;
  final List<String> roles;
  final List<String> permissions;

  factory OwnerUser.fromJson(Map<String, dynamic> json) {
    final userId = _requiredIdentifier(json['userId'], 'userId');
    final salonId = _requiredIdentifier(json['salonId'], 'salonId');
    final defaultBranchId = _requiredIdentifier(
      json['defaultBranchId'],
      'defaultBranchId',
    );
    final fullName = _requiredText(json['fullName'], 'fullName');
    final userType = _requiredText(json['userType'], 'userType');

    return OwnerUser(
      userId: userId,
      salonId: salonId,
      defaultBranchId: defaultBranchId,
      fullName: fullName,
      userType: userType,
      email: _optionalText(json['email']),
      phone: _optionalText(json['phone']),
      roles: _stringList(json['roles'], 'roles'),
      permissions: _stringList(json['permissions'], 'permissions'),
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
        throw FormatException('The owner session field $field contains an invalid value.');
      }
      result.add(item.trim());
    }
    return List<String>.unmodifiable(result);
  }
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

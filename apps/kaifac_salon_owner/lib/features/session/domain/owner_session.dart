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

  factory OwnerUser.fromJson(Map<String, dynamic> json) => OwnerUser(
    userId: json['userId'].toString(),
    salonId: json['salonId'].toString(),
    defaultBranchId: json['defaultBranchId'].toString(),
    fullName: json['fullName']?.toString() ?? '',
    userType: json['userType']?.toString() ?? '',
    email: json['email']?.toString(),
    phone: json['phone']?.toString(),
    roles: _stringList(json['roles']),
    permissions: _stringList(json['permissions']),
  );

  static List<String> _stringList(dynamic value) => value is List
      ? value.map((item) => item.toString()).toList(growable: false)
      : const <String>[];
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

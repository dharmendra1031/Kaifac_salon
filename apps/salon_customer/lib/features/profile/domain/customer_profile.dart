class CustomerProfile {
  const CustomerProfile({
    required this.id,
    required this.code,
    required this.fullName,
    required this.mobile,
    required this.versionNumber,
    this.photoUrl,
    this.email,
    this.gender,
    this.dateOfBirth,
    this.preferredLanguageCode,
    this.addressLine1,
    this.addressLine2,
    this.locality,
    this.administrativeArea,
    this.postalCode,
  });

  final String id;
  final String code;
  final String fullName;
  final String? photoUrl;
  final String mobile;
  final String? email;
  final String? gender;
  final DateTime? dateOfBirth;
  final String? preferredLanguageCode;
  final String? addressLine1;
  final String? addressLine2;
  final String? locality;
  final String? administrativeArea;
  final String? postalCode;
  final int versionNumber;

  factory CustomerProfile.fromJson(Map<String, dynamic> json) =>
      CustomerProfile(
        id: json['id']?.toString() ?? '',
        code: json['code']?.toString() ?? '',
        fullName: json['fullName']?.toString() ?? '',
        photoUrl: json['photoUrl']?.toString(),
        mobile: json['mobile']?.toString() ?? '',
        email: json['email']?.toString(),
        gender: json['gender']?.toString(),
        dateOfBirth: DateTime.tryParse(json['dateOfBirth']?.toString() ?? ''),
        preferredLanguageCode: json['preferredLanguageCode']?.toString(),
        addressLine1: json['addressLine1']?.toString(),
        addressLine2: json['addressLine2']?.toString(),
        locality: json['locality']?.toString(),
        administrativeArea: json['administrativeArea']?.toString(),
        postalCode: json['postalCode']?.toString(),
        versionNumber: (json['versionNumber'] as num?)?.toInt() ?? 0,
      );
}

class CustomerProfileDraft {
  const CustomerProfileDraft({
    required this.fullName,
    required this.email,
    required this.gender,
    required this.dateOfBirth,
    required this.preferredLanguageCode,
    required this.addressLine1,
    required this.addressLine2,
    required this.locality,
    required this.administrativeArea,
    required this.postalCode,
    required this.versionNumber,
  });

  final String fullName;
  final String email;
  final String gender;
  final DateTime? dateOfBirth;
  final String preferredLanguageCode;
  final String addressLine1;
  final String addressLine2;
  final String locality;
  final String administrativeArea;
  final String postalCode;
  final int versionNumber;

  factory CustomerProfileDraft.fromProfile(CustomerProfile profile) =>
      CustomerProfileDraft(
        fullName: profile.fullName,
        email: profile.email ?? '',
        gender: profile.gender ?? '',
        dateOfBirth: profile.dateOfBirth,
        preferredLanguageCode: profile.preferredLanguageCode ?? '',
        addressLine1: profile.addressLine1 ?? '',
        addressLine2: profile.addressLine2 ?? '',
        locality: profile.locality ?? '',
        administrativeArea: profile.administrativeArea ?? '',
        postalCode: profile.postalCode ?? '',
        versionNumber: profile.versionNumber,
      );

  Map<String, dynamic> toJson() => <String, dynamic>{
    'fullName': fullName.trim(),
    'email': _optional(email),
    'gender': _optional(gender)?.toUpperCase(),
    'dateOfBirth': dateOfBirth == null ? null : _date(dateOfBirth!),
    'preferredLanguageCode': _optional(preferredLanguageCode),
    'addressLine1': _optional(addressLine1),
    'addressLine2': _optional(addressLine2),
    'locality': _optional(locality),
    'administrativeArea': _optional(administrativeArea),
    'postalCode': _optional(postalCode),
    'versionNumber': versionNumber,
  };

  static String? _optional(String value) =>
      value.trim().isEmpty ? null : value.trim();
  static String _date(DateTime value) =>
      '${value.year.toString().padLeft(4, '0')}-'
      '${value.month.toString().padLeft(2, '0')}-'
      '${value.day.toString().padLeft(2, '0')}';
}

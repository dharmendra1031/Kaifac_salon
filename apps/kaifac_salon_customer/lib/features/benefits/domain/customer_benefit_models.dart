class CustomerMembershipBenefit {
  const CustomerMembershipBenefit({
    required this.nameEnglish,
    required this.nameArabic,
    required this.discountPercentage,
    required this.expiryDate,
  });

  final String nameEnglish;
  final String nameArabic;
  final double discountPercentage;
  final DateTime expiryDate;

  factory CustomerMembershipBenefit.fromJson(Map<String, dynamic> json) =>
      CustomerMembershipBenefit(
        nameEnglish: json['planNameEnglish']?.toString() ?? '',
        nameArabic: json['planNameArabic']?.toString() ?? '',
        discountPercentage:
            (json['discountPercentage'] as num?)?.toDouble() ?? 0,
        expiryDate:
            DateTime.tryParse(json['expiryDate']?.toString() ?? '') ??
            DateTime.fromMillisecondsSinceEpoch(0),
      );
}

class CustomerPackageBenefit {
  const CustomerPackageBenefit({
    required this.nameEnglish,
    required this.nameArabic,
    required this.expiryDate,
    required this.remainingQuantity,
  });

  final String nameEnglish;
  final String nameArabic;
  final DateTime expiryDate;
  final double remainingQuantity;

  factory CustomerPackageBenefit.fromJson(Map<String, dynamic> json) {
    final balances = json['balances'];
    final remaining =
        balances is List
            ? balances.whereType<Map<String, dynamic>>().fold<double>(
              0,
              (sum, item) =>
                  sum + ((item['remainingQuantity'] as num?)?.toDouble() ?? 0),
            )
            : 0.0;
    return CustomerPackageBenefit(
      nameEnglish: json['packageNameEnglish']?.toString() ?? '',
      nameArabic: json['packageNameArabic']?.toString() ?? '',
      expiryDate:
          DateTime.tryParse(json['expiryDate']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0),
      remainingQuantity: remaining,
    );
  }
}

class CustomerBenefits {
  const CustomerBenefits({
    required this.activeMembershipCount,
    required this.activePackageCount,
    required this.activePackages,
    this.currentMembership,
  });

  final int activeMembershipCount;
  final int activePackageCount;
  final CustomerMembershipBenefit? currentMembership;
  final List<CustomerPackageBenefit> activePackages;

  factory CustomerBenefits.fromJson(Map<String, dynamic> json) =>
      CustomerBenefits(
        activeMembershipCount:
            (json['activeMembershipCount'] as num?)?.toInt() ?? 0,
        activePackageCount: (json['activePackageCount'] as num?)?.toInt() ?? 0,
        currentMembership:
            json['currentMembership'] is Map<String, dynamic>
                ? CustomerMembershipBenefit.fromJson(
                  json['currentMembership'] as Map<String, dynamic>,
                )
                : null,
        activePackages:
            json['activePackages'] is List
                ? (json['activePackages'] as List)
                    .whereType<Map<String, dynamic>>()
                    .map(CustomerPackageBenefit.fromJson)
                    .toList(growable: false)
                : const <CustomerPackageBenefit>[],
      );
}

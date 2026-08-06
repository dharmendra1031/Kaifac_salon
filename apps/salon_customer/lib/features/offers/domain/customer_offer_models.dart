class CustomerOffer {
  const CustomerOffer({
    required this.id,
    required this.code,
    required this.nameEnglish,
    required this.nameArabic,
    required this.discountType,
    required this.discountValue,
    required this.endsAt,
    this.descriptionEnglish,
    this.descriptionArabic,
  });

  final String id;
  final String code;
  final String nameEnglish;
  final String nameArabic;
  final String? descriptionEnglish;
  final String? descriptionArabic;
  final String discountType;
  final double discountValue;
  final DateTime endsAt;

  factory CustomerOffer.fromJson(Map<String, dynamic> json) => CustomerOffer(
    id: json['id']?.toString() ?? '',
    code: json['code']?.toString() ?? '',
    nameEnglish: json['nameEnglish']?.toString() ?? '',
    nameArabic: json['nameArabic']?.toString() ?? '',
    descriptionEnglish: json['descriptionEnglish']?.toString(),
    descriptionArabic: json['descriptionArabic']?.toString(),
    discountType: json['discountType']?.toString() ?? '',
    discountValue: (json['discountValue'] as num?)?.toDouble() ?? 0,
    endsAt:
        DateTime.tryParse(json['endsAtUtc']?.toString() ?? '') ??
        DateTime.fromMillisecondsSinceEpoch(0),
  );
}

class CustomerCouponValidation {
  const CustomerCouponValidation({
    required this.isValid,
    required this.code,
    required this.eligibleSubtotal,
    required this.discountAmount,
    required this.totalAfterDiscount,
    this.message,
  });

  final bool isValid;
  final String code;
  final String? message;
  final double eligibleSubtotal;
  final double discountAmount;
  final double totalAfterDiscount;

  factory CustomerCouponValidation.fromJson(Map<String, dynamic> json) =>
      CustomerCouponValidation(
        isValid: json['isValid'] == true,
        code: json['code']?.toString() ?? '',
        message: json['message']?.toString(),
        eligibleSubtotal: (json['eligibleSubtotal'] as num?)?.toDouble() ?? 0,
        discountAmount: (json['discountAmount'] as num?)?.toDouble() ?? 0,
        totalAfterDiscount:
            (json['totalAfterDiscount'] as num?)?.toDouble() ?? 0,
      );
}

class CustomerFavourite {
  const CustomerFavourite({
    required this.id,
    required this.targetType,
    required this.targetId,
    required this.nameEnglish,
    required this.nameArabic,
  });

  final String id;
  final String targetType;
  final String targetId;
  final String nameEnglish;
  final String nameArabic;

  factory CustomerFavourite.fromJson(Map<String, dynamic> json) =>
      CustomerFavourite(
        id: json['id']?.toString() ?? '',
        targetType: json['targetType']?.toString() ?? '',
        targetId: json['targetId']?.toString() ?? '',
        nameEnglish: json['nameEnglish']?.toString() ?? '',
        nameArabic: json['nameArabic']?.toString() ?? '',
      );
}

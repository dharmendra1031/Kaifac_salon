class CustomerCatalogBranch {
  const CustomerCatalogBranch({
    required this.id,
    required this.code,
    required this.name,
    this.coverImageUrl,
  });

  final String id;
  final String code;
  final String name;
  final String? coverImageUrl;

  factory CustomerCatalogBranch.fromJson(Map<String, dynamic> json) =>
      CustomerCatalogBranch(
        id: json['id']?.toString() ?? '',
        code: json['code']?.toString() ?? '',
        name: json['name']?.toString() ?? '',
        coverImageUrl: json['coverImageUrl']?.toString(),
      );
}

class CustomerCatalogService {
  const CustomerCatalogService({
    required this.id,
    required this.nameEnglish,
    required this.nameArabic,
    required this.durationMinutes,
    required this.price,
    this.descriptionEnglish,
    this.descriptionArabic,
    this.imageUrl,
    this.averageRating,
    this.reviewCount = 0,
    this.isBookable = true,
  });

  final String id;
  final String nameEnglish;
  final String nameArabic;
  final String? descriptionEnglish;
  final String? descriptionArabic;
  final String? imageUrl;
  final double? averageRating;
  final int reviewCount;
  final bool isBookable;
  final int durationMinutes;
  final double price;

  factory CustomerCatalogService.fromJson(Map<String, dynamic> json) =>
      CustomerCatalogService(
        id: json['id']?.toString() ?? '',
        nameEnglish: json['nameEnglish']?.toString() ?? '',
        nameArabic: json['nameArabic']?.toString() ?? '',
        descriptionEnglish: json['descriptionEnglish']?.toString(),
        descriptionArabic: json['descriptionArabic']?.toString(),
        imageUrl: json['imageUrl']?.toString(),
        averageRating: (json['averageRating'] as num?)?.toDouble(),
        reviewCount: (json['reviewCount'] as num?)?.toInt() ?? 0,
        isBookable: json['isBookable'] != false,
        durationMinutes: (json['durationMinutes'] as num?)?.toInt() ?? 0,
        price: (json['price'] as num?)?.toDouble() ?? 0,
      );
}

class CustomerCatalogCategory {
  const CustomerCatalogCategory({
    required this.id,
    required this.nameEnglish,
    required this.nameArabic,
    required this.services,
  });

  final String id;
  final String nameEnglish;
  final String nameArabic;
  final List<CustomerCatalogService> services;

  factory CustomerCatalogCategory.fromJson(Map<String, dynamic> json) =>
      CustomerCatalogCategory(
        id: json['id']?.toString() ?? '',
        nameEnglish: json['nameEnglish']?.toString() ?? '',
        nameArabic: json['nameArabic']?.toString() ?? '',
        services: _maps(
          json['services'],
        ).map(CustomerCatalogService.fromJson).toList(growable: false),
      );
}

class CustomerCatalog {
  const CustomerCatalog({
    required this.salonName,
    required this.currencyCode,
    required this.currencySymbol,
    required this.currencyDecimalDigits,
    this.timeZoneId = '',
    this.dateFormat = '',
    this.timeFormat = '',
    this.weekStartDay = 1,
    this.isTaxEnabled = false,
    this.pricesIncludeTax = false,
    required this.selectedBranchId,
    required this.branches,
    required this.categories,
    this.logoUrl,
  });

  final String salonName;
  final String? logoUrl;
  final String currencyCode;
  final String currencySymbol;
  final int currencyDecimalDigits;
  final String timeZoneId;
  final String dateFormat;
  final String timeFormat;
  final int weekStartDay;
  final bool isTaxEnabled;
  final bool pricesIncludeTax;
  final String selectedBranchId;
  final List<CustomerCatalogBranch> branches;
  final List<CustomerCatalogCategory> categories;

  bool get hasRequiredAppSettings =>
      salonName.trim().isNotEmpty &&
      currencyCode.trim().isNotEmpty &&
      currencySymbol.trim().isNotEmpty &&
      timeZoneId.trim().isNotEmpty &&
      dateFormat.trim().isNotEmpty &&
      timeFormat.trim().isNotEmpty &&
      selectedBranchId.trim().isNotEmpty;

  factory CustomerCatalog.fromJson(Map<String, dynamic> json) =>
      CustomerCatalog(
        salonName: json['salonName']?.toString() ?? '',
        logoUrl: json['logoUrl']?.toString(),
        currencyCode: json['currencyCode']?.toString() ?? '',
        currencySymbol: json['currencySymbol']?.toString() ?? '',
        currencyDecimalDigits:
            (json['currencyDecimalDigits'] as num?)?.toInt() ?? 2,
        timeZoneId: json['timeZoneId']?.toString() ?? '',
        dateFormat: json['dateFormat']?.toString() ?? '',
        timeFormat: json['timeFormat']?.toString() ?? '',
        weekStartDay: (json['weekStartDay'] as num?)?.toInt() ?? 1,
        isTaxEnabled: json['isTaxEnabled'] == true,
        pricesIncludeTax: json['pricesIncludeTax'] == true,
        selectedBranchId: json['selectedBranchId']?.toString() ?? '',
        branches: _maps(
          json['branches'],
        ).map(CustomerCatalogBranch.fromJson).toList(growable: false),
        categories: _maps(
          json['categories'],
        ).map(CustomerCatalogCategory.fromJson).toList(growable: false),
      );
}

Iterable<Map<String, dynamic>> _maps(dynamic value) =>
    value is List ? value.whereType<Map<String, dynamic>>() : const [];

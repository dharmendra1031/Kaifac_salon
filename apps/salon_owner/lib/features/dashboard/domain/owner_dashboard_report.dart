class DashboardValue {
  const DashboardValue({
    required this.code,
    required this.value,
    required this.count,
  });
  final String code;
  final double value;
  final int count;

  factory DashboardValue.fromJson(Map<String, dynamic> json) => DashboardValue(
    code: json['code']?.toString() ?? '',
    value: (json['value'] as num?)?.toDouble() ?? 0,
    count: (json['count'] as num?)?.toInt() ?? 0,
  );
}

class DashboardReport {
  const DashboardReport({
    required this.branchName,
    required this.from,
    required this.to,
    required this.currencyCode,
    required this.currencyDecimalDigits,
    required this.grossSales,
    required this.discounts,
    required this.tax,
    required this.refunds,
    required this.netSales,
    required this.invoiceCount,
    required this.appointmentCount,
    required this.lowStockProductCount,
    required this.appointmentStatuses,
    required this.paymentMethods,
    required this.topServices,
    required this.topEmployees,
  });

  final String branchName;
  final DateTime from;
  final DateTime to;
  final String currencyCode;
  final int currencyDecimalDigits;
  final double grossSales;
  final double discounts;
  final double tax;
  final double refunds;
  final double netSales;
  final int invoiceCount;
  final int appointmentCount;
  final int lowStockProductCount;
  final List<DashboardValue> appointmentStatuses;
  final List<DashboardValue> paymentMethods;
  final List<DashboardValue> topServices;
  final List<DashboardValue> topEmployees;

  factory DashboardReport.fromJson(Map<String, dynamic> json) =>
      DashboardReport(
        branchName: json['branchName']?.toString() ?? '',
        from: DateTime.parse(json['from'].toString()),
        to: DateTime.parse(json['to'].toString()),
        currencyCode: json['currencyCode']?.toString() ?? '',
        currencyDecimalDigits:
            (json['currencyDecimalDigits'] as num?)?.toInt() ?? 2,
        grossSales: _number(json['grossSales']),
        discounts: _number(json['discounts']),
        tax: _number(json['tax']),
        refunds: _number(json['refunds']),
        netSales: _number(json['netSales']),
        invoiceCount: _integer(json['invoiceCount']),
        appointmentCount: _integer(json['appointmentCount']),
        lowStockProductCount: _integer(json['lowStockProductCount']),
        appointmentStatuses: _values(json['appointmentStatuses']),
        paymentMethods: _values(json['paymentMethods']),
        topServices: _values(json['topServices']),
        topEmployees: _values(json['topEmployees']),
      );

  static double _number(dynamic value) => (value as num?)?.toDouble() ?? 0;
  static int _integer(dynamic value) => (value as num?)?.toInt() ?? 0;
  static List<DashboardValue> _values(dynamic value) =>
      value is List
          ? List<DashboardValue>.unmodifiable(
            value.whereType<Map<String, dynamic>>().map(
              DashboardValue.fromJson,
            ),
          )
          : const <DashboardValue>[];
}

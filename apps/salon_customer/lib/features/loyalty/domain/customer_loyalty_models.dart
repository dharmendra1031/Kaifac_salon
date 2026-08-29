class CustomerLoyaltySummary {
  const CustomerLoyaltySummary({
    required this.currentPoints,
    required this.lifetimeEarnedPoints,
    required this.lifetimeRedeemedPoints,
  });

  final int currentPoints;
  final int lifetimeEarnedPoints;
  final int lifetimeRedeemedPoints;

  factory CustomerLoyaltySummary.fromJson(Map<String, dynamic> json) =>
      CustomerLoyaltySummary(
        currentPoints: (json['currentPoints'] as num?)?.toInt() ?? 0,
        lifetimeEarnedPoints:
            (json['lifetimeEarnedPoints'] as num?)?.toInt() ?? 0,
        lifetimeRedeemedPoints:
            (json['lifetimeRedeemedPoints'] as num?)?.toInt() ?? 0,
      );
}

class CustomerLoyaltyTransaction {
  const CustomerLoyaltyTransaction({
    required this.id,
    required this.type,
    required this.pointsDelta,
    required this.reason,
    required this.occurredAt,
  });

  final String id;
  final String type;
  final int pointsDelta;
  final String reason;
  final DateTime occurredAt;

  factory CustomerLoyaltyTransaction.fromJson(Map<String, dynamic> json) =>
      CustomerLoyaltyTransaction(
        id: json['id']?.toString() ?? '',
        type: json['transactionType']?.toString() ?? '',
        pointsDelta: (json['pointsDelta'] as num?)?.toInt() ?? 0,
        reason: json['reason']?.toString() ?? '',
        occurredAt:
            DateTime.tryParse(json['occurredAtUtc']?.toString() ?? '') ??
            DateTime.fromMillisecondsSinceEpoch(0),
      );
}

class CustomerNotification {
  const CustomerNotification({
    required this.id,
    required this.type,
    required this.title,
    required this.message,
    required this.occurredAt,
    required this.isRead,
  });

  final String id;
  final String type;
  final String title;
  final String message;
  final DateTime occurredAt;
  final bool isRead;

  factory CustomerNotification.fromJson(Map<String, dynamic> json) =>
      CustomerNotification(
        id: json['id']?.toString() ?? '',
        type: json['type']?.toString() ?? '',
        title: json['title']?.toString() ?? '',
        message: json['message']?.toString() ?? '',
        occurredAt:
            DateTime.tryParse(json['occurredAtUtc']?.toString() ?? '') ??
            DateTime.fromMillisecondsSinceEpoch(0),
        isRead: json['readAtUtc'] != null,
      );
}

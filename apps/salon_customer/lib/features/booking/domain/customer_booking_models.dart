class CustomerBookingStaff {
  const CustomerBookingStaff({
    required this.id,
    required this.name,
    required this.role,
    this.serviceIds = const <String>[],
  });

  final String id;
  final String name;
  final String role;
  final List<String> serviceIds;

  factory CustomerBookingStaff.fromJson(Map<String, dynamic> json) =>
      CustomerBookingStaff(
        id: json['id']?.toString() ?? '',
        name: json['nameEnglish']?.toString() ?? '',
        role: json['code']?.toString() ?? '',
        serviceIds: _strings(json['serviceIds']),
      );
}

class CustomerBookingPolicy {
  const CustomerBookingPolicy({
    this.onlineBookingEnabled = true,
    this.staffSelectionMode = 'OPTIONAL',
    this.allowAnyEmployee = true,
    this.paymentMode = 'PAY_AT_SALON',
    this.depositType = 'NONE',
    this.depositValue = 0,
    this.confirmationMode = 'AUTOMATIC',
    this.minimumNoticeMinutes = 0,
    this.maximumAdvanceDays = 90,
    this.cancellationNoticeMinutes = 0,
    this.rescheduleNoticeMinutes = 0,
    this.couponsEnabled = true,
    this.loyaltyEnabled = true,
  });

  final bool onlineBookingEnabled;
  final String staffSelectionMode;
  final bool allowAnyEmployee;
  final String paymentMode;
  final String depositType;
  final double depositValue;
  final String confirmationMode;
  final int minimumNoticeMinutes;
  final int maximumAdvanceDays;
  final int cancellationNoticeMinutes;
  final int rescheduleNoticeMinutes;
  final bool couponsEnabled;
  final bool loyaltyEnabled;

  bool get requiresStaff => staffSelectionMode == 'REQUIRED';
  bool get hidesStaff => staffSelectionMode == 'HIDDEN';
  bool get allowsAnyStaffChoice =>
      allowAnyEmployee && !requiresStaff && !hidesStaff;
  bool get allowsPayAtSalon => paymentMode != 'ONLINE';
  bool get allowsOnlinePayment => paymentMode != 'PAY_AT_SALON';
  bool get requiresDeposit => depositType != 'NONE' && depositValue > 0;

  factory CustomerBookingPolicy.fromJson(Map<String, dynamic>? json) {
    final value = json ?? const <String, dynamic>{};
    return CustomerBookingPolicy(
      onlineBookingEnabled: value['onlineBookingEnabled'] != false,
      staffSelectionMode:
          value['staffSelectionMode']?.toString().toUpperCase() ?? 'OPTIONAL',
      allowAnyEmployee: value['allowAnyEmployee'] != false,
      paymentMode:
          value['paymentMode']?.toString().toUpperCase() ?? 'PAY_AT_SALON',
      depositType: value['depositType']?.toString().toUpperCase() ?? 'NONE',
      depositValue: (value['depositValue'] as num?)?.toDouble() ?? 0,
      confirmationMode:
          value['confirmationMode']?.toString().toUpperCase() ?? 'AUTOMATIC',
      minimumNoticeMinutes:
          (value['minimumNoticeMinutes'] as num?)?.toInt() ?? 0,
      maximumAdvanceDays: (value['maximumAdvanceDays'] as num?)?.toInt() ?? 90,
      cancellationNoticeMinutes:
          (value['cancellationNoticeMinutes'] as num?)?.toInt() ?? 0,
      rescheduleNoticeMinutes:
          (value['rescheduleNoticeMinutes'] as num?)?.toInt() ?? 0,
      couponsEnabled: value['couponsEnabled'] != false,
      loyaltyEnabled: value['loyaltyEnabled'] != false,
    );
  }
}

class CustomerBookingOptions {
  const CustomerBookingOptions({required this.policy, required this.staff});

  final CustomerBookingPolicy policy;
  final List<CustomerBookingStaff> staff;
}

class CustomerBookingSelection {
  const CustomerBookingSelection({
    required this.serviceId,
    this.preferredEmployeeId,
  });

  final String serviceId;
  final String? preferredEmployeeId;

  Map<String, dynamic> toJson() => <String, dynamic>{
    'serviceId': serviceId,
    'preferredEmployeeId': preferredEmployeeId,
  };
}

class CustomerBookingDraft {
  const CustomerBookingDraft({
    required this.branchId,
    required this.serviceId,
    required this.slot,
  });

  final String branchId;
  final String serviceId;
  final CustomerBookingSlot slot;
}

class CustomerBookingAssignment {
  const CustomerBookingAssignment({
    required this.serviceId,
    required this.employeeId,
    required this.employeeName,
  });

  final String serviceId;
  final String employeeId;
  final String employeeName;

  factory CustomerBookingAssignment.fromJson(Map<String, dynamic> json) =>
      CustomerBookingAssignment(
        serviceId: json['serviceId']?.toString() ?? '',
        employeeId: json['employeeId']?.toString() ?? '',
        employeeName: json['employeeNameEnglish']?.toString() ?? '',
      );
}

class CustomerBookingSlot {
  const CustomerBookingSlot({
    required this.date,
    required this.startTime,
    required this.endTime,
    required this.assignments,
  });

  final DateTime date;
  final String startTime;
  final String endTime;
  final List<CustomerBookingAssignment> assignments;

  factory CustomerBookingSlot.fromJson(
    Map<String, dynamic> slot,
    Map<String, dynamic> combination,
  ) => CustomerBookingSlot(
    date: DateTime.tryParse(slot['date']?.toString() ?? '') ?? DateTime.now(),
    startTime: slot['localStartTime']?.toString() ?? '',
    endTime: combination['localEndTime']?.toString() ?? '',
    assignments: _maps(
      combination['assignments'],
    ).map(CustomerBookingAssignment.fromJson).toList(growable: false),
  );
}

class CustomerBookingSummary {
  const CustomerBookingSummary({
    required this.id,
    required this.number,
    required this.branchId,
    required this.branchName,
    required this.status,
    required this.date,
    required this.startTime,
    required this.endTime,
    required this.employeeNames,
    required this.serviceCount,
    required this.serviceNames,
    required this.totalPrice,
    required this.versionNumber,
    this.hasReview = false,
  });

  final String id;
  final String number;
  final String branchId;
  final String branchName;
  final String status;
  final DateTime date;
  final String startTime;
  final String endTime;
  final List<String> employeeNames;
  final int serviceCount;
  final List<String> serviceNames;
  final double totalPrice;
  final int versionNumber;
  final bool hasReview;

  bool get isUpcoming =>
      !const <String>{
        'CANCELLED',
        'COMPLETED',
        'NO_SHOW',
      }.contains(status.toUpperCase());

  factory CustomerBookingSummary.fromJson(Map<String, dynamic> json) =>
      CustomerBookingSummary(
        id: json['id']?.toString() ?? '',
        number: json['appointmentNumber']?.toString() ?? '',
        branchId: json['branchId']?.toString() ?? '',
        branchName: json['branchName']?.toString() ?? '',
        status: json['status']?.toString() ?? '',
        date:
            DateTime.tryParse(json['localAppointmentDate']?.toString() ?? '') ??
            DateTime.now(),
        startTime: json['localStartTime']?.toString() ?? '',
        endTime: json['localEndTime']?.toString() ?? '',
        employeeNames: _strings(json['employeeNames']),
        serviceCount: (json['serviceCount'] as num?)?.toInt() ?? 0,
        serviceNames: _strings(json['serviceNames']),
        totalPrice: (json['totalPrice'] as num?)?.toDouble() ?? 0,
        versionNumber: (json['versionNumber'] as num?)?.toInt() ?? 0,
        hasReview: json['hasReview'] == true,
      );
}

class CustomerBookingServiceDetails {
  const CustomerBookingServiceDetails({
    required this.serviceId,
    required this.employeeId,
  });

  final String serviceId;
  final String employeeId;

  factory CustomerBookingServiceDetails.fromJson(Map<String, dynamic> json) =>
      CustomerBookingServiceDetails(
        serviceId: json['serviceId']?.toString() ?? '',
        employeeId: json['employeeId']?.toString() ?? '',
      );
}

class CustomerBookingDetails {
  const CustomerBookingDetails({
    required this.id,
    required this.branchId,
    required this.versionNumber,
    required this.services,
    this.customerNotes,
  });

  final String id;
  final String branchId;
  final int versionNumber;
  final String? customerNotes;
  final List<CustomerBookingServiceDetails> services;

  factory CustomerBookingDetails.fromJson(Map<String, dynamic> json) =>
      CustomerBookingDetails(
        id: json['id']?.toString() ?? '',
        branchId: json['branchId']?.toString() ?? '',
        versionNumber: (json['versionNumber'] as num?)?.toInt() ?? 0,
        customerNotes: json['customerNotes']?.toString(),
        services: _maps(
          json['services'],
        ).map(CustomerBookingServiceDetails.fromJson).toList(growable: false),
      );
}

Iterable<Map<String, dynamic>> _maps(dynamic value) =>
    value is List ? value.whereType<Map<String, dynamic>>() : const [];

List<String> _strings(dynamic value) =>
    value is List
        ? value.map((item) => item.toString()).toList(growable: false)
        : const <String>[];

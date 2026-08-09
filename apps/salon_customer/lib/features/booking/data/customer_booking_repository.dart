import '../../../core/network/api_client.dart';
import '../domain/customer_booking_models.dart';

class CustomerBookingRepository {
  CustomerBookingRepository(this._api);

  final ApiClient _api;
  final Map<String, String> _pendingCreateKeys = <String, String>{};
  void Function()? onBookingCreated;

  Future<List<CustomerBookingStaff>> loadStaff({
    required String branchId,
    required String serviceId,
  }) async =>
      (await loadOptions(branchId: branchId, serviceId: serviceId)).staff;

  Future<CustomerBookingOptions> loadOptions({
    required String branchId,
    required String serviceId,
  }) async {
    final query =
        Uri(queryParameters: <String, String>{'branchId': branchId}).query;
    final json = await _api.getJson(
      '/api/customer-app/bookings/options?$query',
    );
    final staff = _maps(json['employees'])
        .map(CustomerBookingStaff.fromJson)
        .where((employee) => employee.serviceIds.contains(serviceId))
        .toList(growable: false);
    return CustomerBookingOptions(
      policy: CustomerBookingPolicy.fromJson(
        json['policy'] is Map<String, dynamic>
            ? json['policy'] as Map<String, dynamic>
            : null,
      ),
      staff: staff,
    );
  }

  Future<List<CustomerBookingSlot>> loadSlots({
    required String branchId,
    required DateTime from,
    required DateTime to,
    required CustomerBookingSelection selection,
  }) => loadSlotsForSelections(
    branchId: branchId,
    from: from,
    to: to,
    selections: <CustomerBookingSelection>[selection],
  );

  Future<List<CustomerBookingSlot>> loadSlotsForSelections({
    required String branchId,
    required DateTime from,
    required DateTime to,
    required List<CustomerBookingSelection> selections,
  }) async {
    final json = await _api.postJson(
      '/api/customer-app/bookings/available-slots',
      <String, dynamic>{
        'branchId': branchId,
        'from': _date(from),
        'to': _date(to),
        'services': selections
            .map((item) => item.toJson())
            .toList(growable: false),
      },
    );
    return _maps(json['slots'])
        .expand((slot) {
          return _maps(slot['combinations']).map(
            (combination) => CustomerBookingSlot.fromJson(slot, combination),
          );
        })
        .toList(growable: false);
  }

  Future<List<CustomerBookingSummary>> loadBookings({
    required bool upcoming,
  }) async {
    final query =
        Uri(
          queryParameters: <String, String>{
            'scope': upcoming ? 'UPCOMING' : 'PAST',
            'page': '1',
            'pageSize': '100',
          },
        ).query;
    final json = await _api.getJson('/api/customer-app/bookings/?$query');
    return _maps(
      json['items'],
    ).map(CustomerBookingSummary.fromJson).toList(growable: false);
  }

  Future<CustomerBookingDetails> loadDetails(String appointmentId) async =>
      CustomerBookingDetails.fromJson(
        await _api.getJson('/api/customer-app/bookings/$appointmentId'),
      );

  Future<Map<String, dynamic>> reschedule({
    required CustomerBookingDetails details,
    required CustomerBookingSlot slot,
  }) => _api.putJson(
    '/api/customer-app/bookings/${details.id}/schedule',
    <String, dynamic>{
      'localAppointmentDate': _date(slot.date),
      'localStartTime': slot.startTime,
      'services': details.services
          .map((service) {
            final assignment = slot.assignments.firstWhere(
              (item) => item.serviceId == service.serviceId,
            );
            return CustomerBookingSelection(
              serviceId: service.serviceId,
              preferredEmployeeId: assignment.employeeId,
            ).toJson();
          })
          .toList(growable: false),
      'customerNotes': details.customerNotes,
      'versionNumber': details.versionNumber,
    },
  );

  Future<Map<String, dynamic>> create({
    required String branchId,
    required CustomerBookingSelection selection,
    required CustomerBookingSlot slot,
    String? notes,
  }) async {
    final fingerprint = _createFingerprint(
      branchId: branchId,
      selection: selection,
      slot: slot,
      notes: notes,
    );
    final idempotencyKey = _pendingCreateKeys.putIfAbsent(
      fingerprint,
      () => 'customer-${DateTime.now().microsecondsSinceEpoch}',
    );

    try {
      final result = await _api.postJson(
        '/api/customer-app/bookings/',
        <String, dynamic>{
          'branchId': branchId,
          'localAppointmentDate': _date(slot.date),
          'localStartTime': slot.startTime,
          'services': <Map<String, dynamic>>[
            CustomerBookingSelection(
              serviceId: selection.serviceId,
              preferredEmployeeId: slot.assignments.first.employeeId,
            ).toJson(),
          ],
          'customerNotes': notes,
          'idempotencyKey': idempotencyKey,
        },
      );
      _pendingCreateKeys.remove(fingerprint);
      onBookingCreated?.call();
      return result;
    } on ApiFailure catch (failure) {
      final statusCode = failure.statusCode ?? 0;
      if (statusCode >= 400 && statusCode < 500) {
        _pendingCreateKeys.remove(fingerprint);
      }
      rethrow;
    }
  }

  Future<Map<String, dynamic>> cancel({
    required String appointmentId,
    required int versionNumber,
    required String reason,
  }) => _api.postJson(
    '/api/customer-app/bookings/$appointmentId/cancel',
    <String, dynamic>{'versionNumber': versionNumber, 'reason': reason},
  );

  void clearPendingCreateKeys() => _pendingCreateKeys.clear();

  static String _createFingerprint({
    required String branchId,
    required CustomerBookingSelection selection,
    required CustomerBookingSlot slot,
    String? notes,
  }) {
    final assignments = slot.assignments
        .map((item) => '${item.serviceId}:${item.employeeId}')
        .join(',');
    return <String>[
      branchId,
      selection.serviceId,
      selection.preferredEmployeeId ?? '',
      _date(slot.date),
      slot.startTime,
      assignments,
      notes?.trim() ?? '',
    ].join('|');
  }

  static String _date(DateTime value) =>
      '${value.year.toString().padLeft(4, '0')}-'
      '${value.month.toString().padLeft(2, '0')}-'
      '${value.day.toString().padLeft(2, '0')}';
}

Iterable<Map<String, dynamic>> _maps(dynamic value) =>
    value is List ? value.whereType<Map<String, dynamic>>() : const [];

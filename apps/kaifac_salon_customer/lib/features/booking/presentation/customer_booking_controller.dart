import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_booking_repository.dart';
import '../domain/customer_booking_models.dart';

class CustomerBookingController extends GetxController {
  CustomerBookingController(this._repository);

  final CustomerBookingRepository _repository;
  final bookings = <CustomerBookingSummary>[].obs;
  final bookingHistory = <CustomerBookingSummary>[].obs;
  final nextSlots = <String, CustomerBookingSlot>{}.obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> loadBookings({required bool upcoming}) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.loadBookings(upcoming: upcoming);
      if (generation != _generation) return;
      bookings.assignAll(loaded);
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  Future<void> loadHomeData({
    required String branchId,
    required Iterable<String> serviceIds,
  }) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final results = await Future.wait(<Future<List<CustomerBookingSummary>>>[
        _repository.loadBookings(upcoming: true),
        _repository.loadBookings(upcoming: false),
      ]);
      if (generation != _generation) return;
      bookings.assignAll(results[0]);
      bookingHistory.assignAll(<CustomerBookingSummary>[
        ...results[0],
        ...results[1],
      ]);

      final today = DateTime.now();
      final serviceList = serviceIds.take(6).toList(growable: false);
      final slots = await Future.wait(
        serviceList.map((serviceId) async {
          try {
            final available = await _repository.loadSlots(
              branchId: branchId,
              from: today,
              to: today.add(const Duration(days: 7)),
              selection: CustomerBookingSelection(serviceId: serviceId),
            );
            return MapEntry<String, CustomerBookingSlot?>(
              serviceId,
              available.firstOrNull,
            );
          } on ApiFailure {
            return MapEntry<String, CustomerBookingSlot?>(serviceId, null);
          }
        }),
      );
      if (generation != _generation) return;
      nextSlots.assignAll(<String, CustomerBookingSlot>{
        for (final entry in slots)
          if (entry.value != null) entry.key: entry.value!,
      });
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    bookings.clear();
    bookingHistory.clear();
    nextSlots.clear();
    isLoading.value = false;
    errorMessage.value = null;
  }
}

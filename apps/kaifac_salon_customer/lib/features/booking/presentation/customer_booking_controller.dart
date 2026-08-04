import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_booking_repository.dart';
import '../domain/customer_booking_models.dart';

class CustomerBookingController extends GetxController {
  CustomerBookingController(this._repository);

  final CustomerBookingRepository _repository;
  final bookings = <CustomerBookingSummary>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();

  Future<void> loadBookings({required bool upcoming}) async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      bookings.assignAll(await _repository.loadBookings(upcoming: upcoming));
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isLoading.value = false;
    }
  }
}

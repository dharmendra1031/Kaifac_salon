import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_offer_repository.dart';
import '../domain/customer_offer_models.dart';

class CustomerOfferController extends GetxController {
  CustomerOfferController(this._repository);

  final CustomerOfferRepository _repository;
  final offers = <CustomerOffer>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> load(String branchId) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.load(branchId);
      if (generation != _generation) return;
      offers.assignAll(loaded);
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  Future<CustomerCouponValidation?> validate({
    required String code,
    required String branchId,
    required List<String> serviceIds,
  }) async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final result = await _repository.validate(
        code: code,
        branchId: branchId,
        serviceIds: serviceIds,
      );
      if (generation != _generation) return null;
      if (!result.isValid) errorMessage.value = result.message;
      return result.isValid ? result : null;
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
      return null;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    offers.clear();
    isLoading.value = false;
    errorMessage.value = null;
  }
}

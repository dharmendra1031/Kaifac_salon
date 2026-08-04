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

  Future<void> load(String branchId) async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      offers.assignAll(await _repository.load(branchId));
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isLoading.value = false;
    }
  }

  Future<CustomerCouponValidation?> validate({
    required String code,
    required String branchId,
    required List<String> serviceIds,
  }) async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final result = await _repository.validate(
        code: code,
        branchId: branchId,
        serviceIds: serviceIds,
      );
      if (!result.isValid) errorMessage.value = result.message;
      return result.isValid ? result : null;
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
      return null;
    } finally {
      isLoading.value = false;
    }
  }
}

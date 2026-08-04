import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_benefit_repository.dart';
import '../domain/customer_benefit_models.dart';

class CustomerBenefitController extends GetxController {
  CustomerBenefitController(this._repository);

  final CustomerBenefitRepository _repository;
  final benefits =
      const CustomerBenefits(
        activeMembershipCount: 0,
        activePackageCount: 0,
        activePackages: <CustomerPackageBenefit>[],
      ).obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();

  Future<void> load() async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      benefits.value = await _repository.load();
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isLoading.value = false;
    }
  }
}

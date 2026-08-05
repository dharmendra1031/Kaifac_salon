import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_benefit_repository.dart';
import '../domain/customer_benefit_models.dart';

class CustomerBenefitController extends GetxController {
  CustomerBenefitController(this._repository);

  static const _emptyBenefits = CustomerBenefits(
    activeMembershipCount: 0,
    activePackageCount: 0,
    activePackages: <CustomerPackageBenefit>[],
  );

  final CustomerBenefitRepository _repository;
  final benefits = _emptyBenefits.obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> load() async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final loaded = await _repository.load();
      if (generation != _generation) return;
      benefits.value = loaded;
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    benefits.value = _emptyBenefits;
    isLoading.value = false;
    errorMessage.value = null;
  }
}

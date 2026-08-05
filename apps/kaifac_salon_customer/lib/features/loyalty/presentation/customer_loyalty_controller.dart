import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_loyalty_repository.dart';
import '../domain/customer_loyalty_models.dart';

class CustomerLoyaltyController extends GetxController {
  CustomerLoyaltyController(this._repository);

  static const _emptySummary = CustomerLoyaltySummary(
    currentPoints: 0,
    lifetimeEarnedPoints: 0,
    lifetimeRedeemedPoints: 0,
  );

  final CustomerLoyaltyRepository _repository;
  final summary = _emptySummary.obs;
  final transactions = <CustomerLoyaltyTransaction>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();
  int _generation = 0;

  Future<void> load() async {
    final generation = _generation;
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final values = await Future.wait<Object>(<Future<Object>>[
        _repository.loadSummary(),
        _repository.loadTransactions(),
      ]);
      if (generation != _generation) return;
      summary.value = values[0] as CustomerLoyaltySummary;
      transactions.assignAll(values[1] as List<CustomerLoyaltyTransaction>);
    } on ApiFailure catch (failure) {
      if (generation == _generation) errorMessage.value = failure.message;
    } finally {
      if (generation == _generation) isLoading.value = false;
    }
  }

  void clear() {
    _generation += 1;
    summary.value = _emptySummary;
    transactions.clear();
    isLoading.value = false;
    errorMessage.value = null;
  }
}

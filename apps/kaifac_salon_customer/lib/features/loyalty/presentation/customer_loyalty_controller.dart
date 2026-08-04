import 'package:get/get.dart';

import '../../../core/network/api_client.dart';
import '../data/customer_loyalty_repository.dart';
import '../domain/customer_loyalty_models.dart';

class CustomerLoyaltyController extends GetxController {
  CustomerLoyaltyController(this._repository);

  final CustomerLoyaltyRepository _repository;
  final summary =
      const CustomerLoyaltySummary(
        currentPoints: 0,
        lifetimeEarnedPoints: 0,
        lifetimeRedeemedPoints: 0,
      ).obs;
  final transactions = <CustomerLoyaltyTransaction>[].obs;
  final isLoading = false.obs;
  final errorMessage = RxnString();

  Future<void> load() async {
    isLoading.value = true;
    errorMessage.value = null;
    try {
      final values = await Future.wait<Object>(<Future<Object>>[
        _repository.loadSummary(),
        _repository.loadTransactions(),
      ]);
      summary.value = values[0] as CustomerLoyaltySummary;
      transactions.assignAll(values[1] as List<CustomerLoyaltyTransaction>);
    } on ApiFailure catch (failure) {
      errorMessage.value = failure.message;
    } finally {
      isLoading.value = false;
    }
  }
}

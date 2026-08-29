import '../../../core/network/api_client.dart';
import '../domain/customer_loyalty_models.dart';

class CustomerLoyaltyRepository {
  CustomerLoyaltyRepository(this._api);

  final ApiClient _api;

  Future<CustomerLoyaltySummary> loadSummary() async =>
      CustomerLoyaltySummary.fromJson(
        await _api.getJson('/api/customer-app/loyalty/'),
      );

  Future<List<CustomerLoyaltyTransaction>> loadTransactions() async {
    final json = await _api.getJson(
      '/api/customer-app/loyalty/transactions?page=1&pageSize=50',
    );
    final items = json['items'];
    return items is List
        ? items
            .whereType<Map<String, dynamic>>()
            .map(CustomerLoyaltyTransaction.fromJson)
            .toList(growable: false)
        : const <CustomerLoyaltyTransaction>[];
  }
}

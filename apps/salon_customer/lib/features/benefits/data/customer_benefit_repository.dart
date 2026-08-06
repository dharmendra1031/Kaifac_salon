import '../../../core/network/api_client.dart';
import '../domain/customer_benefit_models.dart';

class CustomerBenefitRepository {
  CustomerBenefitRepository(this._api);

  final ApiClient _api;

  Future<CustomerBenefits> load() async => CustomerBenefits.fromJson(
    await _api.getJson('/api/customer-app/benefits'),
  );
}

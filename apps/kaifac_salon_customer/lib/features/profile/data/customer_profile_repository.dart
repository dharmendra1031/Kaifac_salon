import '../../../core/network/api_client.dart';
import '../domain/customer_profile.dart';

class CustomerProfileRepository {
  CustomerProfileRepository(this._api);
  final ApiClient _api;

  Future<CustomerProfile> load() async => CustomerProfile.fromJson(
    await _api.getJson('/api/customer-app/profile'),
  );

  Future<CustomerProfile> update(CustomerProfileDraft draft) async =>
      CustomerProfile.fromJson(
        await _api.putJson('/api/customer-app/profile', draft.toJson()),
      );
}

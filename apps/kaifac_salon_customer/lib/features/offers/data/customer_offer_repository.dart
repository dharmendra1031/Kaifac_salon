import '../../../core/network/api_client.dart';
import '../domain/customer_offer_models.dart';

class CustomerOfferRepository {
  CustomerOfferRepository(this._api);

  final ApiClient _api;

  Future<List<CustomerOffer>> load(String branchId) async {
    final query =
        Uri(queryParameters: <String, String>{'branchId': branchId}).query;
    final json = await _api.getJson('/api/customer-app/offers?$query');
    final items = json['items'];
    return items is List
        ? items
            .whereType<Map<String, dynamic>>()
            .map(CustomerOffer.fromJson)
            .toList(growable: false)
        : const <CustomerOffer>[];
  }

  Future<CustomerCouponValidation> validate({
    required String code,
    required String branchId,
    required List<String> serviceIds,
  }) async => CustomerCouponValidation.fromJson(
    await _api.postJson('/api/customer-app/coupons/validate', <String, dynamic>{
      'code': code,
      'branchId': branchId,
      'serviceIds': serviceIds,
    }),
  );
}

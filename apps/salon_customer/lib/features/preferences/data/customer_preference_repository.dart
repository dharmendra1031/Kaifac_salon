import '../../../core/network/api_client.dart';
import '../domain/customer_preference_models.dart';

class CustomerPreferenceRepository {
  CustomerPreferenceRepository(this._api);

  final ApiClient _api;

  Future<List<CustomerFavourite>> loadFavourites(String targetType) async {
    final query =
        Uri(queryParameters: <String, String>{'targetType': targetType}).query;
    final json = await _api.getJson('/api/customer-app/favourites?$query');
    final values = json['items'] ?? json;
    return values is List
        ? values
            .whereType<Map<String, dynamic>>()
            .map(CustomerFavourite.fromJson)
            .toList(growable: false)
        : const <CustomerFavourite>[];
  }

  Future<void> removeFavourite(CustomerFavourite favourite) => _api.delete(
    '/api/customer-app/favourites/${favourite.targetType}/${favourite.targetId}',
  );

  Future<void> submitReview({
    required String appointmentId,
    required int rating,
    String? comment,
  }) async {
    await _api.putJson(
      '/api/customer-app/bookings/$appointmentId/review',
      <String, dynamic>{'rating': rating, 'comment': comment},
    );
  }
}

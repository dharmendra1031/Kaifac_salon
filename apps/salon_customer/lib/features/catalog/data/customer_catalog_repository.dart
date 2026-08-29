import '../../../core/network/api_client.dart';
import '../domain/customer_catalog.dart';

class CustomerCatalogRepository {
  CustomerCatalogRepository(this._api);

  final ApiClient _api;

  Future<CustomerCatalog> load({String? branchId}) async {
    final query =
        branchId == null
            ? ''
            : '?${Uri(queryParameters: <String, String>{'branchId': branchId}).query}';
    return CustomerCatalog.fromJson(
      await _api.getJson('/api/customer-app/catalog$query'),
    );
  }
}

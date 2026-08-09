import '../../../core/network/api_client.dart';
import '../domain/owner_dashboard_report.dart';

class OwnerDashboardRepository {
  OwnerDashboardRepository(this._api);
  final ApiClient _api;

  Future<DashboardReport> load(DateTime from, DateTime to) async {
    final query =
        Uri(
          queryParameters: <String, String>{
            'from': _date(from),
            'to': _date(to),
          },
        ).query;
    final json = await _api.getJson('/api/reports/operational?$query');
    return DashboardReport.fromJson(json);
  }

  static String _date(DateTime value) =>
      '${value.year.toString().padLeft(4, '0')}-${value.month.toString().padLeft(2, '0')}-${value.day.toString().padLeft(2, '0')}';
}

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:get/get.dart' hide Response;

typedef TokenReader = Future<String?> Function();
typedef SessionClearer = Future<void> Function();
typedef TokenAttachmentPolicy = bool Function(String path);

class ApiFailure implements Exception {
  const ApiFailure({
    required this.message,
    this.statusCode,
    this.fieldErrors = const <String, List<String>>{},
  });

  final String message;
  final int? statusCode;
  final Map<String, List<String>> fieldErrors;

  @override
  String toString() => message;
}

class SalonApiClient {
  SalonApiClient({
    required String baseUrl,
    required TokenReader readToken,
    required SessionClearer clearSession,
    TokenAttachmentPolicy? shouldAttachToken,
    bool enableLogs = false,
  }) : _readToken = readToken,
       _clearSession = clearSession,
       _shouldAttachToken = shouldAttachToken ?? _alwaysAttachToken,
       _dio = Dio(_options(baseUrl)) {
    _configureAuthentication();
    if (enableLogs && kDebugMode) _configureLogging();
  }

  final Dio _dio;
  final TokenReader _readToken;
  final SessionClearer _clearSession;
  final TokenAttachmentPolicy _shouldAttachToken;

  VoidCallback? onUnauthorized;

  Future<Map<String, dynamic>> getJson(String path) =>
      _requestJson(() => _dio.get<Map<String, dynamic>>(path));

  Future<Map<String, dynamic>> postJson(
    String path,
    Map<String, dynamic> body,
  ) => _requestJson(() => _dio.post<Map<String, dynamic>>(path, data: body));

  Future<Map<String, dynamic>> putJson(
    String path,
    Map<String, dynamic> body,
  ) => _requestJson(() => _dio.put<Map<String, dynamic>>(path, data: body));

  Future<void> delete(String path) async {
    try {
      await _dio.delete<void>(path);
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  Future<Map<String, dynamic>> _requestJson(
    Future<Response<Map<String, dynamic>>> Function() request,
  ) async {
    try {
      final response = await request();
      return response.data ?? <String, dynamic>{};
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  void _configureAuthentication() {
    _dio.interceptors.add(
      QueuedInterceptorsWrapper(
        onRequest: (options, handler) async {
          if (_shouldAttachToken(options.path)) {
            try {
              final token = await _readToken();
              if (token != null && token.isNotEmpty) {
                options.headers['Authorization'] = 'Bearer $token';
              }
            } catch (_) {
              // Public requests remain usable if secure storage is unavailable.
            }
          }
          handler.next(options);
        },
        onError: (error, handler) async {
          if (error.response?.statusCode == 401) {
            try {
              await _clearSession();
            } catch (_) {
              // Preserve the API failure if local session cleanup fails.
            }
            onUnauthorized?.call();
          }
          handler.next(error);
        },
      ),
    );
  }

  void _configureLogging() {
    _dio.interceptors.add(
      InterceptorsWrapper(
        onRequest: (options, handler) {
          debugPrint('[API] ${options.method} ${options.uri.path}');
          handler.next(options);
        },
        onResponse: (response, handler) {
          debugPrint(
            '[API] ${response.requestOptions.method} '
            '${response.requestOptions.uri.path} -> ${response.statusCode}',
          );
          handler.next(response);
        },
        onError: (error, handler) {
          debugPrint(
            '[API] ${error.requestOptions.method} '
            '${error.requestOptions.uri.path} -> '
            '${error.response?.statusCode ?? error.type.name}',
          );
          handler.next(error);
        },
      ),
    );
  }

  static BaseOptions _options(String baseUrl) => BaseOptions(
    baseUrl: _normalizeBaseUrl(baseUrl),
    connectTimeout: const Duration(seconds: 15),
    receiveTimeout: const Duration(seconds: 20),
    sendTimeout: const Duration(seconds: 20),
    headers: const <String, String>{'Accept': 'application/json'},
  );

  static ApiFailure _toFailure(DioException exception) {
    final data = exception.response?.data;
    final fieldErrors = <String, List<String>>{};
    String? detail;

    if (data is Map<String, dynamic>) {
      detail = data['detail']?.toString() ?? data['title']?.toString();
      final errors = data['errors'];
      if (errors is Map<String, dynamic>) {
        for (final entry in errors.entries) {
          final value = entry.value;
          fieldErrors[entry.key] =
              value is List
                  ? value.map((item) => item.toString()).toList(growable: false)
                  : <String>[value.toString()];
        }
      }
    }

    return ApiFailure(
      statusCode: exception.response?.statusCode,
      message: detail ?? _fallbackMessage(exception),
      fieldErrors: fieldErrors,
    );
  }

  static String _normalizeBaseUrl(String value) {
    final normalized = value.trim().replaceFirst(RegExp(r'/+$'), '');
    final uri = Uri.tryParse(normalized);
    if (normalized.isEmpty ||
        uri == null ||
        !uri.hasScheme ||
        !uri.hasAuthority) {
      throw ArgumentError.value(
        value,
        'baseUrl',
        'API base URL must be an absolute, non-empty URL.',
      );
    }
    return normalized;
  }

  static String _fallbackMessage(DioException exception) => switch (exception
      .type) {
    DioExceptionType.connectionTimeout ||
    DioExceptionType.sendTimeout ||
    DioExceptionType.receiveTimeout => 'request_timeout'.tr,
    DioExceptionType.connectionError => 'server_unavailable'.tr,
    _ => 'request_failed'.tr,
  };

  static bool _alwaysAttachToken(String _) => true;
}

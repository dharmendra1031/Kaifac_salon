import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:get/get.dart';

import '../storage/secure_session_storage.dart';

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

class ApiClient {
  ApiClient({
    required String baseUrl,
    required SecureSessionStorage storage,
    bool enableLogs = false,
  }) : _storage = storage,
       _dio = Dio(
         BaseOptions(
           baseUrl: _normalizeBaseUrl(baseUrl),
           connectTimeout: const Duration(seconds: 15),
           receiveTimeout: const Duration(seconds: 20),
           sendTimeout: const Duration(seconds: 20),
           headers: const <String, String>{'Accept': 'application/json'},
         ),
       ) {
    _dio.interceptors.add(
      QueuedInterceptorsWrapper(
        onRequest: (options, handler) async {
          try {
            final token = await _storage.readAccessToken();
            if (token != null && token.isNotEmpty) {
              options.headers['Authorization'] = 'Bearer $token';
            }
          } catch (_) {
            // Continue without a token when secure storage is temporarily unavailable.
          }
          handler.next(options);
        },
        onError: (error, handler) async {
          if (error.response?.statusCode == 401) {
            try {
              await _storage.clearAccessToken();
            } catch (_) {
              // The API failure must still reach the caller even if storage cleanup fails.
            }
            onUnauthorized?.call();
          }
          handler.next(error);
        },
      ),
    );

    if (enableLogs && kDebugMode) {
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
  }

  final Dio _dio;
  final SecureSessionStorage _storage;
  VoidCallback? onUnauthorized;

  Future<Map<String, dynamic>> getJson(String path) async {
    try {
      final response = await _dio.get<Map<String, dynamic>>(path);
      return response.data ?? <String, dynamic>{};
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  Future<Map<String, dynamic>> postJson(
    String path,
    Map<String, dynamic> body,
  ) async {
    try {
      final response = await _dio.post<Map<String, dynamic>>(path, data: body);
      return response.data ?? <String, dynamic>{};
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  Future<Map<String, dynamic>> putJson(
    String path,
    Map<String, dynamic> body,
  ) async {
    try {
      final response = await _dio.put<Map<String, dynamic>>(path, data: body);
      return response.data ?? <String, dynamic>{};
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  Future<void> delete(String path) async {
    try {
      await _dio.delete<void>(path);
    } on DioException catch (exception) {
      throw _toFailure(exception);
    }
  }

  ApiFailure _toFailure(DioException exception) {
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
    if (normalized.isEmpty) {
      throw ArgumentError.value(
        value,
        'baseUrl',
        'API base URL cannot be empty.',
      );
    }
    final uri = Uri.tryParse(normalized);
    if (uri == null || !uri.hasScheme || !uri.hasAuthority) {
      throw ArgumentError.value(
        value,
        'baseUrl',
        'API base URL must be absolute.',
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
}

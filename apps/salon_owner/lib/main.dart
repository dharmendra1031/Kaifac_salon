import 'package:flutter/material.dart';

import 'app/owner_app.dart';
import 'core/config/app_environment.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();

  try {
    Uri.parse(AppEnvironment.apiBaseUrl);
  } on Object {
    runApp(
      const MaterialApp(
        home: Scaffold(
          body: SafeArea(
            child: Center(
              child: Padding(
                padding: EdgeInsets.all(24),
                child: Text(
                  'Owner API server is not configured. '
                  'Rebuild with --dart-define=API_BASE_URL=https://YOUR_API_HOST',
                  textAlign: TextAlign.center,
                ),
              ),
            ),
          ),
        ),
      ),
    );
    return;
  }

  runApp(const OwnerApp());
}

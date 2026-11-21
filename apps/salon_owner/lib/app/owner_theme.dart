import 'package:flutter/material.dart';

abstract final class OwnerColors {
  static const navy = Color(0xFF0B1420);
  static const royal = Color(0xFF1677B7);
  static const periwinkle = Color(0xFFDCE5ED);
  static const aqua = Color(0xFF00D9C3);
  static const canvas = Color(0xFFF3F6F8);
  static const surface = Color(0xFFFFFFFF);
  static const surfaceSoft = Color(0xFFF8FAFC);
  static const text = Color(0xFF111827);
  static const muted = Color(0xFF475467);
  static const border = Color(0xFFDBE3EA);
  static const success = Color(0xFF16835B);
  static const danger = Color(0xFFD92D20);
  static const champagne = Color(0xFFC59C68);
}

abstract final class OwnerTheme {
  static ThemeData light() {
    const scheme = ColorScheme.light(
      primary: OwnerColors.royal,
      onPrimary: OwnerColors.surface,
      primaryContainer: Color(0xFFE8F4FB),
      onPrimaryContainer: OwnerColors.navy,
      secondary: OwnerColors.periwinkle,
      onSecondary: OwnerColors.navy,
      surface: OwnerColors.surface,
      onSurface: OwnerColors.text,
      error: OwnerColors.danger,
      onError: OwnerColors.surface,
      outline: OwnerColors.border,
      outlineVariant: Color(0xFFE7EDF2),
      shadow: Color(0x200B1420),
    );

    return ThemeData(
      useMaterial3: true,
      colorScheme: scheme,
      scaffoldBackgroundColor: OwnerColors.canvas,
      textTheme: const TextTheme(
        headlineMedium: TextStyle(
          fontSize: 28,
          height: 1.2,
          fontWeight: FontWeight.w800,
        ),
        headlineSmall: TextStyle(
          fontSize: 24,
          height: 1.25,
          fontWeight: FontWeight.w800,
        ),
        titleLarge: TextStyle(
          fontSize: 20,
          height: 1.3,
          fontWeight: FontWeight.w700,
        ),
        titleMedium: TextStyle(
          fontSize: 16,
          height: 1.35,
          fontWeight: FontWeight.w700,
        ),
        bodyLarge: TextStyle(fontSize: 16, height: 1.5),
        bodyMedium: TextStyle(fontSize: 14, height: 1.45),
        bodySmall: TextStyle(fontSize: 12, height: 1.4),
        labelLarge: TextStyle(
          fontSize: 14,
          height: 1.2,
          fontWeight: FontWeight.w700,
        ),
      ).apply(bodyColor: OwnerColors.text, displayColor: OwnerColors.text),
      appBarTheme: const AppBarTheme(
        centerTitle: false,
        elevation: 0,
        scrolledUnderElevation: 0,
        backgroundColor: OwnerColors.canvas,
        foregroundColor: OwnerColors.text,
        surfaceTintColor: Colors.transparent,
      ),
      cardTheme: CardThemeData(
        color: OwnerColors.surface,
        surfaceTintColor: Colors.transparent,
        elevation: 0,
        margin: EdgeInsets.zero,
        shadowColor: const Color(0x200B1420),
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(18),
          side: const BorderSide(color: OwnerColors.border),
        ),
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: OwnerColors.surface,
        contentPadding: const EdgeInsets.symmetric(
          horizontal: 16,
          vertical: 15,
        ),
        labelStyle: const TextStyle(color: OwnerColors.muted),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: OwnerColors.border),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: OwnerColors.border),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: OwnerColors.royal, width: 1.5),
        ),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: const Size(48, 56),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
          ),
          textStyle: const TextStyle(fontWeight: FontWeight.w700),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: const Size(48, 48),
          foregroundColor: OwnerColors.navy,
          side: const BorderSide(color: OwnerColors.border),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
          ),
        ),
      ),
      snackBarTheme: SnackBarThemeData(
        backgroundColor: OwnerColors.navy,
        contentTextStyle: const TextStyle(color: OwnerColors.surface),
        behavior: SnackBarBehavior.floating,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      ),
    );
  }
}

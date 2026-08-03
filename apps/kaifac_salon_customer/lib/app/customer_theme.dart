import 'package:flutter/material.dart';

abstract final class CustomerColors {
  static const espresso = Color(0xFF122F69);
  static const coffee = Color(0xFF2962FF);
  static const periwinkle = Color(0xFF94B0FF);
  static const orchid = Color(0xFFA45CC5);
  static const blush = Color(0xFFF8EFF7);
  static const champagne = Color(0xFFD4AF72);
  static const gold = champagne;
  static const cream = Color(0xFFEEF3FF);
  static const canvas = Color(0xFFFFFFFF);
  static const surface = Color(0xFFFFFFFF);
  static const text = Color(0xFF17233B);
  static const textMuted = Color(0xFF667085);
  static const border = Color(0xFFD9E2F5);
  static const success = Color(0xFF16835B);
  static const error = Color(0xFFD92D20);
}

abstract final class CustomerTheme {
  static ThemeData light() {
    const scheme = ColorScheme.light(
      primary: CustomerColors.coffee,
      onPrimary: CustomerColors.surface,
      primaryContainer: CustomerColors.cream,
      onPrimaryContainer: CustomerColors.espresso,
      secondary: CustomerColors.periwinkle,
      onSecondary: CustomerColors.espresso,
      secondaryContainer: Color(0xFFC9D8FF),
      onSecondaryContainer: CustomerColors.espresso,
      error: CustomerColors.error,
      onError: CustomerColors.surface,
      surface: CustomerColors.surface,
      onSurface: CustomerColors.text,
      outline: CustomerColors.border,
      outlineVariant: Color(0xFFE8EEFA),
      shadow: Color(0x1F122F69),
    );

    const baseTextTheme = TextTheme(
      displaySmall: TextStyle(
        fontSize: 32,
        height: 1.2,
        fontWeight: FontWeight.w700,
      ),
      headlineMedium: TextStyle(
        fontSize: 28,
        height: 1.25,
        fontWeight: FontWeight.w700,
      ),
      headlineSmall: TextStyle(
        fontSize: 24,
        height: 1.3,
        fontWeight: FontWeight.w700,
      ),
      titleLarge: TextStyle(
        fontSize: 20,
        height: 1.3,
        fontWeight: FontWeight.w700,
      ),
      titleMedium: TextStyle(
        fontSize: 16,
        height: 1.4,
        fontWeight: FontWeight.w600,
      ),
      bodyLarge: TextStyle(
        fontSize: 16,
        height: 1.5,
        fontWeight: FontWeight.w400,
      ),
      bodyMedium: TextStyle(
        fontSize: 14,
        height: 1.45,
        fontWeight: FontWeight.w400,
      ),
      bodySmall: TextStyle(
        fontSize: 12,
        height: 1.4,
        fontWeight: FontWeight.w400,
      ),
      labelLarge: TextStyle(
        fontSize: 14,
        height: 1.2,
        fontWeight: FontWeight.w600,
      ),
      labelMedium: TextStyle(
        fontSize: 12,
        height: 1.2,
        fontWeight: FontWeight.w600,
      ),
    );

    final roundedRectangle = RoundedRectangleBorder(
      borderRadius: BorderRadius.circular(12),
      side: const BorderSide(color: CustomerColors.border),
    );

    return ThemeData(
      useMaterial3: true,
      colorScheme: scheme,
      scaffoldBackgroundColor: CustomerColors.canvas,
      textTheme: baseTextTheme.apply(
        bodyColor: CustomerColors.text,
        displayColor: CustomerColors.text,
      ),
      appBarTheme: const AppBarTheme(
        centerTitle: false,
        elevation: 0,
        scrolledUnderElevation: 0,
        backgroundColor: CustomerColors.canvas,
        foregroundColor: CustomerColors.text,
        surfaceTintColor: Colors.transparent,
        titleTextStyle: TextStyle(
          color: CustomerColors.text,
          fontSize: 20,
          height: 1.3,
          fontWeight: FontWeight.w700,
        ),
      ),
      cardTheme: CardThemeData(
        color: CustomerColors.surface,
        surfaceTintColor: Colors.transparent,
        elevation: 0.6,
        shadowColor: const Color(0x24122F69),
        margin: EdgeInsets.zero,
        shape: roundedRectangle,
      ),
      dividerTheme: const DividerThemeData(
        color: CustomerColors.border,
        thickness: 1,
        space: 1,
      ),
      inputDecorationTheme: InputDecorationTheme(
        filled: true,
        fillColor: CustomerColors.surface,
        contentPadding: const EdgeInsets.symmetric(
          horizontal: 16,
          vertical: 14,
        ),
        hintStyle: const TextStyle(color: CustomerColors.textMuted),
        labelStyle: const TextStyle(color: CustomerColors.textMuted),
        border: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: CustomerColors.border),
        ),
        enabledBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(color: CustomerColors.border),
        ),
        focusedBorder: OutlineInputBorder(
          borderRadius: BorderRadius.circular(12),
          borderSide: const BorderSide(
            color: CustomerColors.coffee,
            width: 1.5,
          ),
        ),
      ),
      filledButtonTheme: FilledButtonThemeData(
        style: FilledButton.styleFrom(
          minimumSize: const Size(48, 48),
          padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
          ),
          textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700),
        ),
      ),
      outlinedButtonTheme: OutlinedButtonThemeData(
        style: OutlinedButton.styleFrom(
          minimumSize: const Size(48, 48),
          padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
          foregroundColor: CustomerColors.espresso,
          side: const BorderSide(color: CustomerColors.border),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(12),
          ),
          textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700),
        ),
      ),
      textButtonTheme: TextButtonThemeData(
        style: TextButton.styleFrom(
          foregroundColor: CustomerColors.coffee,
          minimumSize: const Size(44, 44),
          textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600),
        ),
      ),
      navigationBarTheme: NavigationBarThemeData(
        height: 72,
        elevation: 0,
        backgroundColor: CustomerColors.surface,
        indicatorColor: const Color(0xFFE7EEFF),
        labelTextStyle: WidgetStateProperty.resolveWith(
          (states) => TextStyle(
            color:
                states.contains(WidgetState.selected)
                    ? CustomerColors.espresso
                    : CustomerColors.textMuted,
            fontSize: 11,
            fontWeight:
                states.contains(WidgetState.selected)
                    ? FontWeight.w700
                    : FontWeight.w500,
          ),
        ),
      ),
      dialogTheme: DialogThemeData(
        backgroundColor: CustomerColors.surface,
        surfaceTintColor: Colors.transparent,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
      ),
      snackBarTheme: SnackBarThemeData(
        backgroundColor: CustomerColors.espresso,
        contentTextStyle: const TextStyle(color: CustomerColors.surface),
        behavior: SnackBarBehavior.floating,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      ),
    );
  }
}

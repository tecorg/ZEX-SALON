import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';

class ZexTheme {
  // Strict ZEX Luxury Color Palette
  static const Color background = Color(0xFF0B0B0B);
  static const Color surface = Color(0xFF1A1A1D);
  static const Color surfaceLight = Color(0xFF26262B);
  static const Color surfaceElevated = Color(0xFF2E2E33);
  static const Color text = Color(0xFFF5F2EB);
  static const Color textMuted = Color(0xFFB8AEA4);
  static const Color textDarkOnAccent = Color(0xFF0B0B0B);
  static const Color accent = Color(0xFFE65100);
  static const Color amberGlow = Color(0xFFFFB84D);
  static const Color borderColor = Color(0xFF2E2E33);
  static const Color danger = Color(0xFFA83224);

  // Status Colors
  static const Color statusAvailable = Color(0xFFB8AEA4);
  static const Color statusInService = Color(0xFFFFB84D);
  static const Color statusWaitingPayment = Color(0xFFE65100);

  // Box Shadows for Luxury Glow
  static List<BoxShadow> get accentGlow => [
    BoxShadow(
      color: accent.withOpacity(0.35),
      blurRadius: 18,
      spreadRadius: 2,
      offset: const Offset(0, 4),
    ),
  ];

  static List<BoxShadow> get amberSoftGlow => [
    BoxShadow(
      color: amberGlow.withOpacity(0.25),
      blurRadius: 14,
      spreadRadius: 1,
      offset: const Offset(0, 2),
    ),
  ];

  static List<BoxShadow> get cardElevation => [
    BoxShadow(
      color: Colors.black.withOpacity(0.4),
      blurRadius: 12,
      offset: const Offset(0, 6),
    ),
  ];

  static ThemeData get darkTheme {
    return ThemeData(
      brightness: Brightness.dark,
      scaffoldBackgroundColor: background,
      primaryColor: accent,
      colorScheme: const ColorScheme.dark(
        primary: accent,
        secondary: amberGlow,
        surface: surface,
        background: background,
        error: danger,
        onPrimary: textDarkOnAccent,
        onSecondary: textDarkOnAccent,
        onSurface: text,
        onBackground: text,
      ),
      fontFamily: GoogleFonts.kufam().fontFamily,
      appBarTheme: AppBarTheme(
        backgroundColor: surface,
        elevation: 0,
        centerTitle: true,
        titleTextStyle: GoogleFonts.kufam(
          fontSize: 18,
          fontWeight: FontWeight.bold,
          color: text,
        ),
        iconTheme: const IconThemeData(color: amberGlow),
      ),
      cardTheme: CardTheme(
        color: surface,
        elevation: 0,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(20),
          side: const BorderSide(color: borderColor, width: 1),
        ),
      ),
    );
  }
}

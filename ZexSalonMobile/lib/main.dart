import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:provider/provider.dart';
import 'core/theme/zex_theme.dart';
import 'providers/salon_provider.dart';
import 'screens/connection_screen.dart';
import 'screens/chairs_screen.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();
  runApp(
    MultiProvider(
      providers: [
        ChangeNotifierProvider(create: (_) => SalonProvider()..initialize()),
      ],
      child: const ZexSalonMobileApp(),
    ),
  );
}

class ZexSalonMobileApp extends StatelessWidget {
  const ZexSalonMobileApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'ZEX SALON Stylist',
      debugShowCheckedModeBanner: false,
      theme: ZexTheme.darkTheme,
      locale: const Locale('ar', 'EG'),
      supportedLocales: const [
        Locale('ar', 'EG'),
      ],
      localizationsDelegates: const [
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      home: Consumer<SalonProvider>(
        builder: (context, provider, _) {
          if (!provider.isInitialized) {
            return const Scaffold(
              backgroundColor: ZexTheme.background,
              body: Center(
                child: CircularProgressIndicator(color: ZexTheme.accent),
              ),
            );
          }

          if (provider.isConnected) {
            return const ChairsScreen();
          }

          return const ConnectionScreen();
        },
      ),
    );
  }
}

import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:flutter_animate/flutter_animate.dart';
import '../core/theme/zex_theme.dart';
import '../providers/salon_provider.dart';
import 'chairs_screen.dart';

class ConnectionScreen extends StatefulWidget {
  const ConnectionScreen({super.key});

  @override
  State<ConnectionScreen> createState() => _ConnectionScreenState();
}

class _ConnectionScreenState extends State<ConnectionScreen> {
  final TextEditingController _urlCtrl = TextEditingController();

  @override
  void initState() {
    super.initState();
    final provider = Provider.of<SalonProvider>(context, listen: false);
    _urlCtrl.text = provider.api.baseUrl;
  }

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<SalonProvider>();

    return Scaffold(
      backgroundColor: ZexTheme.background,
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 32),
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                // 1. ZEX Luxury Logo & Title
                Container(
                  width: 90,
                  height: 90,
                  decoration: BoxDecoration(
                    color: ZexTheme.surface,
                    shape: BoxShape.circle,
                    border: Border.all(color: ZexTheme.accent, width: 2),
                    boxShadow: ZexTheme.accentGlow,
                  ),
                  child: const Center(
                    child: Text(
                      'ZEX',
                      style: TextStyle(
                        color: ZexTheme.amberGlow,
                        fontSize: 26,
                        fontWeight: FontWeight.bold,
                        letterSpacing: 2,
                      ),
                    ),
                  ),
                ).animate().scale(duration: 400.ms, curve: Curves.easeOutBack),
                const SizedBox(height: 20),

                const Text(
                  'صالون ZEX - محطة المشغلين',
                  style: TextStyle(
                    color: ZexTheme.text,
                    fontSize: 22,
                    fontWeight: FontWeight.bold,
                  ),
                  textAlign: TextAlign.center,
                ).animate().fadeIn(delay: 200.ms),

                const SizedBox(height: 8),
                const Text(
                  'المزامنة اللحظية على الشبكة الداخلية / السيرفر مع الكاشير',
                  style: TextStyle(
                    color: ZexTheme.textMuted,
                    fontSize: 13,
                  ),
                  textAlign: TextAlign.center,
                ).animate().fadeIn(delay: 300.ms),

                const SizedBox(height: 36),

                // 2. Server URL Card
                Container(
                  padding: const EdgeInsets.all(20),
                  decoration: BoxDecoration(
                    color: ZexTheme.surface,
                    borderRadius: BorderRadius.circular(24),
                    border: Border.all(color: ZexTheme.borderColor, width: 1),
                    boxShadow: ZexTheme.cardElevation,
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      const Text(
                        'عنوان خادم الكاشير (IP / URL):',
                        style: TextStyle(
                          color: ZexTheme.amberGlow,
                          fontSize: 14,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                      const SizedBox(height: 12),

                      TextField(
                        controller: _urlCtrl,
                        style: const TextStyle(color: ZexTheme.text, fontSize: 15),
                        textDirection: TextDirection.ltr,
                        decoration: InputDecoration(
                          hintText: 'http://192.168.1.10:5050/api',
                          hintStyle: TextStyle(color: ZexTheme.textMuted.withOpacity(0.5)),
                          prefixIcon: const Icon(Icons.wifi, color: ZexTheme.accent),
                          filled: true,
                          fillColor: ZexTheme.surfaceLight,
                          contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 14),
                          border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(16),
                            borderSide: const BorderSide(color: ZexTheme.borderColor),
                          ),
                          focusedBorder: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(16),
                            borderSide: const BorderSide(color: ZexTheme.accent, width: 2),
                          ),
                        ),
                      ),
                      const SizedBox(height: 16),

                      // Quick IP Presets
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          _buildPresetChip('http://192.168.1.10:5050/api'),
                          _buildPresetChip('http://192.168.1.15:5050/api'),
                          _buildPresetChip('http://localhost:5050/api'),
                        ],
                      ),

                      if (provider.errorMessage.isNotEmpty) ...[
                        const SizedBox(height: 16),
                        Container(
                          padding: const EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: ZexTheme.danger.withOpacity(0.15),
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: ZexTheme.danger, width: 1),
                          ),
                          child: Text(
                            provider.errorMessage,
                            style: const TextStyle(color: ZexTheme.text, fontSize: 12),
                            textAlign: TextAlign.center,
                          ),
                        ),
                      ],

                      const SizedBox(height: 24),

                      // Connect Button
                      ElevatedButton(
                        onPressed: provider.isLoading ? null : _handleConnect,
                        style: ElevatedButton.styleFrom(
                          backgroundColor: ZexTheme.accent,
                          foregroundColor: ZexTheme.textDarkOnAccent,
                          padding: const EdgeInsets.symmetric(vertical: 16),
                          shape: RoundedRectangleBorder(
                            borderRadius: BorderRadius.circular(30),
                          ),
                          elevation: 6,
                          shadowColor: ZexTheme.accent.withOpacity(0.5),
                        ),
                        child: provider.isLoading
                            ? const SizedBox(
                                height: 22,
                                width: 22,
                                child: CircularProgressIndicator(
                                  strokeWidth: 2.5,
                                  valueColor: AlwaysStoppedAnimation<Color>(ZexTheme.textDarkOnAccent),
                                ),
                              )
                            : const Text(
                                'اتصال ومزامنة الكاشير',
                                style: TextStyle(
                                  fontSize: 16,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                      ),
                    ],
                  ),
                ).animate().slideY(begin: 0.1, duration: 400.ms, curve: Curves.easeOut),

                const SizedBox(height: 28),

                // Information Footer
                Row(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: const [
                    Icon(Icons.lock_outline, color: ZexTheme.textMuted, size: 16),
                    SizedBox(width: 6),
                    Text(
                      'اتصال آمن ومباشر عبر الشبكة الداخلية للصالون',
                      style: TextStyle(color: ZexTheme.textMuted, fontSize: 12),
                    ),
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Widget _buildPresetChip(String url) {
    return ActionChip(
      label: Text(
        url.replaceAll('http://', '').replaceAll('/api', ''),
        style: const TextStyle(color: ZexTheme.textMuted, fontSize: 11),
      ),
      backgroundColor: ZexTheme.surfaceLight,
      side: const BorderSide(color: ZexTheme.borderColor),
      onPressed: () {
        setState(() {
          _urlCtrl.text = url;
        });
      },
    );
  }

  Future<void> _handleConnect() async {
    final provider = context.read<SalonProvider>();
    final ok = await provider.updateServerUrl(_urlCtrl.text);
    if (ok && mounted) {
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(builder: (_) => const ChairsScreen()),
      );
    }
  }
}

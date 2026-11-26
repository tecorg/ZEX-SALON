import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../core/theme/zex_theme.dart';
import '../providers/salon_provider.dart';
import 'checkout_success_dialog.dart';

class SessionCartSheet extends StatelessWidget {
  const SessionCartSheet({super.key});

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<SalonProvider>();
    final session = provider.currentSession;
    final items = session?.items ?? [];

    return Container(
      height: MediaQuery.of(context).size.height * 0.78,
      decoration: const BoxDecoration(
        color: ZexTheme.surface,
        borderRadius: BorderRadius.vertical(top: Radius.circular(30)),
        border: Border(top: BorderSide(color: ZexTheme.accent, width: 2)),
      ),
      child: Column(
        children: [
          // Drag Handle
          const SizedBox(height: 12),
          Container(
            width: 48,
            height: 4,
            decoration: BoxDecoration(
              color: ZexTheme.borderColor,
              borderRadius: BorderRadius.circular(10),
            ),
          ),
          const SizedBox(height: 14),

          // Header
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 20),
            child: Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'فاتورة ${session?.chairName ?? "الكرسي"}',
                      style: const TextStyle(
                        color: ZexTheme.text,
                        fontSize: 18,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                    Text(
                      'العميل: ${session?.customerName ?? "عميل نقدي"} | المصفف: ${session?.employeeName ?? ""}',
                      style: const TextStyle(color: ZexTheme.textMuted, fontSize: 12),
                    ),
                  ],
                ),
                IconButton(
                  icon: const Icon(Icons.close, color: ZexTheme.textMuted),
                  onPressed: () => Navigator.pop(context),
                ),
              ],
            ),
          ),
          const Divider(color: ZexTheme.borderColor, height: 24),

          // Cart Items List
          Expanded(
            child: items.isEmpty
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: const [
                        Icon(Icons.shopping_cart_outlined, size: 48, color: ZexTheme.textMuted),
                        SizedBox(height: 12),
                        Text(
                          'السلة فارغة حالياً',
                          style: TextStyle(color: ZexTheme.textMuted, fontSize: 15),
                        ),
                      ],
                    ),
                  )
                : ListView.separated(
                    padding: const EdgeInsets.symmetric(horizontal: 16),
                    itemCount: items.length,
                    separatorBuilder: (_, __) => const SizedBox(height: 10),
                    itemBuilder: (context, index) {
                      final item = items[index];
                      return Container(
                        padding: const EdgeInsets.all(12),
                        decoration: BoxDecoration(
                          color: ZexTheme.surfaceLight,
                          borderRadius: BorderRadius.circular(16),
                          border: Border.all(color: ZexTheme.borderColor),
                        ),
                        child: Row(
                          children: [
                            // Title & Price
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    item.serviceName,
                                    style: const TextStyle(
                                      color: ZexTheme.text,
                                      fontSize: 14,
                                      fontWeight: FontWeight.bold,
                                    ),
                                  ),
                                  const SizedBox(height: 4),
                                  Text(
                                    '${item.price.toStringAsFixed(0)} ج.م',
                                    style: const TextStyle(color: ZexTheme.amberGlow, fontSize: 12),
                                  ),
                                  if (item.extras.isNotEmpty) ...[
                                    const SizedBox(height: 4),
                                    Text(
                                      'إضافات: ${item.extras.map((e) => e.extraName).join("، ")}',
                                      style: const TextStyle(color: ZexTheme.textMuted, fontSize: 11),
                                    ),
                                  ],
                                ],
                              ),
                            ),

                            // Quantity Stepper
                            Row(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                IconButton(
                                  icon: Icon(
                                    item.quantity == 1 ? Icons.delete_outline : Icons.remove,
                                    size: 18,
                                    color: item.quantity == 1 ? ZexTheme.danger : ZexTheme.text,
                                  ),
                                  onPressed: () {
                                    if (item.quantity == 1) {
                                      provider.removeItem(item.serviceId);
                                    } else {
                                      provider.updateItemQuantity(item.serviceId, -1);
                                    }
                                  },
                                ),
                                Text(
                                  '${item.quantity}',
                                  style: const TextStyle(
                                    color: ZexTheme.amberGlow,
                                    fontWeight: FontWeight.bold,
                                    fontSize: 15,
                                  ),
                                ),
                                IconButton(
                                  icon: const Icon(Icons.add, size: 18, color: ZexTheme.accent),
                                  onPressed: () => provider.updateItemQuantity(item.serviceId, 1),
                                ),
                              ],
                            ),

                            // Line Total
                            SizedBox(
                              width: 70,
                              child: Text(
                                '${item.lineTotal.toStringAsFixed(0)} ج.م',
                                style: const TextStyle(
                                  color: ZexTheme.text,
                                  fontSize: 14,
                                  fontWeight: FontWeight.bold,
                                ),
                                textAlign: TextAlign.end,
                              ),
                            ),
                          ],
                        ),
                      );
                    },
                  ),
          ),

          // Total and Send to Cashier Button
          Container(
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              color: ZexTheme.surfaceLight,
              border: const Border(top: BorderSide(color: ZexTheme.borderColor)),
            ),
            child: SafeArea(
              child: Column(
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      const Text(
                        'الإجمالي النهائي:',
                        style: TextStyle(color: ZexTheme.text, fontSize: 16, fontWeight: FontWeight.bold),
                      ),
                      Text(
                        '${provider.currentSessionTotal.toStringAsFixed(0)} ج.م',
                        style: const TextStyle(
                          color: ZexTheme.amberGlow,
                          fontSize: 22,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  ElevatedButton(
                    onPressed: items.isEmpty || provider.isLoading
                        ? null
                        : () async {
                            final success = await provider.sendToCashier();
                            if (success && context.mounted) {
                              Navigator.pop(context); // Close bottom sheet
                              showDialog(
                                context: context,
                                barrierDismissible: false,
                                builder: (_) => CheckoutSuccessDialog(
                                  chairName: session?.chairName ?? 'الكرسي',
                                  totalAmount: session?.totalAmount ?? 0.0,
                                ),
                              );
                            }
                          },
                    style: ElevatedButton.styleFrom(
                      backgroundColor: ZexTheme.accent,
                      foregroundColor: ZexTheme.textDarkOnAccent,
                      minimumSize: const Size.fromHeight(54),
                      shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(28),
                      ),
                      elevation: 6,
                      shadowColor: ZexTheme.accent.withOpacity(0.5),
                    ),
                    child: provider.isLoading
                        ? const CircularProgressIndicator(color: ZexTheme.textDarkOnAccent)
                        : Row(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: const [
                              Icon(Icons.send_rounded, size: 20),
                              SizedBox(width: 10),
                              Text(
                                'إرسال الفاتورة للكاشير للمحاسبة',
                                style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                              ),
                            ],
                          ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

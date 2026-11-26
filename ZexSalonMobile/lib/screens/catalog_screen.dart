import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:flutter_animate/flutter_animate.dart';
import '../core/theme/zex_theme.dart';
import '../models/chair_model.dart';
import '../models/service_model.dart';
import '../providers/salon_provider.dart';
import 'session_cart_sheet.dart';

class CatalogScreen extends StatefulWidget {
  final ChairModel chair;
  const CatalogScreen({super.key, required this.chair});

  @override
  State<CatalogScreen> createState() => _CatalogScreenState();
}

class _CatalogScreenState extends State<CatalogScreen> {
  int _selectedCategoryId = 0; // 0 = All
  String _searchQuery = '';

  @override
  Widget build(BuildContext context) {
    final provider = context.watch<SalonProvider>();

    // Collect all services or filter by category
    List<ServiceModel> displayedServices = [];
    if (_selectedCategoryId == 0) {
      for (var cat in provider.catalog) {
        displayedServices.addAll(cat.services);
      }
    } else {
      final matchedCat = provider.catalog.firstWhere(
        (c) => c.id == _selectedCategoryId,
        orElse: () => CategoryModel(id: 0, name: '', services: []),
      );
      displayedServices = matchedCat.services;
    }

    if (_searchQuery.trim().isNotEmpty) {
      displayedServices = displayedServices
          .where((s) => s.name.toLowerCase().contains(_searchQuery.toLowerCase()))
          .toList();
    }

    return Scaffold(
      backgroundColor: ZexTheme.background,
      appBar: AppBar(
        title: Column(
          children: [
            Text(
              widget.chair.name,
              style: const TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
            ),
            Text(
              'المشغل: ${provider.selectedEmployee?.name ?? "غير محدد"}',
              style: const TextStyle(fontSize: 11, color: ZexTheme.amberGlow),
            ),
          ],
        ),
        actions: [
          IconButton(
            icon: const Icon(Icons.shopping_cart_outlined, color: ZexTheme.amberGlow),
            onPressed: () => _openCartSheet(context),
          ),
        ],
      ),
      body: Column(
        children: [
          // 1. Search Box
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
            child: TextField(
              onChanged: (val) => setState(() => _searchQuery = val),
              style: const TextStyle(color: ZexTheme.text, fontSize: 14),
              decoration: InputDecoration(
                hintText: 'ابحث عن خدمة للزبون...',
                hintStyle: TextStyle(color: ZexTheme.textMuted.withOpacity(0.5), fontSize: 13),
                prefixIcon: const Icon(Icons.search, color: ZexTheme.amberGlow, size: 20),
                filled: true,
                fillColor: ZexTheme.surface,
                contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(25),
                  borderSide: const BorderSide(color: ZexTheme.borderColor),
                ),
                enabledBorder: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(25),
                  borderSide: const BorderSide(color: ZexTheme.borderColor),
                ),
                focusedBorder: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(25),
                  borderSide: const BorderSide(color: ZexTheme.accent, width: 1.5),
                ),
              ),
            ),
          ),

          // 2. Category Filter Pills
          SizedBox(
            height: 48,
            child: ListView(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.symmetric(horizontal: 12),
              children: [
                _buildCategoryPill(0, 'الكل'),
                ...provider.catalog.map((c) => _buildCategoryPill(c.id, c.name)),
              ],
            ),
          ),
          const SizedBox(height: 6),

          // 3. Services Grid
          Expanded(
            child: displayedServices.isEmpty
                ? Center(
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: const [
                        Icon(Icons.content_cut_outlined, size: 48, color: ZexTheme.textMuted),
                        SizedBox(height: 12),
                        Text(
                          'لا توجد خدمات مطابقة',
                          style: TextStyle(color: ZexTheme.textMuted, fontSize: 15),
                        ),
                      ],
                    ),
                  )
                : GridView.builder(
                    padding: const EdgeInsets.fromLTRB(16, 8, 16, 90),
                    gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                      crossAxisCount: 2,
                      childAspectRatio: 0.9,
                      crossAxisSpacing: 14,
                      mainAxisSpacing: 14,
                    ),
                    itemCount: displayedServices.length,
                    itemBuilder: (context, index) {
                      final srv = displayedServices[index];
                      return _buildServiceCard(context, srv, provider);
                    },
                  ),
          ),
        ],
      ),

      // 4. Floating Luxury Bottom Cart Bar
      bottomSheet: _buildBottomCartBar(context, provider),
    );
  }

  Widget _buildCategoryPill(int catId, String title) {
    final isSelected = _selectedCategoryId == catId;
    return Padding(
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 6),
      child: ChoiceChip(
        label: Text(
          title,
          style: TextStyle(
            color: isSelected ? ZexTheme.textDarkOnAccent : ZexTheme.text,
            fontWeight: isSelected ? FontWeight.bold : FontWeight.normal,
            fontSize: 12,
          ),
        ),
        selected: isSelected,
        selectedColor: ZexTheme.amberGlow,
        backgroundColor: ZexTheme.surface,
        side: BorderSide(
          color: isSelected ? ZexTheme.accent : ZexTheme.borderColor,
          width: 1,
        ),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
        onSelected: (val) {
          setState(() {
            _selectedCategoryId = catId;
          });
        },
      ),
    );
  }

  Widget _buildServiceCard(BuildContext context, ServiceModel service, SalonProvider provider) {
    // Check if item is already added in current session
    final sessionItems = provider.currentSession?.items ?? [];
    final existingItem = sessionItems.firstWhere(
      (i) => i.serviceId == service.id,
      orElse: () => SessionItemModel(
        id: 0,
        serviceId: 0,
        serviceName: '',
        price: 0,
        quantity: 0,
        lineTotal: 0,
        extras: [],
      ),
    );
    final inCartCount = existingItem.quantity;

    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: ZexTheme.surface,
        borderRadius: BorderRadius.circular(20),
        border: Border.all(
          color: inCartCount > 0 ? ZexTheme.accent : ZexTheme.borderColor,
          width: inCartCount > 0 ? 1.5 : 1,
        ),
        boxShadow: inCartCount > 0 ? ZexTheme.amberSoftGlow : ZexTheme.cardElevation,
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          // Service Name
          Text(
            service.name,
            style: const TextStyle(
              color: ZexTheme.text,
              fontSize: 15,
              fontWeight: FontWeight.bold,
            ),
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
          ),
          const SizedBox(height: 4),

          // Duration & Extras badge
          Row(
            children: [
              const Icon(Icons.access_time, size: 12, color: ZexTheme.textMuted),
              const SizedBox(width: 4),
              Text(
                '${service.durationMinutes} دقيقة',
                style: const TextStyle(color: ZexTheme.textMuted, fontSize: 11),
              ),
              if (service.extras.isNotEmpty) ...[
                const Spacer(),
                Container(
                  padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                  decoration: BoxDecoration(
                    color: ZexTheme.surfaceLight,
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Text(
                    '+${service.extras.length} إضافات',
                    style: const TextStyle(color: ZexTheme.amberGlow, fontSize: 10),
                  ),
                ),
              ],
            ],
          ),

          const Spacer(),

          // Price & Add / Quantity Buttons
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(
                '${service.price.toStringAsFixed(0)} ج.م',
                style: const TextStyle(
                  color: ZexTheme.amberGlow,
                  fontSize: 16,
                  fontWeight: FontWeight.bold,
                ),
              ),
              if (inCartCount > 0)
                Container(
                  decoration: BoxDecoration(
                    color: ZexTheme.surfaceLight,
                    borderRadius: BorderRadius.circular(16),
                    border: Border.all(color: ZexTheme.accent),
                  ),
                  child: Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      InkWell(
                        onTap: () => provider.updateItemQuantity(service.id, -1),
                        child: const Padding(
                          padding: EdgeInsets.all(4),
                          child: Icon(Icons.remove, size: 16, color: ZexTheme.text),
                        ),
                      ),
                      Padding(
                        padding: const EdgeInsets.symmetric(horizontal: 6),
                        child: Text(
                          '$inCartCount',
                          style: const TextStyle(
                            color: ZexTheme.amberGlow,
                            fontWeight: FontWeight.bold,
                            fontSize: 13,
                          ),
                        ),
                      ),
                      InkWell(
                        onTap: () => provider.addServiceToCurrentSession(service),
                        child: const Padding(
                          padding: EdgeInsets.all(4),
                          child: Icon(Icons.add, size: 16, color: ZexTheme.accent),
                        ),
                      ),
                    ],
                  ),
                )
              else
                ElevatedButton(
                  onPressed: () {
                    if (service.extras.isNotEmpty) {
                      _showExtrasDialog(context, service, provider);
                    } else {
                      provider.addServiceToCurrentSession(service);
                    }
                  },
                  style: ElevatedButton.styleFrom(
                    backgroundColor: ZexTheme.accent,
                    foregroundColor: ZexTheme.textDarkOnAccent,
                    padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(16),
                    ),
                    elevation: 0,
                  ),
                  child: const Text(
                    '+ إضافة',
                    style: TextStyle(fontSize: 12, fontWeight: FontWeight.bold),
                  ),
                ),
            ],
          ),
        ],
      ),
    );
  }

  void _showExtrasDialog(BuildContext context, ServiceModel service, SalonProvider provider) {
    final selectedExtras = <int>[];

    showModalBottomSheet(
      context: context,
      backgroundColor: ZexTheme.surface,
      shape: const RoundedRectangleBorder(
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
      ),
      builder: (ctx) {
        return StatefulBuilder(
          builder: (ctx, setModalState) {
            return Padding(
              padding: const EdgeInsets.all(20),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    'إضافات اختيارية لخدمة: ${service.name}',
                    style: const TextStyle(
                      color: ZexTheme.text,
                      fontSize: 16,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                  const SizedBox(height: 12),
                  ...service.extras.map((ex) {
                    final isChecked = selectedExtras.contains(ex.id);
                    return CheckboxListTile(
                      activeColor: ZexTheme.accent,
                      checkColor: ZexTheme.textDarkOnAccent,
                      title: Text(ex.name, style: const TextStyle(color: ZexTheme.text, fontSize: 14)),
                      subtitle: Text('${ex.price.toStringAsFixed(0)} ج.م', style: const TextStyle(color: ZexTheme.amberGlow, fontSize: 12)),
                      value: isChecked,
                      onChanged: (val) {
                        setModalState(() {
                          if (val == true) {
                            selectedExtras.add(ex.id);
                          } else {
                            selectedExtras.remove(ex.id);
                          }
                        });
                      },
                    );
                  }),
                  const SizedBox(height: 16),
                  ElevatedButton(
                    onPressed: () {
                      provider.addServiceToCurrentSession(service, extras: selectedExtras);
                      Navigator.pop(ctx);
                    },
                    style: ElevatedButton.styleFrom(
                      backgroundColor: ZexTheme.accent,
                      foregroundColor: ZexTheme.textDarkOnAccent,
                      padding: const EdgeInsets.symmetric(vertical: 14),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
                    ),
                    child: const Text('تأكيد وإضافة للجلسة', style: TextStyle(fontWeight: FontWeight.bold)),
                  ),
                ],
              ),
            );
          },
        );
      },
    );
  }

  Widget _buildBottomCartBar(BuildContext context, SalonProvider provider) {
    final totalItems = provider.totalItemsInCurrentSession;
    final totalAmount = provider.currentSessionTotal;

    if (totalItems == 0) return const SizedBox.shrink();

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
      decoration: BoxDecoration(
        color: ZexTheme.surface,
        border: const Border(top: BorderSide(color: ZexTheme.accent, width: 2)),
        boxShadow: ZexTheme.accentGlow,
      ),
      child: SafeArea(
        child: Row(
          children: [
            Column(
              mainAxisSize: MainAxisSize.min,
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  '$totalItems خدمات مضافة',
                  style: const TextStyle(color: ZexTheme.textMuted, fontSize: 12),
                ),
                Text(
                  '${totalAmount.toStringAsFixed(0)} ج.م',
                  style: const TextStyle(
                    color: ZexTheme.amberGlow,
                    fontSize: 20,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ],
            ),
            const Spacer(),
            ElevatedButton.icon(
              onPressed: () => _openCartSheet(context),
              icon: const Icon(Icons.arrow_upward, size: 18),
              label: const Text(
                'استعراض الفاتورة',
                style: TextStyle(fontWeight: FontWeight.bold, fontSize: 14),
              ),
              style: ElevatedButton.styleFrom(
                backgroundColor: ZexTheme.accent,
                foregroundColor: ZexTheme.textDarkOnAccent,
                padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
                shape: RoundedRectangleBorder(
                  borderRadius: BorderRadius.circular(25),
                ),
                elevation: 4,
              ),
            ),
          ],
        ),
      ),
    );
  }

  void _openCartSheet(BuildContext context) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (_) => const SessionCartSheet(),
    );
  }
}

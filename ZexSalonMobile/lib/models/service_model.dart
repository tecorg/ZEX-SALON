class ServiceExtraModel {
  final int id;
  final String name;
  final double price;

  ServiceExtraModel({
    required this.id,
    required this.name,
    required this.price,
  });

  factory ServiceExtraModel.fromJson(Map<String, dynamic> json) {
    return ServiceExtraModel(
      id: json['id'] ?? 0,
      name: json['name'] ?? '',
      price: (json['price'] as num?)?.toDouble() ?? 0.0,
    );
  }
}

class ServiceModel {
  final int id;
  final int categoryId;
  final String name;
  final double price;
  final int durationMinutes;
  final List<ServiceExtraModel> extras;

  ServiceModel({
    required this.id,
    required this.categoryId,
    required this.name,
    required this.price,
    required this.durationMinutes,
    required this.extras,
  });

  factory ServiceModel.fromJson(Map<String, dynamic> json) {
    final rawExtras = json['extras'] as List<dynamic>? ?? [];
    return ServiceModel(
      id: json['id'] ?? 0,
      categoryId: json['category_id'] ?? 0,
      name: json['name'] ?? '',
      price: (json['price'] as num?)?.toDouble() ?? 0.0,
      durationMinutes: json['duration_minutes'] ?? 30,
      extras: rawExtras.map((e) => ServiceExtraModel.fromJson(e)).toList(),
    );
  }
}

class CategoryModel {
  final int id;
  final String name;
  final String? iconName;
  final List<ServiceModel> services;

  CategoryModel({
    required this.id,
    required this.name,
    this.iconName,
    required this.services,
  });

  factory CategoryModel.fromJson(Map<String, dynamic> json) {
    final rawServices = json['services'] as List<dynamic>? ?? [];
    return CategoryModel(
      id: json['id'] ?? 0,
      name: json['name'] ?? '',
      iconName: json['icon_name'],
      services: rawServices.map((s) => ServiceModel.fromJson(s)).toList(),
    );
  }
}

import 'dart:convert';
import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';
import '../models/chair_model.dart';
import '../models/service_model.dart';
import '../models/session_model.dart';
import '../models/employee_model.dart';

class ApiService {
  static const String _keyBaseUrl = 'zex_api_base_url';
  static const String defaultLocalUrl = 'http://192.168.1.10:5050/api';

  String _baseUrl = defaultLocalUrl;
  String get baseUrl => _baseUrl;

  Future<void> init() async {
    final prefs = await SharedPreferences.getInstance();
    _baseUrl = prefs.getString(_keyBaseUrl) ?? defaultLocalUrl;
  }

  Future<void> setBaseUrl(String newUrl) async {
    var formatted = newUrl.trim();
    if (!formatted.startsWith('http://') && !formatted.startsWith('https://')) {
      formatted = 'http://$formatted';
    }
    if (!formatted.endsWith('/api')) {
      if (formatted.endsWith('/')) {
        formatted = '${formatted}api';
      } else {
        formatted = '$formatted/api';
      }
    }
    _baseUrl = formatted;
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_keyBaseUrl, _baseUrl);
  }

  // 1. Health check & status
  Future<bool> checkConnection() async {
    try {
      final res = await http.get(Uri.parse('$_baseUrl/status')).timeout(const Duration(seconds: 4));
      return res.statusCode == 200;
    } catch (_) {
      return false;
    }
  }

  // 2. Fetch Chairs
  Future<List<ChairModel>> getChairs() async {
    final res = await http.get(Uri.parse('$_baseUrl/chairs')).timeout(const Duration(seconds: 5));
    if (res.statusCode == 200) {
      final List<dynamic> data = jsonDecode(utf8.decode(res.bodyBytes));
      return data.map((json) => ChairModel.fromJson(json)).toList();
    }
    throw Exception('Failed to load chairs (status: ${res.statusCode})');
  }

  // 3. Fetch Catalog (Categories, Services, Extras)
  Future<List<CategoryModel>> getCatalog() async {
    final res = await http.get(Uri.parse('$_baseUrl/catalog')).timeout(const Duration(seconds: 6));
    if (res.statusCode == 200) {
      final List<dynamic> data = jsonDecode(utf8.decode(res.bodyBytes));
      return data.map((json) => CategoryModel.fromJson(json)).toList();
    }
    throw Exception('Failed to load catalog');
  }

  // 4. Fetch Active Employees
  Future<List<EmployeeModel>> getEmployees() async {
    final res = await http.get(Uri.parse('$_baseUrl/employees')).timeout(const Duration(seconds: 5));
    if (res.statusCode == 200) {
      final List<dynamic> data = jsonDecode(utf8.decode(res.bodyBytes));
      return data.map((json) => EmployeeModel.fromJson(json)).toList();
    }
    throw Exception('Failed to load employees');
  }

  // 5. Get Session Details for Chair
  Future<ChairSessionDetailsModel> getSession(int chairId) async {
    final res = await http.get(Uri.parse('$_baseUrl/session?chairId=$chairId')).timeout(const Duration(seconds: 5));
    if (res.statusCode == 200) {
      final Map<String, dynamic> data = jsonDecode(utf8.decode(res.bodyBytes));
      return ChairSessionDetailsModel.fromJson(data);
    }
    throw Exception('Failed to load chair session');
  }

  // 6. Start a Session on a Chair
  Future<int> startSession(int chairId, int employeeId, String customerName) async {
    final res = await http.post(
      Uri.parse('$_baseUrl/session/start'),
      headers: {'Content-Type': 'application/json; charset=utf-8'},
      body: jsonEncode({
        'chairId': chairId,
        'employeeId': employeeId,
        'customerName': customerName,
      }),
    ).timeout(const Duration(seconds: 5));

    if (res.statusCode == 200) {
      final data = jsonDecode(utf8.decode(res.bodyBytes));
      return data['sessionId'] ?? 0;
    }
    throw Exception('Failed to start session');
  }

  // 7. Add Service / Extras to Chair
  Future<double> addServiceItem({
    required int chairId,
    required int serviceId,
    required int employeeId,
    List<int> extras = const [],
  }) async {
    final res = await http.post(
      Uri.parse('$_baseUrl/session/add-item'),
      headers: {'Content-Type': 'application/json; charset=utf-8'},
      body: jsonEncode({
        'chairId': chairId,
        'serviceId': serviceId,
        'employeeId': employeeId,
        'extras': extras,
      }),
    ).timeout(const Duration(seconds: 5));

    if (res.statusCode == 200) {
      final data = jsonDecode(utf8.decode(res.bodyBytes));
      return (data['totalAmount'] as num?)?.toDouble() ?? 0.0;
    }
    throw Exception('Failed to add service item');
  }

  // 8. Update Quantity (+1 or -1)
  Future<double> updateQuantity(int chairId, int serviceId, int delta) async {
    final res = await http.post(
      Uri.parse('$_baseUrl/session/update-quantity'),
      headers: {'Content-Type': 'application/json; charset=utf-8'},
      body: jsonEncode({
        'chairId': chairId,
        'serviceId': serviceId,
        'delta': delta,
      }),
    ).timeout(const Duration(seconds: 5));

    if (res.statusCode == 200) {
      final data = jsonDecode(utf8.decode(res.bodyBytes));
      return (data['totalAmount'] as num?)?.toDouble() ?? 0.0;
    }
    throw Exception('Failed to update quantity');
  }

  // 9. Remove Item from Session
  Future<void> removeItem(int chairId, int serviceId) async {
    final res = await http.post(
      Uri.parse('$_baseUrl/session/remove-item'),
      headers: {'Content-Type': 'application/json; charset=utf-8'},
      body: jsonEncode({
        'chairId': chairId,
        'serviceId': serviceId,
      }),
    ).timeout(const Duration(seconds: 5));

    if (res.statusCode != 200) {
      throw Exception('Failed to remove item');
    }
  }

  // 10. Checkout Request (Sends invoice to Cashier & changes status to WAITING_PAYMENT)
  Future<double> checkout(int chairId) async {
    final res = await http.post(
      Uri.parse('$_baseUrl/session/checkout'),
      headers: {'Content-Type': 'application/json; charset=utf-8'},
      body: jsonEncode({
        'chairId': chairId,
      }),
    ).timeout(const Duration(seconds: 5));

    if (res.statusCode == 200) {
      final data = jsonDecode(utf8.decode(res.bodyBytes));
      return (data['totalAmount'] as num?)?.toDouble() ?? 0.0;
    }
    throw Exception('Failed to checkout');
  }
}

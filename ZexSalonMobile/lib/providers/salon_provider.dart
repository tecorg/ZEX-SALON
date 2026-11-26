import 'dart:async';
import 'package:flutter/foundation.dart';
import '../models/chair_model.dart';
import '../models/service_model.dart';
import '../models/session_model.dart';
import '../models/employee_model.dart';
import '../services/api_service.dart';

class SalonProvider with ChangeNotifier {
  final ApiService api = ApiService();

  bool _isInitialized = false;
  bool _isConnected = false;
  bool _isLoading = false;
  String _errorMessage = '';

  List<ChairModel> _chairs = [];
  List<CategoryModel> _catalog = [];
  List<EmployeeModel> _employees = [];

  ChairModel? _selectedChair;
  EmployeeModel? _selectedEmployee;
  ChairSessionDetailsModel? _currentSession;

  Timer? _syncTimer;

  bool get isInitialized => _isInitialized;
  bool get isConnected => _isConnected;
  bool get isLoading => _isLoading;
  String get errorMessage => _errorMessage;

  List<ChairModel> get chairs => _chairs;
  List<CategoryModel> get catalog => _catalog;
  List<EmployeeModel> get employees => _employees;

  ChairModel? get selectedChair => _selectedChair;
  EmployeeModel? get selectedEmployee => _selectedEmployee;
  ChairSessionDetailsModel? get currentSession => _currentSession;

  int get totalItemsInCurrentSession {
    if (_currentSession == null || _currentSession!.items.isEmpty) return 0;
    return _currentSession!.items.fold(0, (sum, itm) => sum + itm.quantity);
  }

  double get currentSessionTotal => _currentSession?.totalAmount ?? 0.0;

  Future<void> initialize() async {
    _isLoading = true;
    notifyListeners();

    await api.init();
    _isConnected = await api.checkConnection();

    if (_isConnected) {
      await refreshAllData();
      _startBackgroundSync();
    }

    _isInitialized = true;
    _isLoading = false;
    notifyListeners();
  }

  Future<bool> updateServerUrl(String newUrl) async {
    _isLoading = true;
    _errorMessage = '';
    notifyListeners();

    await api.setBaseUrl(newUrl);
    _isConnected = await api.checkConnection();

    if (_isConnected) {
      await refreshAllData();
      _startBackgroundSync();
    } else {
      _errorMessage = 'تعذر الاتصال بعنوان الخادم المحدد. تأكد من عمل برنامج الكاشير واتصالك بنفس الشبكة.';
    }

    _isLoading = false;
    notifyListeners();
    return _isConnected;
  }

  void _startBackgroundSync() {
    _syncTimer?.cancel();
    _syncTimer = Timer.periodic(const Duration(seconds: 4), (_) async {
      if (_isConnected) {
        try {
          final updatedChairs = await api.getChairs();
          _chairs = updatedChairs;

          if (_selectedChair != null) {
            final updatedSession = await api.getSession(_selectedChair!.id);
            _currentSession = updatedSession;
          }
          notifyListeners();
        } catch (_) {}
      }
    });
  }

  Future<void> refreshAllData() async {
    try {
      final results = await Future.wait([
        api.getChairs(),
        api.getCatalog(),
        api.getEmployees(),
      ]);

      _chairs = results[0] as List<ChairModel>;
      _catalog = results[1] as List<CategoryModel>;
      _employees = results[2] as List<EmployeeModel>;

      if (_selectedEmployee == null && _employees.isNotEmpty) {
        _selectedEmployee = _employees.first;
      }
      _errorMessage = '';
    } catch (e) {
      _errorMessage = e.toString();
    }
    notifyListeners();
  }

  void selectEmployee(EmployeeModel emp) {
    _selectedEmployee = emp;
    notifyListeners();
  }

  Future<void> selectChair(ChairModel chair) async {
    _selectedChair = chair;
    _isLoading = true;
    notifyListeners();

    try {
      _currentSession = await api.getSession(chair.id);
    } catch (e) {
      _errorMessage = e.toString();
    }

    _isLoading = false;
    notifyListeners();
  }

  Future<void> addServiceToCurrentSession(ServiceModel service, {List<int> extras = const []}) async {
    if (_selectedChair == null) return;
    final empId = _selectedEmployee?.id ?? 1;

    try {
      await api.addServiceItem(
        chairId: _selectedChair!.id,
        serviceId: service.id,
        employeeId: empId,
        extras: extras,
      );

      // Refresh session
      _currentSession = await api.getSession(_selectedChair!.id);
      _chairs = await api.getChairs();
      notifyListeners();
    } catch (e) {
      _errorMessage = e.toString();
      notifyListeners();
    }
  }

  Future<void> updateItemQuantity(int serviceId, int delta) async {
    if (_selectedChair == null) return;

    try {
      await api.updateQuantity(_selectedChair!.id, serviceId, delta);
      _currentSession = await api.getSession(_selectedChair!.id);
      _chairs = await api.getChairs();
      notifyListeners();
    } catch (e) {
      _errorMessage = e.toString();
      notifyListeners();
    }
  }

  Future<void> removeItem(int serviceId) async {
    if (_selectedChair == null) return;

    try {
      await api.removeItem(_selectedChair!.id, serviceId);
      _currentSession = await api.getSession(_selectedChair!.id);
      _chairs = await api.getChairs();
      notifyListeners();
    } catch (e) {
      _errorMessage = e.toString();
      notifyListeners();
    }
  }

  Future<bool> sendToCashier() async {
    if (_selectedChair == null) return false;
    _isLoading = true;
    notifyListeners();

    try {
      await api.checkout(_selectedChair!.id);
      _currentSession = await api.getSession(_selectedChair!.id);
      _chairs = await api.getChairs();
      _isLoading = false;
      notifyListeners();
      return true;
    } catch (e) {
      _errorMessage = e.toString();
      _isLoading = false;
      notifyListeners();
      return false;
    }
  }

  @override
  void dispose() {
    _syncTimer?.cancel();
    super.dispose();
  }
}

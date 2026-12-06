Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Net
Imports System.Net.NetworkInformation
Imports System.Net.Sockets
Imports System.Text
Imports System.Threading
Imports System.Web.Script.Serialization
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Models

Namespace SalonPOS.Server

    ''' <summary>
    ''' Ultra-fast, zero-elevation embedded HTTP REST API & Real-time Synchronization Server for ZEX SALON Mobile Stylist Station.
    ''' Listens on port 5050 on IPAddress.Any (0.0.0.0) without requiring Administrator privileges or URL ACL registrations.
    ''' </summary>
    Public Class ZexApiServer

        Private Shared _tcpListener As TcpListener
        Private Shared _isRunning As Boolean = False
        Private Shared _listenThread As Thread
        Private Shared ReadOnly _json As New JavaScriptSerializer()

        ' Repositories
        Private Shared ReadOnly _chairRepo As New ChairRepository()
        Private Shared ReadOnly _serviceRepo As New ServiceRepository()
        Private Shared ReadOnly _sessionRepo As New SessionRepository()
        Private Shared ReadOnly _empRepo As New EmployeeHRRepository()

        ' Desktop UI Notification Events
        Public Shared Event SessionUpdated(chairId As Integer, sessionId As Integer, action As String)
        Public Shared Event CheckoutRequested(chairId As Integer, chairName As String, total As Double, customerName As String)

        Public Shared ReadOnly Property IsRunning As Boolean
            Get
                Return _isRunning
            End Get
        End Property

        Public Shared Property Port As Integer = 5050

        ''' <summary>
        ''' Discovers all local IPv4 network addresses of this machine.
        ''' </summary>
        Public Shared Function GetLocalIpAddresses() As List(Of String)
            Dim ips As New List(Of String)()
            Try
                For Each netInterface In NetworkInterface.GetAllNetworkInterfaces()
                    If netInterface.OperationalStatus = OperationalStatus.Up AndAlso
                       netInterface.NetworkInterfaceType <> NetworkInterfaceType.Loopback Then
                        Dim ipProps = netInterface.GetIPProperties()
                        For Each addr In ipProps.UnicastAddresses
                            If addr.Address.AddressFamily = AddressFamily.InterNetwork Then
                                Dim ipStr = addr.Address.ToString()
                                If Not ipStr.StartsWith("127.") AndAlso Not ipStr.StartsWith("169.254.") Then
                                    ips.Add(ipStr)
                                End If
                            End If
                        Next
                    End If
                Next
            Catch
            End Try
            If ips.Count = 0 Then ips.Add("127.0.0.1")
            Return ips
        End Function

        ''' <summary>
        ''' Starts the embedded API server on a background thread.
        ''' </summary>
        Public Shared Sub StartServer(Optional listenPort As Integer = 5050)
            If _isRunning Then Return
            Port = listenPort

            _listenThread = New Thread(AddressOf ListenLoop) With {
                .IsBackground = True,
                .Name = "ZexApiServerTcpThread"
            }
            _listenThread.Start()
        End Sub

        ''' <summary>
        ''' Stops the server gracefully.
        ''' </summary>
        Public Shared Sub StopServer()
            _isRunning = False
            Try
                If _tcpListener IsNot Nothing Then
                    _tcpListener.Stop()
                End If
            Catch
            End Try
        End Sub

        Private Shared Sub ListenLoop()
            Try
                _tcpListener = New TcpListener(IPAddress.Any, Port)
                _tcpListener.Start()
                _isRunning = True

                While _isRunning
                    Dim client = _tcpListener.AcceptTcpClient()
                    ThreadPool.QueueUserWorkItem(Sub() HandleClient(client))
                End While
            Catch
                _isRunning = False
            End Try
        End Sub

        Private Shared Sub HandleClient(client As TcpClient)
            Using client
                Try
                    Dim stream = client.GetStream()
                    stream.ReadTimeout = 4000
                    stream.WriteTimeout = 4000

                    Dim rawRequest = ReadRawHttpRequest(stream)
                    If String.IsNullOrEmpty(rawRequest) Then Return

                    Dim lines = rawRequest.Split(New String() {vbCrLf, vbLf}, StringSplitOptions.None)
                    If lines.Length = 0 Then Return

                    Dim requestLine = lines(0).Split(" "c)
                    If requestLine.Length < 2 Then Return

                    Dim method = requestLine(0).Trim().ToUpperInvariant()
                    Dim rawUrl = requestLine(1).Trim()

                    ' Extract Path and QueryString
                    Dim urlPath = rawUrl
                    Dim queryString As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)

                    Dim qIdx = rawUrl.IndexOf("?"c)
                    If qIdx >= 0 Then
                        urlPath = rawUrl.Substring(0, qIdx)
                        Dim qStr = rawUrl.Substring(qIdx + 1)
                        For Each pair In qStr.Split("&"c)
                            Dim kv = pair.Split("="c)
                            If kv.Length = 2 Then
                                queryString(Uri.UnescapeDataString(kv(0))) = Uri.UnescapeDataString(kv(1))
                            ElseIf kv.Length = 1 Then
                                queryString(Uri.UnescapeDataString(kv(0))) = ""
                            End If
                        Next
                    End If

                    urlPath = urlPath.ToLowerInvariant().TrimEnd("/"c)

                    ' Extract Headers & Body
                    Dim headers As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
                    Dim bodyStartIndex As Integer = -1

                    For i As Integer = 1 To lines.Length - 1
                        Dim line = lines(i)
                        If String.IsNullOrEmpty(line) Then
                            bodyStartIndex = i + 1
                            Exit For
                        End If
                        Dim colonIdx = line.IndexOf(":"c)
                        If colonIdx > 0 Then
                            Dim hName = line.Substring(0, colonIdx).Trim()
                            Dim hVal = line.Substring(colonIdx + 1).Trim()
                            headers(hName) = hVal
                        End If
                    Next

                    Dim bodyContent As String = ""
                    If bodyStartIndex > 0 AndAlso bodyStartIndex < lines.Length Then
                        Dim sbBody As New StringBuilder()
                        For i As Integer = bodyStartIndex To lines.Length - 1
                            sbBody.AppendLine(lines(i))
                        Next
                        bodyContent = sbBody.ToString().TrimEnd()
                    End If

                    ' 1. Handle CORS Preflight
                    If method = "OPTIONS" Then
                        SendHttpResponse(stream, 200, "OK", "{}")
                        Return
                    End If

                    ' 2. Route Dispatcher
                    Select Case urlPath
                        Case "/api/status", "/api", ""
                            Dim ips = GetLocalIpAddresses()
                            Dim statusData = New With {
                                .salon = "ZEX SALON",
                                .version = "2.0.0",
                                .status = "ONLINE",
                                .port = Port,
                                .local_ips = ips,
                                .timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                            }
                            SendHttpResponse(stream, 200, "OK", _json.Serialize(statusData))

                        Case "/api/chairs"
                            Dim chairsJson = ProcessGetChairs()
                            SendHttpResponse(stream, 200, "OK", chairsJson)

                        Case "/api/catalog", "/api/services"
                            Dim catalogJson = ProcessGetCatalog()
                            SendHttpResponse(stream, 200, "OK", catalogJson)

                        Case "/api/employees"
                            Dim empJson = ProcessGetEmployees()
                            SendHttpResponse(stream, 200, "OK", empJson)

                        Case "/api/invoices"
                            Dim empId As Integer = 0
                            If queryString.ContainsKey("employeeId") Then Integer.TryParse(queryString("employeeId"), empId)
                            Dim invJson = ProcessGetInvoices(empId)
                            SendHttpResponse(stream, 200, "OK", invJson)

                        Case "/api/auth/login"
                            If method = "POST" Then
                                Dim loginJson = ProcessLogin(bodyContent)
                                SendHttpResponse(stream, 200, "OK", loginJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case "/api/session"
                            Dim chairId As Integer = 0
                            If queryString.ContainsKey("chairId") AndAlso Integer.TryParse(queryString("chairId"), chairId) Then
                                Dim empId As Integer = 0
                                If queryString.ContainsKey("employeeId") Then Integer.TryParse(queryString("employeeId"), empId)
                                Dim sessionJson = ProcessGetSession(chairId, empId)
                                SendHttpResponse(stream, 200, "OK", sessionJson)
                            Else
                                SendHttpResponse(stream, 400, "Bad Request", _json.Serialize(New With {.error = "Valid chairId query parameter is required"}))
                            End If

                        Case "/api/session/start"
                            If method = "POST" Then
                                Dim resJson = ProcessStartSession(bodyContent)
                                SendHttpResponse(stream, 200, "OK", resJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case "/api/session/add-item"
                            If method = "POST" Then
                                Dim resJson = ProcessAddItem(bodyContent)
                                SendHttpResponse(stream, 200, "OK", resJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case "/api/session/update-quantity"
                            If method = "POST" Then
                                Dim resJson = ProcessUpdateQuantity(bodyContent)
                                SendHttpResponse(stream, 200, "OK", resJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case "/api/session/remove-item"
                            If method = "POST" Then
                                Dim resJson = ProcessRemoveItem(bodyContent)
                                SendHttpResponse(stream, 200, "OK", resJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case "/api/session/checkout"
                            If method = "POST" Then
                                Dim resJson = ProcessCheckout(bodyContent)
                                SendHttpResponse(stream, 200, "OK", resJson)
                            Else
                                SendHttpResponse(stream, 405, "Method Not Allowed", "{}")
                            End If

                        Case Else
                            SendHttpResponse(stream, 404, "Not Found", _json.Serialize(New With {.error = "Endpoint not found"}))
                    End Select

                Catch
                End Try
            End Using
        End Sub

        ' =========================================================================
        ' BUSINESS LOGIC DISPATCHERS
        ' =========================================================================

        Private Shared Function ProcessGetChairs() As String
            Dim chairs = _chairRepo.GetAllChairs()
            Dim chairList As New List(Of Object)()

            For Each ch In chairs
                Dim sess = _sessionRepo.GetSessionByChairId(ch.Id)
                Dim statusStr As String = "AVAILABLE"
                Dim total As Double = 0.0
                Dim empName As String = ""
                Dim custName As String = ""
                Dim sessId As Integer = 0
                Dim itemsCount As Integer = 0

                If sess IsNot Nothing Then
                    statusStr = If(sess.Status = ChairStatus.WAITING_PAYMENT, "WAITING_PAYMENT", "BUSY")
                    total = sess.TotalAmount
                    empName = sess.EmployeeName
                    custName = sess.CustomerName
                    sessId = sess.Id
                    itemsCount = If(sess.Items IsNot Nothing, sess.Items.Count, 0)
                End If

                chairList.Add(New With {
                    .id = ch.Id,
                    .name = ch.Name,
                    .chair_number = ch.ChairNumber,
                    .is_active = ch.IsActive,
                    .status = statusStr,
                    .session_id = sessId,
                    .[operator] = empName,
                    .employee_name = empName,
                    .customer_name = custName,
                    .total = total,
                    .total_amount = total,
                    .items_count = itemsCount
                })
            Next

            Return _json.Serialize(New With {
                .success = True,
                .chairs = chairList
            })
        End Function

        Private Shared Function ProcessGetCatalog() As String
            Dim categories = _serviceRepo.GetCategories()
            Dim services = _serviceRepo.GetServices()
            Dim resultCategories As New List(Of Object)()
            Dim flatServices As New List(Of Object)()

            For Each srv In services
                Dim extraList As New List(Of Object)()
                If srv.Extras IsNot Nothing Then
                    For Each ex In srv.Extras
                        extraList.Add(New With {
                            .id = ex.Id,
                            .name = ex.Name,
                            .price = ex.Price
                        })
                    Next
                End If

                flatServices.Add(New With {
                    .id = srv.Id,
                    .category_id = srv.CategoryId,
                    .name = srv.Name,
                    .price = srv.Price,
                    .duration_minutes = srv.DurationMinutes,
                    .extras = extraList
                })
            Next

            For Each cat In categories
                Dim catServices As New List(Of Object)()
                Dim matchedServices = services.FindAll(Function(s) s.CategoryId = cat.Id)

                For Each srv In matchedServices
                    Dim extraList As New List(Of Object)()
                    If srv.Extras IsNot Nothing Then
                        For Each ex In srv.Extras
                            extraList.Add(New With {
                                .id = ex.Id,
                                .name = ex.Name,
                                .price = ex.Price
                            })
                        Next
                    End If

                    catServices.Add(New With {
                        .id = srv.Id,
                        .category_id = srv.CategoryId,
                        .name = srv.Name,
                        .price = srv.Price,
                        .duration_minutes = srv.DurationMinutes,
                        .extras = extraList
                    })
                Next

                resultCategories.Add(New With {
                    .id = cat.Id,
                    .name = cat.Name,
                    .icon_name = cat.IconName,
                    .services = catServices
                })
            Next

            Return _json.Serialize(New With {
                .success = True,
                .categories = resultCategories,
                .services = flatServices
            })
        End Function

        Private Shared Function ProcessGetEmployees() As String
            Dim emps = _empRepo.GetAllEmployees(activeOnly:=True)
            Dim empList As New List(Of Object)()

            For Each emp In emps
                empList.Add(New With {
                    .id = emp.Id,
                    .name = emp.Name,
                    .phone = emp.Phone,
                    .job_title = emp.JobTitle,
                    .commission_rate = emp.CommissionRate
                })
            Next

            Return _json.Serialize(New With {
                .success = True,
                .employees = empList
            })
        End Function

        Private Shared Function ProcessGetInvoices(Optional employeeId As Integer = 0) As String
            Dim activeInvoices As New List(Of Object)()
            Dim chairs = _chairRepo.GetAllChairs()

            For Each ch In chairs
                Dim sess = _sessionRepo.GetSessionByChairId(ch.Id)
                If sess IsNot Nothing AndAlso sess.Items IsNot Nothing AndAlso sess.Items.Count > 0 Then
                    Dim itemsList As New List(Of Object)()
                    Dim empTotal As Double = 0.0

                    For Each itm In sess.Items
                        Dim itmEmpId = If(itm.EmployeeId.HasValue, itm.EmployeeId.Value, sess.EmployeeId)
                        ' Only show this employee's items when employeeId > 0; cashier (0) sees all
                        If employeeId = 0 OrElse itmEmpId = employeeId Then
                            Dim empName = itm.EmployeeName
                            If String.IsNullOrWhiteSpace(empName) AndAlso itmEmpId > 0 Then
                                Dim e = _empRepo.GetEmployeeById(itmEmpId)
                                If e IsNot Nothing Then empName = e.Name
                            End If

                            itemsList.Add(New With {
                                .id = itm.Id,
                                .service_id = itm.ServiceId,
                                .serviceId = itm.ServiceId,
                                .service_name = itm.ServiceName,
                                .serviceName = itm.ServiceName,
                                .name = itm.ServiceName,
                                .price = itm.Price,
                                .quantity = itm.Quantity,
                                .line_total = itm.LineTotal,
                                .employee_id = itmEmpId,
                                .employeeId = itmEmpId,
                                .employee_name = empName,
                                .employeeName = empName,
                                .stylistName = empName
                            })
                            empTotal += itm.LineTotal
                        End If
                    Next

                    If itemsList.Count > 0 Then
                        Dim isLocked As Boolean = (sess.Status = ChairStatus.WAITING_PAYMENT)
                        activeInvoices.Add(New With {
                            .chair_id = ch.Id,
                            .chair_name = ch.Name,
                            .session_id = sess.Id,
                            .status = If(isLocked, "WAITING_PAYMENT", "BUSY"),
                            .status_arabic = If(isLocked, "بانتظار المحاسبة (مؤكدة ومقفلة)", "قيد الخدمة"),
                            .is_locked = isLocked,
                            .employee_name = If(employeeId > 0 AndAlso _empRepo.GetEmployeeById(employeeId) IsNot Nothing, _empRepo.GetEmployeeById(employeeId).Name, sess.EmployeeName),
                            .customer_name = sess.CustomerName,
                            .total_amount = If(employeeId > 0, empTotal, sess.TotalAmount),
                            .chair_total = sess.TotalAmount,
                            .started_at = sess.StartedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                            .items_count = itemsList.Count,
                            .items = itemsList
                        })
                    End If
                End If
            Next

            Return _json.Serialize(New With {
                .success = True,
                .invoices = activeInvoices
            })
        End Function

        Private Shared Function ProcessGetSession(chairId As Integer, Optional employeeId As Integer = 0) As String
            Dim sess = _sessionRepo.GetSessionByChairId(chairId)
            If sess Is Nothing Then
                Return _json.Serialize(New With {
                    .has_active_session = False,
                    .chair_id = chairId
                })
            End If

            Dim itemsList As New List(Of Object)()
            Dim stylistTotal As Double = 0.0
            Dim isLocked As Boolean = (sess.Status = ChairStatus.WAITING_PAYMENT)

            If sess.Items IsNot Nothing Then
                For Each itm In sess.Items
                    Dim itmEmpId = If(itm.EmployeeId.HasValue, itm.EmployeeId.Value, sess.EmployeeId)
                    ' Stylist ONLY sees their own items; colleague items are hidden until switched! Cashier sees all.
                    If employeeId = 0 OrElse itmEmpId = employeeId Then
                        Dim exList As New List(Of Object)()
                        If itm.Extras IsNot Nothing Then
                            For Each ex In itm.Extras
                                exList.Add(New With {
                                    .id = ex.Id,
                                    .extra_id = ex.ExtraId,
                                    .extra_name = ex.ExtraName,
                                    .price = ex.Price
                                })
                            Next
                        End If

                        Dim empName = itm.EmployeeName
                        If String.IsNullOrWhiteSpace(empName) AndAlso itmEmpId > 0 Then
                            Dim e = _empRepo.GetEmployeeById(itmEmpId)
                            If e IsNot Nothing Then empName = e.Name
                        End If

                        itemsList.Add(New With {
                            .id = itm.Id,
                            .service_id = itm.ServiceId,
                            .serviceId = itm.ServiceId,
                            .service_name = itm.ServiceName,
                            .serviceName = itm.ServiceName,
                            .name = itm.ServiceName,
                            .price = itm.Price,
                            .quantity = itm.Quantity,
                            .line_total = itm.LineTotal,
                            .employee_id = itmEmpId,
                            .employeeId = itmEmpId,
                            .employee_name = empName,
                            .employeeName = empName,
                            .stylistName = empName,
                            .extras = exList
                        })
                        stylistTotal += itm.LineTotal
                    End If
                Next
            End If

            Return _json.Serialize(New With {
                .has_active_session = True,
                .id = sess.Id,
                .chair_id = sess.ChairId,
                .chair_name = sess.ChairName,
                .employee_id = sess.EmployeeId,
                .employee_name = sess.EmployeeName,
                .customer_id = sess.CustomerId,
                .customer_name = sess.CustomerName,
                .status = If(isLocked, "WAITING_PAYMENT", "IN_SERVICE"),
                .is_locked = isLocked,
                .started_at = sess.StartedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                .total_amount = If(employeeId > 0, stylistTotal, sess.TotalAmount),
                .chair_total = sess.TotalAmount,
                .items = itemsList
            })
        End Function

        Private Shared Function ProcessStartSession(bodyContent As String) As String
            Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
            Dim chairId As Integer = Convert.ToInt32(data("chairId"))
            Dim employeeId As Integer = If(data.ContainsKey("employeeId"), Convert.ToInt32(data("employeeId")), 1)
            Dim custName As String = If(data.ContainsKey("customerName") AndAlso data("customerName") IsNot Nothing, data("customerName").ToString(), "عميل نقدي")

            Dim existing = _sessionRepo.GetSessionByChairId(chairId)
            If existing IsNot Nothing Then
                Return _json.Serialize(New With {.success = True, .sessionId = existing.Id})
            End If

            Dim newSessId = _sessionRepo.CreateSession(chairId, employeeId, Nothing)
            Dim sessionObj = _sessionRepo.GetSessionById(newSessId)
            If sessionObj IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(custName) AndAlso custName <> "عميل نقدي" Then
                sessionObj.CustomerName = custName
                _sessionRepo.SaveSessionCart(sessionObj)
            End If

            RaiseEvent SessionUpdated(chairId, newSessId, "START")
            Return _json.Serialize(New With {.success = True, .sessionId = newSessId})
        End Function

        Private Shared Function ProcessAddItem(bodyContent As String) As String
            Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
            Dim chairId As Integer = Convert.ToInt32(data("chairId"))
            Dim serviceId As Integer = Convert.ToInt32(data("serviceId"))
            Dim employeeId As Integer = If(data.ContainsKey("employeeId"), Convert.ToInt32(data("employeeId")), 1)

            Dim sess = _sessionRepo.GetSessionByChairId(chairId)
            If sess IsNot Nothing AndAlso sess.Status = ChairStatus.WAITING_PAYMENT Then
                Return _json.Serialize(New With {
                    .success = False,
                    .error = "تم تأكيد الفاتورة وإرسالها للكاشير، الفاتورة مقفلة للتعديل ولا يمكن إضافة خدمات جديدة إلا بواسطة الكاشير"
                })
            End If

            If sess Is Nothing Then
                Dim newId = _sessionRepo.CreateSession(chairId, employeeId, Nothing)
                sess = _sessionRepo.GetSessionById(newId)
            End If

            Dim allServices = _serviceRepo.GetServices()
            Dim srv = allServices.Find(Function(s) s.Id = serviceId)
            If srv Is Nothing Then
                Return _json.Serialize(New With {.error = "Service not found"})
            End If

            ' Each employee owns their item line so they don't overwrite each other's services
            Dim existingItem = sess.Items.Find(Function(i) i.ServiceId = serviceId AndAlso (i.EmployeeId = employeeId OrElse (Not i.EmployeeId.HasValue AndAlso sess.EmployeeId = employeeId)))
            If existingItem IsNot Nothing Then
                existingItem.Quantity += 1
            Else
                Dim empName As String = ""
                Dim empObj = _empRepo.GetEmployeeById(employeeId)
                If empObj IsNot Nothing Then empName = empObj.Name

                Dim newItem As New ChairSessionItem With {
                    .SessionId = sess.Id,
                    .ServiceId = srv.Id,
                    .ServiceName = srv.Name,
                    .Price = srv.Price,
                    .Quantity = 1,
                    .EmployeeId = employeeId,
                    .EmployeeName = empName
                }

                If data.ContainsKey("extras") AndAlso TypeOf data("extras") Is System.Collections.ArrayList Then
                    Dim extraIds = DirectCast(data("extras"), System.Collections.ArrayList)
                    If srv.Extras IsNot Nothing Then
                        For Each exIdObj In extraIds
                            Dim exId As Integer = Convert.ToInt32(exIdObj)
                            Dim ex = srv.Extras.Find(Function(x) x.Id = exId)
                            If ex IsNot Nothing Then
                                newItem.Extras.Add(New ChairSessionItemExtra With {
                                    .ExtraId = ex.Id,
                                    .ExtraName = ex.Name,
                                    .Price = ex.Price
                                })
                            End If
                        Next
                    End If
                End If

                sess.Items.Add(newItem)
            End If

            Dim total As Double = 0.0
            For Each itm In sess.Items
                total += itm.LineTotal
            Next
            sess.TotalAmount = total

            If employeeId > 0 Then
                sess.EmployeeId = employeeId
                Dim empObj = _empRepo.GetEmployeeById(employeeId)
                If empObj IsNot Nothing Then sess.EmployeeName = empObj.Name
            End If

            _sessionRepo.SaveSessionCart(sess)

            RaiseEvent SessionUpdated(chairId, sess.Id, "ADD_ITEM")
            Return _json.Serialize(New With {.success = True, .totalAmount = total})
        End Function

        Private Shared Function ProcessUpdateQuantity(bodyContent As String) As String
            Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
            Dim chairId As Integer = Convert.ToInt32(data("chairId"))
            Dim serviceId As Integer = Convert.ToInt32(data("serviceId"))
            Dim delta As Integer = Convert.ToInt32(data("delta"))
            Dim employeeId As Integer = If(data.ContainsKey("employeeId"), Convert.ToInt32(data("employeeId")), 0)

            Dim sess = _sessionRepo.GetSessionByChairId(chairId)
            If sess IsNot Nothing Then
                If sess.Status = ChairStatus.WAITING_PAYMENT Then
                    Return _json.Serialize(New With {
                        .success = False,
                        .error = "تم تأكيد الفاتورة وإرسالها للكاشير، الفاتورة مقفلة للتعديل ولا يمكن تعديل الكميات إلا بواسطة الكاشير"
                    })
                End If

                Dim itm = sess.Items.Find(Function(i) i.ServiceId = serviceId AndAlso (employeeId = 0 OrElse i.EmployeeId = employeeId OrElse (Not i.EmployeeId.HasValue AndAlso sess.EmployeeId = employeeId)))
                If itm IsNot Nothing Then
                    itm.Quantity += delta
                    If itm.Quantity <= 0 Then
                        sess.Items.Remove(itm)
                    End If

                    Dim total As Double = 0.0
                    For Each item In sess.Items
                        total += item.LineTotal
                    Next
                    sess.TotalAmount = total
                    _sessionRepo.SaveSessionCart(sess)

                    RaiseEvent SessionUpdated(chairId, sess.Id, "UPDATE_QTY")
                    Return _json.Serialize(New With {.success = True, .totalAmount = total})
                End If
            End If
            Return _json.Serialize(New With {.error = "Item or session not found"})
        End Function

        Private Shared Function ProcessRemoveItem(bodyContent As String) As String
            Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
            Dim chairId As Integer = Convert.ToInt32(data("chairId"))
            Dim serviceId As Integer = Convert.ToInt32(data("serviceId"))
            Dim employeeId As Integer = If(data.ContainsKey("employeeId"), Convert.ToInt32(data("employeeId")), 0)

            Dim sess = _sessionRepo.GetSessionByChairId(chairId)
            If sess IsNot Nothing Then
                If sess.Status = ChairStatus.WAITING_PAYMENT Then
                    Return _json.Serialize(New With {
                        .success = False,
                        .error = "تم تأكيد الفاتورة وإرسالها للكاشير، الفاتورة مقفلة للتعديل ولا يمكن حذف أي خدمة إلا بواسطة الكاشير"
                    })
                End If

                If employeeId > 0 Then
                    sess.Items.RemoveAll(Function(i) i.ServiceId = serviceId AndAlso (i.EmployeeId = employeeId OrElse (Not i.EmployeeId.HasValue AndAlso sess.EmployeeId = employeeId)))
                Else
                    sess.Items.RemoveAll(Function(i) i.ServiceId = serviceId)
                End If

                Dim total As Double = 0.0
                For Each itm In sess.Items
                    total += itm.LineTotal
                Next
                sess.TotalAmount = total
                _sessionRepo.SaveSessionCart(sess)

                RaiseEvent SessionUpdated(chairId, sess.Id, "REMOVE_ITEM")
                Return _json.Serialize(New With {.success = True, .totalAmount = total})
            End If
            Return _json.Serialize(New With {.error = "Session not found"})
        End Function

        Private Shared Function ProcessCheckout(bodyContent As String) As String
            Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
            Dim chairId As Integer = Convert.ToInt32(data("chairId"))

            Dim sess = _sessionRepo.GetSessionByChairId(chairId)
            If sess IsNot Nothing Then
                sess.Status = ChairStatus.WAITING_PAYMENT
                _sessionRepo.UpdateSessionStatus(sess.Id, ChairStatus.WAITING_PAYMENT)

                RaiseEvent CheckoutRequested(chairId, sess.ChairName, sess.TotalAmount, sess.CustomerName)
                RaiseEvent SessionUpdated(chairId, sess.Id, "CHECKOUT")

                Return _json.Serialize(New With {
                    .success = True,
                    .message = "تم تأكيد الفاتورة وإرسالها للكاشير بنجاح، وهي الآن مقفلة للتعديل",
                    .totalAmount = sess.TotalAmount,
                    .status = "WAITING_PAYMENT"
                })
            End If
            Return _json.Serialize(New With {.error = "Active session not found"})
        End Function

        Private Shared Function ProcessLogin(bodyContent As String) As String
            Try
                If String.IsNullOrWhiteSpace(bodyContent) Then
                    Return _json.Serialize(New With {.success = False, .error = "بيانات الدخول فارغة"})
                End If

                Dim data = _json.Deserialize(Of Dictionary(Of String, Object))(bodyContent)
                Dim pin As String = ""
                If data.ContainsKey("pin") AndAlso data("pin") IsNot Nothing Then
                    pin = data("pin").ToString().Trim()
                End If

                Dim empId As Integer = 0
                If data.ContainsKey("employeeId") AndAlso data("employeeId") IsNot Nothing Then
                    Integer.TryParse(data("employeeId").ToString(), empId)
                End If

                Dim emp As Employee = Nothing
                If empId > 0 AndAlso Not String.IsNullOrEmpty(pin) Then
                    emp = _empRepo.AuthenticateStylist(empId, pin)
                ElseIf Not String.IsNullOrEmpty(pin) Then
                    emp = _empRepo.AuthenticateByPinOnly(pin)
                End If

                If emp IsNot Nothing Then
                    Return _json.Serialize(New With {
                        .success = True,
                        .token = Guid.NewGuid().ToString("N"),
                        .stylist = New With {
                            .id = emp.Id,
                            .name = emp.Name,
                            .job_title = emp.JobTitle,
                            .phone = emp.Phone,
                            .commission_rate = emp.CommissionRate
                        }
                    })
                Else
                    Return _json.Serialize(New With {
                        .success = False,
                        .error = "رمز المرور (PIN) غير صحيح"
                    })
                End If
            Catch ex As Exception
                Return _json.Serialize(New With {
                    .success = False,
                    .error = "خطأ في معالجة الدخول: " & ex.Message
                })
            End Try
        End Function

        ' =========================================================================
        ' HTTP TRANSPORT PROTOCOL UTILITIES
        ' =========================================================================

        Private Shared Function ReadRawHttpRequest(stream As NetworkStream) As String
            Dim buffer(4095) As Byte
            Dim ms As New MemoryStream()
            Dim bytesRead As Integer = 0

            Do
                bytesRead = stream.Read(buffer, 0, buffer.Length)
                If bytesRead > 0 Then
                    ms.Write(buffer, 0, bytesRead)
                End If
            Loop While stream.DataAvailable

            Return Encoding.UTF8.GetString(ms.ToArray())
        End Function

        Private Shared Sub SendHttpResponse(stream As NetworkStream, statusCode As Integer, statusText As String, jsonBody As String)
            Try
                Dim bodyBytes = Encoding.UTF8.GetBytes(jsonBody)
                Dim sbHeaders As New StringBuilder()

                sbHeaders.AppendLine($"HTTP/1.1 {statusCode} {statusText}")
                sbHeaders.AppendLine("Content-Type: application/json; charset=utf-8")
                sbHeaders.AppendLine("Access-Control-Allow-Origin: *")
                sbHeaders.AppendLine("Access-Control-Allow-Methods: GET, POST, PUT, DELETE, OPTIONS")
                sbHeaders.AppendLine("Access-Control-Allow-Headers: Content-Type, Authorization, X-Requested-With")
                sbHeaders.AppendLine($"Content-Length: {bodyBytes.Length}")
                sbHeaders.AppendLine("Connection: close")
                sbHeaders.AppendLine()

                Dim headerBytes = Encoding.ASCII.GetBytes(sbHeaders.ToString())
                stream.Write(headerBytes, 0, headerBytes.Length)
                stream.Write(bodyBytes, 0, bodyBytes.Length)
                stream.Flush()
            Catch
            End Try
        End Sub

    End Class

End Namespace

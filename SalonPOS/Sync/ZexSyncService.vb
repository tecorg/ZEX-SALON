Imports System
Imports System.Collections.Generic
Imports System.Data.SQLite
Imports System.IO
Imports System.Net
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading
Imports System.Web.Script.Serialization
Imports SalonPOS.Data

Namespace SalonPOS.Sync

    Public Enum SyncState
        NotLinked
        Online
        Pending
        Offline
        Failed
    End Enum

    ''' <summary>
    ''' مزامنة ZEX SALON مع ZEX أونلاين — أوفلاين أولاً، اتجاهين:
    ''' • الكتالوج (الأقسام، الخدمات، الإضافات، الحلاقين، الكراسي) بينزل من ZEX ويتحدّث هنا؛ الجديد اللي اتعمل هنا بس بيترفع.
    ''' • الفواتير والمصروفات وقفل الورديات بتترفع بالترتيب لما النت يرجع. كل حركة ليها معرّف ثابت، فالرفع المتكرر مابيكررش حاجة أونلاين.
    ''' • البيع هنا مابيستناش النت أبداً: المزامنة شغالة في الخلفية بس.
    ''' مفتاح الجهاز بيتحفظ مشفّر بـ Windows DPAPI (مربوط بالجهاز)، ومابيتكتبش في أي لوج.
    ''' </summary>
    Public NotInheritable Class ZexSyncService

        Public Const AppVersion As String = "2.1.0"
        Private Const K_URL As String = "ZexSync.ServerUrl"
        Private Const K_TOKEN As String = "ZexSync.Token"
        Private Const K_BUSINESS As String = "ZexSync.Business"
        Private Const K_DEVICE As String = "ZexSync.Device"
        Private Const K_START As String = "ZexSync.StartFrom"
        Private Const K_PUSHNEW As String = "ZexSync.PushNewCatalog"
        Private Const K_LASTOK As String = "ZexSync.LastOkAt"
        Private Const K_LASTCAT As String = "ZexSync.LastCatalogAt"
        Private Shared ReadOnly Entropy As Byte() = Encoding.UTF8.GetBytes("ZEX-SALON-SYNC-v1")

        Private Shared _timer As System.Threading.Timer
        Private Shared _running As Integer = 0
        Private Shared ReadOnly _json As New JavaScriptSerializer() With {.MaxJsonLength = Integer.MaxValue}

        Public Shared Property State As SyncState = SyncState.NotLinked
        Public Shared Property PendingCount As Integer = 0
        Public Shared Property LastMessage As String = ""
        Public Shared Event StatusChanged As EventHandler
        ''' <summary>الكتالوج اتغيّر (نزل من ZEX أو اتقفل المحلي): شاشة البيع بتعيد تحميل الكراسي والحلاقين والخدمات</summary>
        Public Shared Event CatalogChanged As EventHandler

        Private Shared Sub RaiseCatalogChanged()
            Try
                Dim n = If(CatalogChangedEvent Is Nothing, 0, CatalogChangedEvent.GetInvocationList().Length)
                LogInfo($"catalog changed -> {n} screen(s)")
                RaiseEvent CatalogChanged(Nothing, EventArgs.Empty)
            Catch ex As Exception
                LogError(ex)
            End Try
        End Sub

        ' ------------------------------------------------------------------ تشغيل

        Public Shared Sub Start()
            Try
                EnsureSchema()
                Publish(If(IsLinked(), SyncState.Pending, SyncState.NotLinked), CountPending(), "")
            Catch
            End Try
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or SecurityProtocolType.Tls12
            If _timer Is Nothing Then
                _timer = New System.Threading.Timer(Sub(s) RunOnce(False), Nothing, 5000, 20000)
            End If
        End Sub

        Public Shared Sub [Stop]()
            If _timer IsNot Nothing Then
                _timer.Dispose()
                _timer = Nothing
            End If
        End Sub

        ''' <summary>مزامنة دلوقتي (في الخلفية). forceCatalog: نزّل الكتالوج حتى لو لسه متنزّل.</summary>
        Public Shared Sub SyncNow(Optional forceCatalog As Boolean = True)
            ThreadPool.QueueUserWorkItem(Sub(s) RunOnce(forceCatalog))
        End Sub

        Public Shared Function IsLinked() As Boolean
            Return Not String.IsNullOrEmpty(GetSetting(K_TOKEN)) AndAlso Not String.IsNullOrEmpty(GetSetting(K_URL))
        End Function

        Public Shared ReadOnly Property ServerUrl As String
            Get
                Return GetSetting(K_URL)
            End Get
        End Property

        Public Shared ReadOnly Property LinkedBusiness As String
            Get
                Return GetSetting(K_BUSINESS)
            End Get
        End Property

        Public Shared ReadOnly Property LinkedDevice As String
            Get
                Return GetSetting(K_DEVICE)
            End Get
        End Property

        Public Shared ReadOnly Property LastOkAt As String
            Get
                Return GetSetting(K_LASTOK)
            End Get
        End Property

        Public Shared Property PushNewCatalog As String
            Get
                Return GetSetting(K_PUSHNEW)
            End Get
            Set(value As String)
                SetSetting(K_PUSHNEW, value)
            End Set
        End Property

        Private Shared Sub Publish(st As SyncState, pending As Integer, msg As String)
            State = st
            PendingCount = pending
            LastMessage = If(msg, "")
            Try
                RaiseEvent StatusChanged(Nothing, EventArgs.Empty)
            Catch
            End Try
        End Sub

        ' ------------------------------------------------------------------ الربط

        ''' <summary>ربط الجهاز بكود من ZEX (إعدادات المواعيد ← أجهزة الديسك توب). بيرجع رسالة خطأ أو Nothing لو نجح.</summary>
        Public Shared Function Pair(serverUrl As String, code As String) As String
            Dim url = NormalizeUrl(serverUrl)
            If url Is Nothing Then Return "اكتب عنوان ZEX صحيح (يبدأ بـ https:// أو http://)."
            Dim body As New Dictionary(Of String, Object) From {{"code", code}, {"machine", Environment.MachineName}, {"version", AppVersion}}
            ' عنوان الواجهة (…/api/backend) أو عنوان الـ API نفسه (…/api): أول واحد يرد هو اللي بيتحفظ
            Dim roots As New List(Of String)()
            If url.EndsWith("/api/backend", StringComparison.OrdinalIgnoreCase) OrElse url.EndsWith("/api", StringComparison.OrdinalIgnoreCase) Then
                roots.Add(url)
            Else
                roots.Add(url & "/api/backend")
                roots.Add(url & "/api")
            End If
            Dim r As HttpResult = Nothing
            Dim root As String = Nothing
            For Each candidate In roots
                r = Http("POST", candidate & "/public/salon-desktop/pair", body, Nothing)
                If r.Status <> 0 AndAlso r.Status <> 404 AndAlso r.Status <> 405 Then
                    root = candidate
                    Exit For
                End If
            Next
            If root Is Nothing Then Return "مفيش اتصال بسيرفر ZEX على العنوان ده" & If(r IsNot Nothing AndAlso Not String.IsNullOrEmpty(r.ErrorText), ": " & r.ErrorText, ".")
            If r.Status <> 200 Then Return If(r.ErrorText, "الربط اترفض.")
            url = root
            Dim token As String = CStr(r.Data("token"))
            ' ربط بنشاط/جهاز تاني غير اللي قبله: الربط القديم (أرقام الكتالوج وسجل الرفع وبداية المزامنة) مايتنقلش عليه
            Dim linkKey = url & "|" & If(r.Data("device_id"), "").ToString() & "|" & If(TryCast(r.Data("business"), String), "")
            Dim oldKey = GetSetting("ZexSync.LinkKey")
            If Not String.IsNullOrEmpty(oldKey) AndAlso oldKey <> linkKey Then
                Using conn = DbConnectionFactory.CreateConnection()
                    EnsureSchemaConn(conn)
                    Exec(conn, Nothing, "DELETE FROM SyncMap; DELETE FROM SyncLog;")
                End Using
                SetSetting(K_START, "")
                SetSetting("ZexSync.CatalogHash", "")
                SetSetting(K_PUSHNEW, "")
            End If
            SetSetting("ZexSync.LinkKey", linkKey)
            SetSetting(K_URL, url)
            SetSetting(K_TOKEN, Protect(token))
            SetSetting(K_BUSINESS, If(TryCast(r.Data("business"), String), ""))
            SetSetting(K_DEVICE, If(TryCast(r.Data("device"), String), ""))
            ' المزامنة بتبدأ من لحظة الربط: الحركات القديمة (تجارب/قبل ZEX) مابتترفعش للحسابات
            If String.IsNullOrEmpty(GetSetting(K_START)) Then SetSetting(K_START, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
            SetSetting(K_LASTCAT, "")
            Publish(SyncState.Pending, CountPending(), "تم الربط")
            SyncNow(True)
            Return Nothing
        End Function

        ''' <summary>فك الربط: المفتاح بيتمسح من الجهاز. الحركات اللي لسه ماترفعتش بتفضل هنا لحد ربط تاني.</summary>
        Public Shared Sub Unlink()
            SetSetting(K_TOKEN, "")
            SetSetting(K_BUSINESS, "")
            SetSetting(K_DEVICE, "")
            Publish(SyncState.NotLinked, CountPending(), "")
        End Sub

        ' ------------------------------------------------------------------ الدورة

        Private Shared Sub RunOnce(forceCatalog As Boolean)
            If Interlocked.Exchange(_running, 1) = 1 Then Return
            Try
                If Not IsLinked() Then
                    Publish(SyncState.NotLinked, CountPending(), "")
                    Return
                End If
                Dim lastCat = GetSetting(K_LASTCAT)
                Dim lastCatAt As DateTime
                If forceCatalog OrElse String.IsNullOrEmpty(lastCat) OrElse Not DateTime.TryParse(lastCat, lastCatAt) OrElse (DateTime.Now - lastCatAt).TotalMinutes >= 5 Then
                    Dim err = PullCatalog()
                    If err IsNot Nothing Then Return
                    PushLocalCatalog()
                End If
                Dim failure = PushTimeline()
                Dim pending = CountPending()
                If failure Is Nothing Then
                    SetSetting(K_LASTOK, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                    Publish(If(pending = 0, SyncState.Online, SyncState.Pending), pending, "")
                End If
            Catch ex As Exception
                LogError(ex)
                Publish(SyncState.Failed, CountPending(), ex.Message)
            Finally
                Interlocked.Exchange(_running, 0)
            End Try
        End Sub

        ''' <summary>نتيجة HTTP: Status=0 يعني مفيش نت/السيرفر مش بيرد.</summary>
        Private Shared Function Api(method As String, path As String, body As Object) As HttpResult
            Dim r = Http(method, GetSetting(K_URL) & "/salon-desktop/v1" & path, body, Unprotect(GetSetting(K_TOKEN)))
            If r.Status = 0 Then
                Publish(SyncState.Offline, CountPending(), "أوفلاين — البيع شغال عادي، وهيترفع لما النت يرجع.")
            ElseIf r.Status = 401 Then
                Publish(SyncState.Failed, CountPending(), If(r.ErrorText, "الجهاز اتلغى ربطه أونلاين. اربطه تاني بكود جديد."))
            End If
            Return r
        End Function

        ' ------------------------------------------------------------------ الكتالوج (نازل)

        Private Shared Function PullCatalog() As String
            Dim r = Api("GET", "/catalog", Nothing)
            If r.Status <> 200 Then
                If r.Status <> 0 AndAlso r.Status <> 401 Then Publish(SyncState.Failed, CountPending(), "الكتالوج: " & r.ErrorText)
                Return If(r.ErrorText, "catalog")
            End If
            Dim d = r.Data
            ' بصمة الكتالوج: لو ماتغيّرش من آخر مرة، شاشة البيع مش محتاجة تتحمّل تاني
            Dim fp As String
            Using sha = SHA256.Create()
                fp = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(_json.Serialize(New Object() {d("categories"), d("services"), d("extras"), d("staff"), d("chairs")}))))
            End Using
            Dim changed = fp <> GetSetting("ZexSync.CatalogHash")
            Using conn = DbConnectionFactory.CreateConnection()
                Using tx = conn.BeginTransaction()
                    ' الأقسام
                    Dim firstCat As Long = 0
                    For Each c In AsList(d("categories"))
                        Dim zid = CLng(c("id"))
                        Dim local = MapLocal(conn, tx, "cat", zid)
                        If local = 0 Then local = MatchByName(conn, tx, "ServiceCategories", "Name", CStr(c("name")), "cat")
                        If local = 0 Then
                            local = Exec(conn, tx, "INSERT INTO ServiceCategories (Name, DisplayOrder, IsActive) VALUES (@n, 0, 1); SELECT last_insert_rowid();", "@n", CStr(c("name")))
                        Else
                            Exec(conn, tx, "UPDATE ServiceCategories SET Name=@n, IsActive=1 WHERE Id=@id;", "@n", CStr(c("name")), "@id", local)
                        End If
                        SetMap(conn, tx, "cat", local, zid)
                        If firstCat = 0 Then firstCat = local
                    Next
                    If firstCat = 0 Then
                        firstCat = CLng(If(Scalar(conn, tx, "SELECT Id FROM ServiceCategories ORDER BY DisplayOrder, Id LIMIT 1;"), 0))
                        If firstCat = 0 Then firstCat = Exec(conn, tx, "INSERT INTO ServiceCategories (Name, DisplayOrder, IsActive) VALUES ('خدمات الصالون', 0, 1); SELECT last_insert_rowid();")
                    End If

                    ' الخدمات
                    Dim seenSvc As New HashSet(Of Long)()
                    For Each s In AsList(d("services"))
                        Dim zid = CLng(s("id"))
                        seenSvc.Add(zid)
                        Dim catLocal As Long = firstCat
                        If s("category_id") IsNot Nothing Then
                            Dim m = MapLocal(conn, tx, "cat", CLng(s("category_id")))
                            If m > 0 Then catLocal = m
                        End If
                        Dim active = If(CBool(s("active")), 1, 0)
                        Dim local = MapLocal(conn, tx, "svc", zid)
                        If local = 0 Then local = MatchByName(conn, tx, "Services", "Name", CStr(s("name")), "svc")
                        If local = 0 Then
                            local = Exec(conn, tx, "INSERT INTO Services (CategoryId, Name, Price, DurationMinutes, IsActive) VALUES (@c, @n, @p, @d, @a); SELECT last_insert_rowid();",
                                         "@c", catLocal, "@n", CStr(s("name")), "@p", CDbl(s("price")), "@d", CInt(s("duration")), "@a", active)
                        Else
                            Exec(conn, tx, "UPDATE Services SET CategoryId=@c, Name=@n, Price=@p, DurationMinutes=@d, IsActive=@a WHERE Id=@id;",
                                 "@c", catLocal, "@n", CStr(s("name")), "@p", CDbl(s("price")), "@d", CInt(s("duration")), "@a", active, "@id", local)
                        End If
                        SetMap(conn, tx, "svc", local, zid)
                    Next
                    ' خدمة اتشالت أونلاين = تتقفل هنا (الفواتير القديمة بتحتفظ باسمها وسعرها)
                    For Each mp In MapAll(conn, tx, "svc")
                        If Not seenSvc.Contains(mp.Value) Then Exec(conn, tx, "UPDATE Services SET IsActive=0 WHERE Id=@id;", "@id", mp.Key)
                    Next

                    ' الإضافات (لكل خدمة)
                    For Each x In AsList(d("extras"))
                        Dim svcLocal = MapLocal(conn, tx, "svc", CLng(x("service_id")))
                        If svcLocal = 0 Then Continue For
                        Dim ent = "ext:" & CLng(x("service_id")).ToString()
                        Dim zid = CLng(x("id"))
                        Dim local = MapLocal(conn, tx, ent, zid)
                        If local = 0 Then
                            local = CLng(If(Scalar(conn, tx, "SELECT Id FROM ServiceExtras WHERE ServiceId=@s AND Name=@n AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity=@e) LIMIT 1;",
                                                   "@s", svcLocal, "@n", CStr(x("name")), "@e", ent), 0))
                        End If
                        If local = 0 Then
                            local = Exec(conn, tx, "INSERT INTO ServiceExtras (ServiceId, Name, Price, IsActive) VALUES (@s, @n, @p, 1); SELECT last_insert_rowid();",
                                         "@s", svcLocal, "@n", CStr(x("name")), "@p", CDbl(x("price")))
                        Else
                            Exec(conn, tx, "UPDATE ServiceExtras SET Name=@n, Price=@p, IsActive=1 WHERE Id=@id;", "@n", CStr(x("name")), "@p", CDbl(x("price")), "@id", local)
                        End If
                        SetMap(conn, tx, ent, local, zid)
                    Next

                    ' الحلاقين
                    For Each e In AsList(d("staff"))
                        Dim zid = CLng(e("id"))
                        Dim active = If(CBool(e("active")), 1, 0)
                        Dim local = MapLocal(conn, tx, "emp", zid)
                        If local = 0 Then local = MatchByName(conn, tx, "Employees", "Name", CStr(e("name")), "emp")
                        If local = 0 Then
                            ' من غير رقم سري: المدير بيحدده من شاشة الموظفين
                            local = Exec(conn, tx, "INSERT INTO Employees (Name, CommissionRate, PinCode, IsActive, CreatedAt) VALUES (@n, @r, NULL, @a, @c); SELECT last_insert_rowid();",
                                         "@n", CStr(e("name")), "@r", CDbl(e("commission_percent")), "@a", active, "@c", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                        Else
                            Exec(conn, tx, "UPDATE Employees SET Name=@n, CommissionRate=@r, IsActive=@a WHERE Id=@id;",
                                 "@n", CStr(e("name")), "@r", CDbl(e("commission_percent")), "@a", active, "@id", local)
                        End If
                        SetMap(conn, tx, "emp", local, zid)
                    Next

                    ' الكراسي (كرسي عليه جلسة مفتوحة مابيتقفلش)
                    For Each c In AsList(d("chairs"))
                        Dim zid = CLng(c("id"))
                        Dim active = If(CBool(c("active")), 1, 0)
                        Dim local = MapLocal(conn, tx, "chair", zid)
                        If local = 0 Then local = MatchByName(conn, tx, "Chairs", "Name", CStr(c("name")), "chair")
                        If local = 0 Then
                            Dim num = CLng(If(Scalar(conn, tx, "SELECT IFNULL(MAX(ChairNumber),0)+1 FROM Chairs;"), 1))
                            local = Exec(conn, tx, "INSERT INTO Chairs (ChairNumber, Name, DisplayOrder, IsActive) VALUES (@num, @n, @o, @a); SELECT last_insert_rowid();",
                                         "@num", num, "@n", CStr(c("name")), "@o", CInt(c("order")), "@a", active)
                        Else
                            If active = 0 AndAlso CLng(If(Scalar(conn, tx, "SELECT COUNT(*) FROM ChairSessions WHERE ChairId=@id;", "@id", local), 0)) > 0 Then active = 1
                            Exec(conn, tx, "UPDATE Chairs SET Name=@n, DisplayOrder=@o, IsActive=@a WHERE Id=@id;", "@n", CStr(c("name")), "@o", CInt(c("order")), "@a", active, "@id", local)
                        End If
                        SetMap(conn, tx, "chair", local, zid)
                    Next

                    If d.ContainsKey("business") Then
                        Dim b = TryCast(d("business"), Dictionary(Of String, Object))
                        If b IsNot Nothing AndAlso b("name") IsNot Nothing Then SaveSettingTx(conn, tx, K_BUSINESS, CStr(b("name")))
                    End If
                    SaveSettingTx(conn, tx, K_LASTCAT, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                    SaveSettingTx(conn, tx, "ZexSync.CatalogHash", fp)
                    tx.Commit()
                End Using
            End Using
            If changed Then RaiseCatalogChanged()
            Return Nothing
        End Function

        ''' <summary>عدد الخدمات والحلاقين اللي موجودين هنا بس (مش مربوطين بحاجة أونلاين).</summary>
        Public Shared Function LocalOnlyCounts() As Integer()
            Using conn = DbConnectionFactory.CreateConnection()
                EnsureSchemaConn(conn)
                Dim s = CInt(Scalar(conn, Nothing, "SELECT COUNT(*) FROM Services WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='svc');"))
                Dim e = CInt(Scalar(conn, Nothing, "SELECT COUNT(*) FROM Employees WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='emp');"))
                Return New Integer() {s, e}
            End Using
        End Function

        ''' <summary>اختيار المدير أول مرة: يرفع الخدمات/الحلاقين اللي هنا بس، أو يقفلهم هنا ويشتغل بكتالوج ZEX.</summary>
        Public Shared Sub ResolveLocalOnly(upload As Boolean)
            If upload Then
                PushNewCatalog = "1"
                SyncNow(True)
            Else
                PushNewCatalog = "0"
                Using conn = DbConnectionFactory.CreateConnection()
                    Exec(conn, Nothing, "UPDATE Services SET IsActive=0 WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='svc');")
                    Exec(conn, Nothing, "UPDATE Employees SET IsActive=0 WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='emp');")
                    ' الكراسي اللي مش في ZEX (ومافيهاش جلسة مفتوحة) بتتقفل كمان
                    Exec(conn, Nothing, "UPDATE Chairs SET IsActive=0 WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='chair') AND Id NOT IN (SELECT ChairId FROM ChairSessions);")
                End Using
                RaiseCatalogChanged()
            End If
        End Sub

        Private Shared Sub PushLocalCatalog()
            If PushNewCatalog <> "1" Then Return
            Dim services As New List(Of Object)()
            Dim staff As New List(Of Object)()
            Using conn = DbConnectionFactory.CreateConnection()
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT s.Id, s.Name, s.Price, s.DurationMinutes, c.Name AS Cat FROM Services s LEFT JOIN ServiceCategories c ON c.Id = s.CategoryId " &
                                      "WHERE s.IsActive=1 AND s.Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='svc') LIMIT 100;"
                    Using rd = cmd.ExecuteReader()
                        While rd.Read()
                            services.Add(New Dictionary(Of String, Object) From {{"local_id", CLng(rd("Id"))}, {"name", rd("Name").ToString()},
                                {"price", DbConnectionFactory.ToDbl(rd("Price"))}, {"duration", DbConnectionFactory.ToInt(rd("DurationMinutes"))}, {"category", If(IsDBNull(rd("Cat")), "", rd("Cat").ToString())}})
                        End While
                    End Using
                End Using
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT Id, Name, CommissionRate FROM Employees WHERE IsActive=1 AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity='emp') LIMIT 50;"
                    Using rd = cmd.ExecuteReader()
                        While rd.Read()
                            staff.Add(New Dictionary(Of String, Object) From {{"local_id", CLng(rd("Id"))}, {"name", rd("Name").ToString()}, {"commission_percent", DbConnectionFactory.ToDbl(rd("CommissionRate"))}})
                        End While
                    End Using
                End Using
                If services.Count = 0 AndAlso staff.Count = 0 Then Return
                Dim r = Api("POST", "/catalog", New Dictionary(Of String, Object) From {{"services", services}, {"staff", staff}})
                If r.Status <> 200 Then Return
                Using tx = conn.BeginTransaction()
                    For Each it In AsList(r.Data("services"))
                        If CBool(it("ok")) Then SetMap(conn, tx, "svc", CLng(it("local_id")), CLng(it("ref_id")))
                    Next
                    For Each it In AsList(r.Data("staff"))
                        If CBool(it("ok")) Then SetMap(conn, tx, "emp", CLng(it("local_id")), CLng(it("ref_id")))
                    Next
                    tx.Commit()
                End Using
                RaiseCatalogChanged()
            End Using
        End Sub

        ' ------------------------------------------------------------------ الحركات (طالعة، بالترتيب)

        Private Class SyncEvent
            Public Kind As String
            Public LocalId As Long
            Public At As DateTime
            Public Uid As String
        End Class

        Private Shared Function BuildTimeline(conn As SQLiteConnection) As List(Of SyncEvent)
            Dim list As New List(Of SyncEvent)()
            Dim dk = DeviceKey() ' قبل أي قراءة مفتوحة: أول مرة بيتكتب في الإعدادات
            Dim startFrom = GetSetting(K_START)
            If String.IsNullOrEmpty(startFrom) Then Return list
            Dim q As New List(Of String()) From {
                New String() {"sale", "SELECT Id, CreatedAt, InvoiceNumber FROM Sales WHERE CreatedAt >= @f"},
                New String() {"expense", "SELECT Id, CreatedAt, '' FROM Expenses WHERE CreatedAt >= @f"},
                New String() {"return", "SELECT r.Id, r.CreatedAt, s.InvoiceNumber FROM SaleReturns r INNER JOIN Sales s ON s.Id = r.SaleId WHERE r.CreatedAt >= @f"},
                New String() {"shift", "SELECT Id, EndedAt, StartedAt FROM Shifts WHERE Status='CLOSED' AND EndedAt >= @f"}
            }
            For Each qi In q
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = qi(1) & ";"
                    cmd.Parameters.AddWithValue("@f", startFrom)
                    Using rd = cmd.ExecuteReader()
                        While rd.Read()
                            Dim at As DateTime
                            DateTime.TryParse(rd(1).ToString(), at)
                            Dim id = CLng(rd(0))
                            ' المعرّف الثابت: رقم السطر + وقته (+ رقم الفاتورة) — لو القاعدة اترجعت من نسخة قديمة مايتلخبطش بحركة تانية
                            Dim uid = dk & "-" & qi(0) & "-" & id.ToString() & "-" & at.ToString("yyyyMMddHHmmss") & If(qi(0) = "sale" OrElse qi(0) = "return", "-" & rd(2).ToString(), "")
                            list.Add(New SyncEvent With {.Kind = qi(0), .LocalId = id, .At = at, .Uid = uid})
                        End While
                    End Using
                End Using
            Next
            Dim done As New HashSet(Of String)()
            Using cmd = conn.CreateCommand()
                cmd.CommandText = "SELECT Uid FROM SyncLog WHERE Status='OK';"
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        done.Add(rd(0).ToString())
                    End While
                End Using
            End Using
            list.RemoveAll(Function(e) done.Contains(e.Uid))
            ' بالترتيب: في نفس اللحظة الفاتورة/المصروف قبل قفل الوردية
            list.Sort(Function(a, b)
                          Dim c = a.At.CompareTo(b.At)
                          If c <> 0 Then Return c
                          ' في نفس اللحظة: الفاتورة/المصروف، بعدين المرتجع، وآخر حاجة قفل الوردية
                          Dim rank = Function(k As String) If(k = "shift", 2, If(k = "return", 1, 0))
                          Return rank(a.Kind).CompareTo(rank(b.Kind))
                      End Function)
            Return list
        End Function

        Public Shared Function CountPending() As Integer
            Try
                Using conn = DbConnectionFactory.CreateConnection()
                    EnsureSchemaConn(conn)
                    Return BuildTimeline(conn).Count
                End Using
            Catch
                Return 0
            End Try
        End Function

        ''' <summary>آخر خطأ رفض (لو فيه) عشان يتعرض في شاشة المزامنة.</summary>
        Public Shared Function LastFailures(Optional max As Integer = 5) As List(Of String)
            Dim res As New List(Of String)()
            Try
                Using conn = DbConnectionFactory.CreateConnection()
                    EnsureSchemaConn(conn)
                    Using cmd = conn.CreateCommand()
                        cmd.CommandText = "SELECT Kind, LocalId, Error, Attempts, UpdatedAt FROM SyncLog WHERE Status='FAILED' ORDER BY UpdatedAt DESC LIMIT @m;"
                        cmd.Parameters.AddWithValue("@m", max)
                        Using rd = cmd.ExecuteReader()
                            While rd.Read()
                                Dim kind = rd("Kind").ToString()
                                Dim label = If(kind = "sale", "فاتورة", If(kind = "expense", "مصروف", "وردية"))
                                res.Add($"{label} #{rd("LocalId")} — {rd("Error")} (محاولات: {rd("Attempts")})")
                            End While
                        End Using
                    End Using
                End Using
            Catch
            End Try
            Return res
        End Function

        ''' <summary>بيرجع Nothing لو كله اترفع، أو سبب أول حركة وقفت (اللي بعدها بيستنى).</summary>
        Private Shared Function PushTimeline() As String
            Using conn = DbConnectionFactory.CreateConnection()
                Dim events = BuildTimeline(conn)
                Dim i = 0
                While i < events.Count
                    Dim ev = events(i)
                    Dim batch As New List(Of SyncEvent) From {ev}
                    If ev.Kind <> "shift" Then
                        While i + batch.Count < events.Count AndAlso batch.Count < 20 AndAlso events(i + batch.Count).Kind = ev.Kind
                            batch.Add(events(i + batch.Count))
                        End While
                    End If
                    Dim payloads As New List(Of Object)()
                    For Each b In batch
                        Dim p = BuildPayload(conn, b)
                        If TypeOf p Is String Then
                            MarkFailed(conn, b, CStr(p))
                            Publish(SyncState.Failed, events.Count - i, CStr(p))
                            Return CStr(p)
                        End If
                        payloads.Add(p)
                    Next
                    Dim r As HttpResult
                    If ev.Kind = "sale" Then
                        r = Api("POST", "/sales", New Dictionary(Of String, Object) From {{"sales", payloads}})
                    ElseIf ev.Kind = "expense" Then
                        r = Api("POST", "/expenses", New Dictionary(Of String, Object) From {{"expenses", payloads}})
                    ElseIf ev.Kind = "return" Then
                        r = Api("POST", "/returns", New Dictionary(Of String, Object) From {{"returns", payloads}})
                    Else
                        r = Api("POST", "/shifts/close", New Dictionary(Of String, Object) From {{"shift", payloads(0)}})
                    End If
                    If r.Status = 0 OrElse r.Status = 401 Then Return "offline"
                    If r.Status <> 200 Then
                        MarkFailed(conn, batch(0), r.ErrorText)
                        Publish(SyncState.Failed, events.Count - i, r.ErrorText)
                        Return r.ErrorText
                    End If
                    Dim results As New List(Of Dictionary(Of String, Object))()
                    If ev.Kind = "shift" Then
                        results.Add(TryCast(r.Data("result"), Dictionary(Of String, Object)))
                    Else
                        results = AsList(r.Data("results"))
                    End If
                    For k = 0 To batch.Count - 1
                        If k >= results.Count OrElse results(k) Is Nothing Then Return "partial"
                        Dim res = results(k)
                        If CBool(res("ok")) Then
                            MarkOk(conn, batch(k), If(res.ContainsKey("ref_no") AndAlso res("ref_no") IsNot Nothing, res("ref_no").ToString(), If(res("ref_id"), "").ToString()))
                        Else
                            Dim msg = If(res("error"), "اترفضت أونلاين").ToString()
                            MarkFailed(conn, batch(k), msg)
                            Publish(SyncState.Failed, events.Count - i - k, msg)
                            Return msg
                        End If
                    Next
                    i += batch.Count
                    Publish(SyncState.Pending, events.Count - i, "")
                End While
            End Using
            Return Nothing
        End Function

        ''' <summary>شكل الحركة اللي بتترفع، أو String = سبب إنها لسه ماينفعش تترفع.</summary>
        Private Shared Function BuildPayload(conn As SQLiteConnection, ev As SyncEvent) As Object
            If ev.Kind = "sale" Then
                Dim sale As Dictionary(Of String, Object) = Nothing
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT s.*, c.Name AS CustName, c.Phone AS CustPhone FROM Sales s LEFT JOIN Customers c ON c.Id = s.CustomerId WHERE s.Id=@id;"
                    cmd.Parameters.AddWithValue("@id", ev.LocalId)
                    Using rd = cmd.ExecuteReader()
                        If Not rd.Read() Then Return "الفاتورة اتمسحت من الجهاز."
                        sale = New Dictionary(Of String, Object) From {
                            {"uid", ev.Uid}, {"invoice_number", rd("InvoiceNumber").ToString()}, {"happened_at", ev.At.ToString("yyyy-MM-dd HH:mm:ss")},
                            {"total", Math.Round(DbConnectionFactory.ToDbl(rd("TotalAmount")), 2)}, {"discount", Math.Round(DbConnectionFactory.ToDbl(rd("Discount")), 2)},
                            {"payment_method", rd("PaymentMethod").ToString()}, {"shift", ShiftRef(conn, CLng(rd("ShiftId")))}}
                        Dim phone = If(IsDBNull(rd("CustPhone")), "", rd("CustPhone").ToString())
                        If Not IsDBNull(rd("CustName")) AndAlso phone.Trim().Length >= 8 Then
                            sale("customer") = New Dictionary(Of String, Object) From {{"name", rd("CustName").ToString()}, {"phone", phone}}
                        End If
                    End Using
                End Using
                Dim items As New List(Of Object)()
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT Id, ServiceId, ServiceName, Price, Quantity, EmployeeId FROM SaleItems WHERE SaleId=@id ORDER BY Id;"
                    cmd.Parameters.AddWithValue("@id", ev.LocalId)
                    Dim rows As New List(Of Object())()
                    Using rd = cmd.ExecuteReader()
                        While rd.Read()
                            rows.Add(New Object() {CLng(rd("Id")), CLng(rd("ServiceId")), rd("ServiceName").ToString(), DbConnectionFactory.ToDbl(rd("Price")), DbConnectionFactory.ToInt(rd("Quantity")), CLng(rd("EmployeeId"))})
                        End While
                    End Using
                    For Each row In rows
                        Dim svc = MapZex(conn, "svc", CLng(row(1)))
                        If svc = 0 Then Return $"الخدمة «{row(2)}» موجودة على الجهاز بس ومش مربوطة بخدمة في ZEX. افتح شاشة المزامنة واختار «ارفعهم أونلاين»."
                        Dim extras As New List(Of Object)()
                        Using cx = conn.CreateCommand()
                            cx.CommandText = "SELECT ExtraName, Price FROM SaleItemExtras WHERE SaleItemId=@i;"
                            cx.Parameters.AddWithValue("@i", CLng(row(0)))
                            Using rx = cx.ExecuteReader()
                                While rx.Read()
                                    extras.Add(New Dictionary(Of String, Object) From {{"name", rx("ExtraName").ToString()}, {"price", DbConnectionFactory.ToDbl(rx("Price"))}})
                                End While
                            End Using
                        End Using
                        Dim staff = MapZex(conn, "emp", CLng(row(5)))
                        items.Add(New Dictionary(Of String, Object) From {{"service_id", svc}, {"name", row(2)}, {"price", row(3)}, {"quantity", row(4)},
                            {"staff_id", If(staff > 0, CType(staff, Object), Nothing)}, {"extras", extras}})
                    Next
                End Using
                sale("items") = items
                Return sale
            ElseIf ev.Kind = "return" Then
                ' مرتجع فاتورة كاملة: بيشاور على الفاتورة بنفس معرّفها الثابت؛ ولو الفاتورة من قبل الربط (ZEX ماشافهاش) بيتعلّم pre_link
                Dim p As Dictionary(Of String, Object) = Nothing
                Dim shiftId As Long = 0
                Dim dk = DeviceKey() ' قبل فتح أي قراءة (نفس السبب بتاع BuildTimeline)
                Dim startFrom As DateTime
                Dim hasStart = DateTime.TryParse(GetSetting(K_START), startFrom)
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT r.Amount, r.RefundMethod, r.Reason, r.ShiftId, s.Id AS SaleId, s.CreatedAt AS SaleAt, s.InvoiceNumber FROM SaleReturns r INNER JOIN Sales s ON s.Id = r.SaleId WHERE r.Id=@id;"
                    cmd.Parameters.AddWithValue("@id", ev.LocalId)
                    Using rd = cmd.ExecuteReader()
                        If Not rd.Read() Then Return "المرتجع اتمسح من الجهاز."
                        Dim saleAt As DateTime
                        DateTime.TryParse(rd("SaleAt").ToString(), saleAt)
                        Dim preLink = hasStart AndAlso saleAt < startFrom
                        Dim saleUid = dk & "-sale-" & CLng(rd("SaleId")).ToString() & "-" & saleAt.ToString("yyyyMMddHHmmss") & "-" & rd("InvoiceNumber").ToString()
                        shiftId = CLng(rd("ShiftId"))
                        p = New Dictionary(Of String, Object) From {{"uid", ev.Uid}, {"sale_uid", saleUid}, {"invoice_number", rd("InvoiceNumber").ToString()},
                            {"amount", Math.Round(DbConnectionFactory.ToDbl(rd("Amount")), 2)}, {"refund_method", rd("RefundMethod").ToString()},
                            {"reason", If(IsDBNull(rd("Reason")), "", rd("Reason").ToString())}, {"happened_at", ev.At.ToString("yyyy-MM-dd HH:mm:ss")}, {"pre_link", preLink}}
                    End Using
                End Using
                p("shift") = ShiftRef(conn, shiftId)
                Return p
            ElseIf ev.Kind = "expense" Then
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT * FROM Expenses WHERE Id=@id;"
                    cmd.Parameters.AddWithValue("@id", ev.LocalId)
                    Using rd = cmd.ExecuteReader()
                        If Not rd.Read() Then Return "المصروف اتمسح من الجهاز."
                        Dim shiftId = CLng(rd("ShiftId"))
                        Dim p As New Dictionary(Of String, Object) From {{"uid", ev.Uid}, {"local_id", ev.LocalId}, {"amount", Math.Round(DbConnectionFactory.ToDbl(rd("Amount")), 2)},
                            {"category", rd("Category").ToString()}, {"notes", If(IsDBNull(rd("Notes")), "", rd("Notes").ToString())}, {"happened_at", ev.At.ToString("yyyy-MM-dd HH:mm:ss")}}
                        rd.Close()
                        p("shift") = ShiftRef(conn, shiftId)
                        Return p
                    End Using
                End Using
            Else
                Dim p = ShiftRef(conn, ev.LocalId)
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "SELECT EndedAt, ActualCash, ExpectedCash FROM Shifts WHERE Id=@id;"
                    cmd.Parameters.AddWithValue("@id", ev.LocalId)
                    Using rd = cmd.ExecuteReader()
                        If Not rd.Read() Then Return "الوردية مش موجودة."
                        p("ended_at") = rd("EndedAt").ToString()
                        p("actual_cash") = Math.Round(DbConnectionFactory.ToDbl(rd("ActualCash")), 2)
                        p("expected_cash") = Math.Round(DbConnectionFactory.ToDbl(rd("ExpectedCash")), 2)
                    End Using
                End Using
                p("uid") = ShiftUid(ev.LocalId, p("started_at").ToString())
                Return p
            End If
        End Function

        Private Shared Function ShiftRef(conn As SQLiteConnection, shiftId As Long) As Dictionary(Of String, Object)
            Using cmd = conn.CreateCommand()
                cmd.CommandText = "SELECT StartedAt, OpeningCash FROM Shifts WHERE Id=@id;"
                cmd.Parameters.AddWithValue("@id", shiftId)
                Using rd = cmd.ExecuteReader()
                    If rd.Read() Then
                        Return New Dictionary(Of String, Object) From {{"uid", ShiftUid(shiftId, rd("StartedAt").ToString())}, {"opening_cash", Math.Round(DbConnectionFactory.ToDbl(rd("OpeningCash")), 2)},
                            {"started_at", rd("StartedAt").ToString()}}
                    End If
                End Using
            End Using
            Return New Dictionary(Of String, Object) From {{"uid", ShiftUid(shiftId, "")}, {"opening_cash", 0}, {"started_at", ""}}
        End Function

        Private Shared Function ShiftUid(shiftId As Long, startedAt As String) As String
            Dim t As DateTime
            DateTime.TryParse(startedAt, t)
            Return DeviceKey() & "-shift-" & shiftId.ToString() & "-" & t.ToString("yyyyMMddHHmmss")
        End Function

        Private Shared Sub MarkOk(conn As SQLiteConnection, ev As SyncEvent, refNo As String)
            Exec(conn, Nothing, "INSERT OR REPLACE INTO SyncLog (Uid, Kind, LocalId, Status, ZexRef, Error, Attempts, UpdatedAt) VALUES (@u, @k, @l, 'OK', @r, NULL, " &
                 "IFNULL((SELECT Attempts FROM SyncLog WHERE Uid=@u),0)+1, @t);", "@u", ev.Uid, "@k", ev.Kind, "@l", ev.LocalId, "@r", If(refNo, ""), "@t", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
        End Sub

        Private Shared Sub MarkFailed(conn As SQLiteConnection, ev As SyncEvent, err As String)
            Exec(conn, Nothing, "INSERT OR REPLACE INTO SyncLog (Uid, Kind, LocalId, Status, ZexRef, Error, Attempts, UpdatedAt) VALUES (@u, @k, @l, 'FAILED', NULL, @e, " &
                 "IFNULL((SELECT Attempts FROM SyncLog WHERE Uid=@u),0)+1, @t);", "@u", ev.Uid, "@k", ev.Kind, "@l", ev.LocalId, "@e", If(err, ""), "@t", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
        End Sub

        ''' <summary>مصروف اترفع أونلاين مايتمسحش من هنا (لازم يتعكس من ZEX عشان الحسابات تفضل مظبوطة).</summary>
        Public Shared Function IsExpenseSynced(expenseId As Integer) As Boolean
            Try
                Using conn = DbConnectionFactory.CreateConnection()
                    EnsureSchemaConn(conn)
                    Return CLng(Scalar(conn, Nothing, "SELECT COUNT(*) FROM SyncLog WHERE Kind='expense' AND LocalId=@id AND Status='OK';", "@id", expenseId)) > 0
                End Using
            Catch
                Return False
            End Try
        End Function

        ''' <summary>سجل أخطاء المزامنة جنب البرنامج (للدعم الفني) — من غير مفاتيح ولا بيانات عملاء.</summary>
        ''' <summary>سطر متابعة في zex_sync.log (أحداث الكتالوج وإعادة تحميل شاشة البيع)</summary>
        Public Shared Sub LogInfo(msg As String)
            Try
                Dim dir = Path.GetDirectoryName(DbConnectionFactory.DatabasePath)
                File.AppendAllText(Path.Combine(dir, "zex_sync.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & " " & msg & Environment.NewLine, Encoding.UTF8)
            Catch
            End Try
        End Sub

        Private Shared Sub LogError(ex As Exception)
            Try
                Dim dir = Path.GetDirectoryName(DbConnectionFactory.DatabasePath)
                File.AppendAllText(Path.Combine(dir, "zex_sync.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") & " " & ex.ToString() & Environment.NewLine, Encoding.UTF8)
            Catch
            End Try
        End Sub

        ' ------------------------------------------------------------------ تخزين

        Public Shared Sub EnsureSchema()
            Using conn = DbConnectionFactory.CreateConnection()
                EnsureSchemaConn(conn)
            End Using
            DeviceKey()
        End Sub

        Private Shared Sub EnsureSchemaConn(conn As SQLiteConnection)
            Exec(conn, Nothing, "CREATE TABLE IF NOT EXISTS SyncMap (Entity TEXT NOT NULL, LocalId INTEGER NOT NULL, ZexId INTEGER NOT NULL, PRIMARY KEY (Entity, LocalId));" &
                 "CREATE UNIQUE INDEX IF NOT EXISTS UX_SyncMap_Zex ON SyncMap (Entity, ZexId);" &
                 "CREATE TABLE IF NOT EXISTS SyncLog (Uid TEXT PRIMARY KEY, Kind TEXT NOT NULL, LocalId INTEGER NOT NULL, Status TEXT NOT NULL, ZexRef TEXT NULL, Error TEXT NULL, Attempts INTEGER NOT NULL DEFAULT 0, UpdatedAt TEXT NOT NULL);" &
                 "CREATE INDEX IF NOT EXISTS IX_SyncLog_Kind ON SyncLog (Kind, LocalId);")
        End Sub

        Private Shared Function DeviceKey() As String
            Dim k = GetSetting("ZexSync.DeviceKey")
            If String.IsNullOrEmpty(k) Then
                k = Guid.NewGuid().ToString("N").Substring(0, 12)
                SetSetting("ZexSync.DeviceKey", k)
            End If
            Return k
        End Function

        Private Shared Function MapLocal(conn As SQLiteConnection, tx As SQLiteTransaction, entity As String, zexId As Long) As Long
            Return CLng(If(Scalar(conn, tx, "SELECT LocalId FROM SyncMap WHERE Entity=@e AND ZexId=@z;", "@e", entity, "@z", zexId), 0))
        End Function

        Private Shared Function MapZex(conn As SQLiteConnection, entity As String, localId As Long) As Long
            Return CLng(If(Scalar(conn, Nothing, "SELECT ZexId FROM SyncMap WHERE Entity=@e AND LocalId=@l;", "@e", entity, "@l", localId), 0))
        End Function

        Private Shared Function MapAll(conn As SQLiteConnection, tx As SQLiteTransaction, entity As String) As List(Of KeyValuePair(Of Long, Long))
            Dim res As New List(Of KeyValuePair(Of Long, Long))()
            Using cmd = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = "SELECT LocalId, ZexId FROM SyncMap WHERE Entity=@e;"
                cmd.Parameters.AddWithValue("@e", entity)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        res.Add(New KeyValuePair(Of Long, Long)(CLng(rd(0)), CLng(rd(1))))
                    End While
                End Using
            End Using
            Return res
        End Function

        Private Shared Sub SetMap(conn As SQLiteConnection, tx As SQLiteTransaction, entity As String, localId As Long, zexId As Long)
            Exec(conn, tx, "DELETE FROM SyncMap WHERE Entity=@e AND (LocalId=@l OR ZexId=@z); INSERT INTO SyncMap (Entity, LocalId, ZexId) VALUES (@e, @l, @z);", "@e", entity, "@l", localId, "@z", zexId)
        End Sub

        ''' <summary>أول ربط: عنصر بنفس الاسم بالظبط هنا ومش مربوط = هو نفسه (بدل ما يتكرر).</summary>
        Private Shared Function MatchByName(conn As SQLiteConnection, tx As SQLiteTransaction, table As String, col As String, name As String, entity As String) As Long
            Return CLng(If(Scalar(conn, tx, $"SELECT Id FROM {table} WHERE TRIM({col}) = TRIM(@n) AND Id NOT IN (SELECT LocalId FROM SyncMap WHERE Entity=@e) ORDER BY Id LIMIT 1;",
                                  "@n", If(name, ""), "@e", entity), 0))
        End Function

        Private Shared Function Exec(conn As SQLiteConnection, tx As SQLiteTransaction, sql As String, ParamArray args As Object()) As Long
            Using cmd = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = sql
                For i = 0 To args.Length - 2 Step 2
                    cmd.Parameters.AddWithValue(CStr(args(i)), If(args(i + 1), DBNull.Value))
                Next
                If sql.IndexOf("last_insert_rowid", StringComparison.OrdinalIgnoreCase) >= 0 Then Return CLng(cmd.ExecuteScalar())
                Return cmd.ExecuteNonQuery()
            End Using
        End Function

        Private Shared Function Scalar(conn As SQLiteConnection, tx As SQLiteTransaction, sql As String, ParamArray args As Object()) As Object
            Using cmd = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = sql
                For i = 0 To args.Length - 2 Step 2
                    cmd.Parameters.AddWithValue(CStr(args(i)), If(args(i + 1), DBNull.Value))
                Next
                Dim v = cmd.ExecuteScalar()
                If v Is Nothing OrElse IsDBNull(v) Then Return Nothing
                Return v
            End Using
        End Function

        Private Shared Function GetSetting(key As String) As String
            Try
                Using conn = DbConnectionFactory.CreateConnection()
                    Dim v = Scalar(conn, Nothing, "SELECT Value FROM Settings WHERE Key=@k;", "@k", key)
                    Return If(v Is Nothing, "", v.ToString())
                End Using
            Catch
                Return ""
            End Try
        End Function

        Private Shared Sub SetSetting(key As String, value As String)
            Using conn = DbConnectionFactory.CreateConnection()
                SaveSettingTx(conn, Nothing, key, value)
            End Using
        End Sub

        Private Shared Sub SaveSettingTx(conn As SQLiteConnection, tx As SQLiteTransaction, key As String, value As String)
            Exec(conn, tx, "INSERT OR REPLACE INTO Settings (Key, Value) VALUES (@k, @v);", "@k", key, "@v", If(value, ""))
        End Sub

        Private Shared Function Protect(plain As String) As String
            Return Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), Entropy, DataProtectionScope.LocalMachine))
        End Function

        Private Shared Function Unprotect(stored As String) As String
            If String.IsNullOrEmpty(stored) Then Return Nothing
            Try
                Return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored), Entropy, DataProtectionScope.LocalMachine))
            Catch
                Return Nothing ' اتنسخت القاعدة على جهاز تاني: لازم ربط جديد
            End Try
        End Function

        ' ------------------------------------------------------------------ HTTP

        Public Class HttpResult
            Public Status As Integer
            Public Data As Dictionary(Of String, Object)
            Public ErrorText As String
        End Class

        Private Shared Function NormalizeUrl(u As String) As String
            If String.IsNullOrWhiteSpace(u) Then Return Nothing
            u = u.Trim().TrimEnd("/"c)
            Dim parsed As Uri = Nothing
            If Not Uri.TryCreate(u, UriKind.Absolute, parsed) OrElse (parsed.Scheme <> "https" AndAlso parsed.Scheme <> "http") Then Return Nothing
            Return u
        End Function

        Private Shared Function Http(method As String, url As String, body As Object, token As String) As HttpResult
            Dim res As New HttpResult With {.Data = New Dictionary(Of String, Object)()}
            Try
                Dim req = CType(WebRequest.Create(url), HttpWebRequest)
                req.Method = method
                req.Accept = "application/json"
                req.Timeout = 20000
                req.ReadWriteTimeout = 20000
                req.Headers("X-Zex-Salon-Version") = AppVersion
                If Not String.IsNullOrEmpty(token) Then req.Headers("Authorization") = "Bearer " & token
                If body IsNot Nothing Then
                    Dim bytes = Encoding.UTF8.GetBytes(_json.Serialize(body))
                    req.ContentType = "application/json; charset=utf-8"
                    req.ContentLength = bytes.Length
                    Using s = req.GetRequestStream()
                        s.Write(bytes, 0, bytes.Length)
                    End Using
                End If
                Using resp = CType(req.GetResponse(), HttpWebResponse)
                    res.Status = CInt(resp.StatusCode)
                    res.Data = ReadJson(resp)
                End Using
            Catch ex As WebException
                Dim resp = TryCast(ex.Response, HttpWebResponse)
                If resp Is Nothing Then
                    res.Status = 0
                    res.ErrorText = ex.Message
                Else
                    Using resp
                        res.Status = CInt(resp.StatusCode)
                        res.Data = ReadJson(resp)
                    End Using
                End If
            Catch ex As Exception
                res.Status = 0
                res.ErrorText = ex.Message
            End Try
            If res.ErrorText Is Nothing AndAlso res.Status <> 200 Then
                Dim e As Object = Nothing
                If res.Data.TryGetValue("error", e) AndAlso e IsNot Nothing Then
                    res.ErrorText = e.ToString()
                ElseIf res.Data.TryGetValue("message", e) AndAlso e IsNot Nothing Then
                    res.ErrorText = e.ToString()
                Else
                    res.ErrorText = "السيرفر رد بـ " & res.Status.ToString()
                End If
            End If
            Return res
        End Function

        Private Shared Function ReadJson(resp As HttpWebResponse) As Dictionary(Of String, Object)
            Try
                Using sr As New StreamReader(resp.GetResponseStream(), Encoding.UTF8)
                    Dim txt = sr.ReadToEnd()
                    Dim d = TryCast(_json.DeserializeObject(txt), Dictionary(Of String, Object))
                    Return If(d, New Dictionary(Of String, Object)())
                End Using
            Catch
                Return New Dictionary(Of String, Object)()
            End Try
        End Function

        Private Shared Function AsList(o As Object) As List(Of Dictionary(Of String, Object))
            Dim res As New List(Of Dictionary(Of String, Object))()
            Dim arr = TryCast(o, Object())
            If arr Is Nothing Then
                Dim al = TryCast(o, System.Collections.ArrayList)
                If al IsNot Nothing Then arr = al.ToArray()
            End If
            If arr Is Nothing Then Return res
            For Each x In arr
                Dim d = TryCast(x, Dictionary(Of String, Object))
                If d IsNot Nothing Then res.Add(d)
            Next
            Return res
        End Function

    End Class

End Namespace

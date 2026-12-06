Imports System
Imports System.Data.SQLite
Imports SalonPOS.Models

Namespace SalonPOS.Data.Repositories

    ''' <summary>
    ''' مرتجع فاتورة كاملة (مرة واحدة لكل فاتورة):
    ''' - لازم وردية مفتوحة، والإعداد مفعّل، والمستخدم مدير أو مشرف.
    ''' - الفلوس بترجع بنفس طريقة دفع الفاتورة؛ الكاش بيخرج من درج الوردية المفتوحة (فالمتوقع في الدرج بيقل).
    ''' - الفاتورة نفسها مابتتمسحش ولا بتتعدل (عشان المزامنة والتاريخ)، والمرتجع بيترفع لـ ZEX كمرتجع مبيعات.
    ''' </summary>
    Public Class SaleReturnRepository

        Public Shared Function CanReturn() As Boolean
            Dim u = Services.AuthService.CurrentUser
            If u Is Nothing Then Return False
            If u.Role <> UserRole.ADMIN AndAlso u.Role <> UserRole.MANAGER Then Return False
            Return New SettingsRepository().GetSettings().EnableSaleReturns
        End Function

        ''' <summary>بيرجّع Nothing لو المرتجع اتسجل، أو رسالة السبب.</summary>
        Public Shared Function ReturnSale(saleId As Integer, reason As String) As String
            If Not CanReturn() Then Return "المرتجع متاح للمدير والمشرف بس، ولازم يكون مفعّل من الإعدادات."
            If String.IsNullOrWhiteSpace(reason) Then Return "اكتب سبب المرتجع."
            Dim user = Services.AuthService.CurrentUser
            Dim shift = New ShiftRepository().GetActiveShift(user.Id)
            If shift Is Nothing Then Return "افتح وردية الأول: فلوس المرتجع بتخرج من درج الوردية."

            Using conn = DbConnectionFactory.CreateConnection()
                Using trans = conn.BeginTransaction()
                    Try
                        Dim amount As Double = 0, method As String = "", inv As String = ""
                        Using cmd = conn.CreateCommand()
                            cmd.Transaction = trans
                            cmd.CommandText = "SELECT TotalAmount, PaymentMethod, InvoiceNumber FROM Sales WHERE Id=@s;"
                            cmd.Parameters.AddWithValue("@s", saleId)
                            Using rd = cmd.ExecuteReader()
                                If Not rd.Read() Then
                                    rd.Close()
                                    trans.Rollback()
                                    Return "الفاتورة مش موجودة."
                                End If
                                amount = Math.Round(DbConnectionFactory.ToDbl(rd("TotalAmount")), 2)
                                method = rd("PaymentMethod").ToString().ToUpperInvariant()
                                inv = rd("InvoiceNumber").ToString()
                            End Using
                        End Using
                        Using cmd = conn.CreateCommand()
                            cmd.Transaction = trans
                            cmd.CommandText = "SELECT COUNT(*) FROM SaleReturns WHERE SaleId=@s;"
                            cmd.Parameters.AddWithValue("@s", saleId)
                            If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then
                                trans.Rollback()
                                Return $"الفاتورة {inv} اتعملها مرتجع قبل كده."
                            End If
                        End Using
                        If amount <= 0 Then
                            trans.Rollback()
                            Return "الفاتورة دي من غير مبلغ؛ مفيش فلوس ترجع."
                        End If
                        ' الكاش بس اللي بيخرج من الدرج (البطاقة والتحويل والمختلط ماكانوش دخلوا الدرج أصلاً)
                        Dim cashOut As Boolean = (method = "CASH")
                        If cashOut AndAlso shift.ExpectedDrawer + 0.001 < amount Then
                            trans.Rollback()
                            Return $"الدرج فيه {shift.ExpectedDrawer:N2} بس، والمرتجع {amount:N2}."
                        End If
                        Using cmd = conn.CreateCommand()
                            cmd.Transaction = trans
                            cmd.CommandText = "INSERT INTO SaleReturns (SaleId, Amount, RefundMethod, Reason, ShiftId, CreatedByUserId, CreatedAt) VALUES (@s, @a, @m, @r, @sh, @u, @at);"
                            cmd.Parameters.AddWithValue("@s", saleId)
                            cmd.Parameters.AddWithValue("@a", amount)
                            cmd.Parameters.AddWithValue("@m", method)
                            cmd.Parameters.AddWithValue("@r", reason.Trim())
                            cmd.Parameters.AddWithValue("@sh", shift.Id)
                            cmd.Parameters.AddWithValue("@u", user.Id)
                            cmd.Parameters.AddWithValue("@at", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                            cmd.ExecuteNonQuery()
                        End Using
                        If cashOut Then
                            Using cmd = conn.CreateCommand()
                                cmd.Transaction = trans
                                cmd.CommandText = "UPDATE Shifts SET CashRefunds = CashRefunds + @a WHERE Id=@sh;"
                                cmd.Parameters.AddWithValue("@a", amount)
                                cmd.Parameters.AddWithValue("@sh", shift.Id)
                                cmd.ExecuteNonQuery()
                            End Using
                        End If
                        trans.Commit()
                        Dim how As String = If(cashOut, "كاش من الدرج", If(method = "CARD", "على البطاقة", "تحويل"))
                        ActivityLogRepository.Log(user.Id, user.DisplayName, "مرتجع فاتورة", $"مرتجع الفاتورة {inv} بالكامل: {amount:N2} ج.م ({how}) — السبب: {reason.Trim()}")
                        Return Nothing
                    Catch
                        trans.Rollback()
                        Throw
                    End Try
                End Using
            End Using
        End Function
    End Class

End Namespace

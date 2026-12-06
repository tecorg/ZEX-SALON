Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Imports SalonPOS.Data
Imports SalonPOS.Forms
Imports SalonPOS.Licensing
Imports SalonPOS.Services

Namespace SalonPOS

    Public Module Program

        <DllImport("user32.dll")>
        Private Function SetProcessDPIAware() As Boolean
        End Function

        <STAThread>
        Public Sub Main()
            Try
                SetProcessDPIAware()
            Catch
            End Try

            Application.EnableVisualStyles()
            Application.SetCompatibleTextRenderingDefault(False)

            ' نسخة واحدة بس على نفس قاعدة البيانات: نسختين على نفس الداتا ممكن يبيعوا على نفس الكرسي
            ' ويتسابقوا على المزامنة
            Dim instanceLock As System.Threading.Mutex = Nothing
            Try
                Dim key As String
                Using sha = System.Security.Cryptography.SHA1.Create()
                    key = BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(DbConnectionFactory.DatabasePath.ToLowerInvariant()))).Replace("-", "")
                End Using
                Dim first As Boolean = False
                instanceLock = New System.Threading.Mutex(True, "Local\ZEXSALON_" & key, first)
                If Not first Then
                    MessageBox.Show("ZEX SALON مفتوح بالفعل على الجهاز ده." & Environment.NewLine & "استخدم النافذة المفتوحة من شريط المهام.",
                                    "ZEX SALON", MessageBoxButtons.OK, MessageBoxIcon.Information, MessageBoxDefaultButton.Button1, MessageBoxOptions.RightAlign Or MessageBoxOptions.RtlReading)
                    Return
                End If
            Catch
            End Try

            Try
                ' 1. Initialize SQLite Database Schema & Default Seed Data
                DatabaseInitializer.InitializeDatabase()

                ' 2. Perform daily automatic database backup
                BackupService.PerformDailyAutoBackup()

                ' مزامنة ZEX أونلاين في الخلفية (البيع مابيستناش النت)
                Try
                    SalonPOS.Sync.ZexSyncService.Start()
                Catch
                End Try

                ' 3. Validate License
                Dim licResult = LicenseValidator.ValidateCurrentLicense()
                If licResult.Status <> LicenseStatus.ACTIVE Then
                    Dim activationForm As New FrmLicenseActivation()
                    If activationForm.ShowDialog() <> DialogResult.OK Then
                        Return
                    End If
                End If

                ' Start Embedded Mobile API Server (Port 5050)
                SalonPOS.Server.ZexApiServer.StartServer(5050)

                ' 4. Launch Login Form
                Application.Run(New FrmLogin())

            Catch ex As Exception
                MessageBox.Show($"تعذر تشغيل النظام: {ex.Message}", "خطأ تشغيلي", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                GC.KeepAlive(instanceLock)
            End Try
        End Sub

    End Module

End Namespace

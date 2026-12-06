Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Controls
Imports SalonPOS.Helpers
Imports SalonPOS.Models
Imports SalonPOS.Data.Repositories

Namespace SalonPOS.Forms

    Public Class FrmServiceModal
        Inherits Form

        Public Property ServiceItem As ServiceItem

        Private txtName As ZexInputBox
        Private cboCategory As ComboBox
        Private txtPrice As ZexInputBox
        Private txtDuration As ZexInputBox
        Private chkIsActive As CheckBox

        Private btnSave As Button
        Private btnCancel As Button

        Private ReadOnly _srvRepo As New ServiceRepository()

        Public Sub New(Optional s As ServiceItem = Nothing)
            Me.ServiceItem = If(s, New ServiceItem With {.Id = 0, .Price = 50.0, .DurationMinutes = 30, .IsActive = True})
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Size = New Size(520, 520)
            Me.Text = If(ServiceItem.Id = 0, "إضافة خدمة جديدة", $"تعديل بيانات الخدمة ({ServiceItem.Name})")
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.StartPosition = FormStartPosition.CenterParent

            InitializeLayout()
            LoadData()
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()
            Me.BackColor = ThemeManager.Surface

            Dim pnlContainer As New Panel With {
                .Dock = DockStyle.Fill,
                .Padding = New Padding(24, 20, 24, 20),
                .RightToLeft = RightToLeft.Yes
            }

            ' Header Title
            Dim lblTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 35,
                .Text = If(ServiceItem.Id = 0, "إضافة خدمة جديدة لقائمة الخدمات", "تعديل تفاصيل وسعر الخدمة"),
                .Font = KufamFontManager.GetBold(13.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight
            }

            ' Table layout for clean alignment
            Dim tbl As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 2,
                .RowCount = 5,
                .RightToLeft = RightToLeft.Yes,
                .Padding = New Padding(0, 10, 0, 0)
            }
            tbl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32.0F))
            tbl.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 68.0F))

            For i As Integer = 0 To 4
                tbl.RowStyles.Add(New RowStyle(SizeType.Absolute, 58.0F))
            Next

            ' Row 0: Service Name
            Dim lblName As New Label With {.Text = "اسم الخدمة:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleRight}
            txtName = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 38, .Placeholder = "مثال: قص شعر وتدريج"}
            tbl.Controls.Add(lblName, 0, 0)
            tbl.Controls.Add(txtName, 1, 0)

            ' Row 1: Category
            Dim lblCat As New Label With {.Text = "القسم / التصنيف:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleRight}
            Dim pnlCatWrapper As New Panel With {.Dock = DockStyle.Fill, .Height = 38, .Padding = New Padding(4, 5, 4, 4)}
            UIStyleHelper.ApplyPillContainerStyle(pnlCatWrapper, 8)
            cboCategory = New ComboBox With {
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetRegular(11.0F),
                .BackColor = ThemeManager.Surface,
                .ForeColor = ThemeManager.TextColor,
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .FlatStyle = FlatStyle.Flat,
                .RightToLeft = RightToLeft.Yes
            }
            pnlCatWrapper.Controls.Add(cboCategory)
            tbl.Controls.Add(lblCat, 0, 1)
            tbl.Controls.Add(pnlCatWrapper, 1, 1)

            ' Row 2: Price
            Dim lblPrice As New Label With {.Text = "السعر (ج.م):", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleRight}
            txtPrice = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 38, .Placeholder = "مثال: 80"}
            tbl.Controls.Add(lblPrice, 0, 2)
            tbl.Controls.Add(txtPrice, 1, 2)

            ' Row 3: Duration
            Dim lblDur As New Label With {.Text = "المدة التقديرية (دقيقة):", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleRight}
            txtDuration = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 38, .Placeholder = "30"}
            tbl.Controls.Add(lblDur, 0, 3)
            tbl.Controls.Add(txtDuration, 1, 3)

            ' Row 4: IsActive
            Dim lblActive As New Label With {.Text = "حالة الخدمة:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetBold(10.5F), .ForeColor = ThemeManager.TextColor, .TextAlign = ContentAlignment.MiddleRight}
            chkIsActive = New CheckBox With {
                .Text = "نشطة ومتاحة في الكاشير وتطبيق الجوال",
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetSemiBold(10.0F),
                .ForeColor = ThemeManager.TextColor,
                .Checked = True
            }
            tbl.Controls.Add(lblActive, 0, 4)
            tbl.Controls.Add(chkIsActive, 1, 4)

            pnlContainer.Controls.Add(tbl)
            pnlContainer.Controls.Add(lblTitle)

            ' Bottom Buttons Panel
            Dim pnlButtons As New Panel With {
                .Dock = DockStyle.Bottom,
                .Height = 55,
                .Padding = New Padding(0, 8, 0, 0)
            }

            btnSave = New Button With {
                .Text = "حفظ بيانات الخدمة",
                .Width = 170,
                .Height = 42,
                .Dock = DockStyle.Right,
                .Font = KufamFontManager.GetBold(11.0F)
            }
            UIStyleHelper.ApplyPillButton(btnSave, ThemeManager.Accent, Color.White, 50)
            AddHandler btnSave.Click, AddressOf OnSaveClicked

            btnCancel = New Button With {
                .Text = "إلغاء",
                .Width = 110,
                .Height = 42,
                .Dock = DockStyle.Left,
                .Font = KufamFontManager.GetSemiBold(11.0F),
                .DialogResult = DialogResult.Cancel
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnCancel, ThemeManager.SurfaceLight, ThemeManager.TextColor, ThemeManager.BorderColor, 1)

            pnlButtons.Controls.Add(btnSave)
            pnlButtons.Controls.Add(btnCancel)
            pnlContainer.Controls.Add(pnlButtons)

            Me.Controls.Add(pnlContainer)
            Me.AcceptButton = btnSave
            Me.CancelButton = btnCancel
        End Sub

        Private Sub LoadData()
            ' Populate Categories
            cboCategory.Items.Clear()
            Dim cats = _srvRepo.GetCategories()
            Dim selIdx As Integer = 0
            For i As Integer = 0 To cats.Count - 1
                cboCategory.Items.Add(cats(i))
                If ServiceItem.CategoryId > 0 AndAlso cats(i).Id = ServiceItem.CategoryId Then
                    selIdx = i
                End If
            Next
            If cboCategory.Items.Count > 0 Then
                cboCategory.SelectedIndex = selIdx
            End If

            If ServiceItem.Id > 0 Then
                txtName.Text = ServiceItem.Name
                txtPrice.Text = ServiceItem.Price.ToString("0.##")
                txtDuration.Text = ServiceItem.DurationMinutes.ToString()
                chkIsActive.Checked = ServiceItem.IsActive
            Else
                txtName.Text = ""
                txtPrice.Text = "50"
                txtDuration.Text = "30"
                chkIsActive.Checked = True
            End If
        End Sub

        Private Sub OnSaveClicked(sender As Object, e As EventArgs)
            Dim name = txtName.Text.Trim()
            If String.IsNullOrWhiteSpace(name) Then
                MessageBox.Show("يرجى إدخال اسم الخدمة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtName.Focus()
                Return
            End If

            If cboCategory.SelectedItem Is Nothing Then
                MessageBox.Show("يرجى اختيار القسم / التصنيف التابعة له الخدمة.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                cboCategory.Focus()
                Return
            End If

            Dim price As Double = 0.0
            If Not Double.TryParse(txtPrice.Text.Trim(), price) OrElse price < 0 Then
                MessageBox.Show("يرجى إدخال سعر صحيح للخدمة (أكبر من أو يساوي صفر).", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtPrice.Focus()
                Return
            End If

            Dim duration As Integer = 30
            If Not Integer.TryParse(txtDuration.Text.Trim(), duration) OrElse duration <= 0 Then
                duration = 30
            End If

            Dim selCat = CType(cboCategory.SelectedItem, ServiceCategory)

            ServiceItem.Name = name
            ServiceItem.CategoryId = selCat.Id
            ServiceItem.CategoryName = selCat.Name
            ServiceItem.Price = price
            ServiceItem.DurationMinutes = duration
            ServiceItem.IsActive = chkIsActive.Checked

            Me.DialogResult = DialogResult.OK
            Me.Close()
        End Sub
    End Class

End Namespace

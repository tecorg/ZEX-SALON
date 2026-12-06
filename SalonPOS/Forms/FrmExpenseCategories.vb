Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Controls
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Helpers
Imports SalonPOS.Models

Namespace SalonPOS.Forms

    Public Class FrmExpenseCategories
        Inherits Form

        Private _repo As New ExpenseRepository()
        Private _selectedCatId As Integer = 0

        Private txtCatName As ZexInputBox
        Private txtDisplayOrder As ZexInputBox
        Private chkActive As CheckBox
        Private btnSave As Button
        Private btnClear As Button
        Private btnDelete As Button
        Private dgvCategories As DataGridView
        Private lblStatusSummary As Label

        Public Sub New()
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "إدارة أقسام وبنود المصروفات"
            Me.Size = New Size(700, 580)
            Me.MinimumSize = New Size(620, 500)
            Me.StartPosition = FormStartPosition.CenterParent
            Me.FormBorderStyle = FormBorderStyle.FixedDialog
            Me.MaximizeBox = False
            Me.MinimizeBox = False
            Me.ShowInTaskbar = False
            Me.RightToLeft = RightToLeft.Yes

            InitializeLayout()
            LoadCategories()
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()
            Me.BackColor = ThemeManager.Background

            ' 1. Luxury Header Card
            Dim pnlHeader As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 70,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 10, 16, 10)
            }

            Dim lblTitle As New Label With {
                .Dock = DockStyle.Top,
                .Height = 28,
                .Text = "أقسام وبنود المصروفات",
                .Font = KufamFontManager.GetBold(13.5F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight
            }

            Dim lblSubtitle As New Label With {
                .Dock = DockStyle.Bottom,
                .Height = 22,
                .Text = "تحكم في أقسام المصروفات بالإمكانية للإضافة، التعديل، والتعطيل لمطابقة حسابات الصالون.",
                .Font = KufamFontManager.GetRegular(9.5F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleRight
            }

            pnlHeader.Controls.Add(lblSubtitle)
            pnlHeader.Controls.Add(lblTitle)

            ' 2. Entry Card (Top Form)
            Dim pnlForm As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 125,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 8, 16, 8),
                .Margin = New Padding(0, 8, 0, 8)
            }

            Dim tblInputs As New TableLayoutPanel With {
                .Dock = DockStyle.Fill,
                .ColumnCount = 3,
                .RowCount = 2,
                .RightToLeft = RightToLeft.Yes
            }
            tblInputs.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 55.0F))
            tblInputs.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 20.0F))
            tblInputs.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
            tblInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 24.0F))
            tblInputs.RowStyles.Add(New RowStyle(SizeType.Absolute, 45.0F))

            ' Labels Row
            Dim lblName As New Label With {.Text = "اسم قسم المصروف:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted, .TextAlign = ContentAlignment.MiddleRight}
            Dim lblOrder As New Label With {.Text = "الترتيب:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted, .TextAlign = ContentAlignment.MiddleRight}
            Dim lblActive As New Label With {.Text = "الحالة:", .Dock = DockStyle.Fill, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted, .TextAlign = ContentAlignment.MiddleRight}

            tblInputs.Controls.Add(lblName, 0, 0)
            tblInputs.Controls.Add(lblOrder, 1, 0)
            tblInputs.Controls.Add(lblActive, 2, 0)

            ' Controls Row
            txtCatName = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 38, .Placeholder = "مثال: بوفيه وضيافة، صيانة أجهزة..."}
            txtDisplayOrder = New ZexInputBox With {.Dock = DockStyle.Fill, .Height = 38, .Placeholder = "1", .Text = "1"}

            Dim pnlActive As New Panel With {.Dock = DockStyle.Fill, .Padding = New Padding(4, 8, 4, 4)}
            chkActive = New CheckBox With {
                .Text = "قسم نشط",
                .Checked = True,
                .Dock = DockStyle.Fill,
                .Font = KufamFontManager.GetRegular(10.5F),
                .ForeColor = ThemeManager.TextColor,
                .Cursor = Cursors.Hand
            }
            pnlActive.Controls.Add(chkActive)

            tblInputs.Controls.Add(txtCatName, 0, 1)
            tblInputs.Controls.Add(txtDisplayOrder, 1, 1)
            tblInputs.Controls.Add(pnlActive, 2, 1)

            ' Action Buttons Bar
            Dim pnlActions As New FlowLayoutPanel With {
                .Dock = DockStyle.Bottom,
                .Height = 42,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight
            }

            btnSave = New Button With {
                .Text = "+ إضافة قسم جديد",
                .Width = 160,
                .Height = 36,
                .Font = KufamFontManager.GetSemiBold(10.5F)
            }
            UIStyleHelper.ApplyPillButton(btnSave, ThemeManager.Accent, ThemeManager.TextDarkOnAccent, 50)
            AddHandler btnSave.Click, AddressOf OnSaveClicked

            btnClear = New Button With {
                .Text = "تفريغ",
                .Width = 90,
                .Height = 36,
                .Font = KufamFontManager.GetRegular(10.0F)
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnClear, ThemeManager.Surface, ThemeManager.TextMuted, ThemeManager.BorderColor, 1)
            AddHandler btnClear.Click, AddressOf ClearForm

            btnDelete = New Button With {
                .Text = "حذف / تعطيل",
                .Width = 140,
                .Height = 36,
                .Font = KufamFontManager.GetRegular(10.0F),
                .Visible = False
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnDelete, Color.FromArgb(40, 20, 20), Color.FromArgb(255, 120, 120), Color.FromArgb(160, 50, 50), 1)
            AddHandler btnDelete.Click, AddressOf OnDeleteClicked

            pnlActions.Controls.Add(btnSave)
            pnlActions.Controls.Add(btnClear)
            pnlActions.Controls.Add(btnDelete)

            pnlForm.Controls.Add(tblInputs)
            pnlForm.Controls.Add(pnlActions)
            tblInputs.BringToFront()

            ' 3. Bottom Bar
            Dim pnlBottom As New Panel With {
                .Dock = DockStyle.Bottom,
                .Height = 52,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 8, 16, 8)
            }

            lblStatusSummary = New Label With {
                .Dock = DockStyle.Right,
                .Width = 350,
                .Height = 36,
                .Font = KufamFontManager.GetRegular(10.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = "إجمالي الأقسام: 0 | النشطة: 0"
            }

            Dim btnClose As New Button With {
                .Dock = DockStyle.Left,
                .Text = "إغلاق وحفظ",
                .Width = 140,
                .Height = 36,
                .Font = KufamFontManager.GetSemiBold(10.5F)
            }
            UIStyleHelper.ApplyPillButton(btnClose, ThemeManager.AmberGlow, Color.FromArgb(18, 18, 22), 50)
            AddHandler btnClose.Click, Sub(s, e)
                                          Me.DialogResult = DialogResult.OK
                                          Me.Close()
                                      End Sub

            pnlBottom.Controls.Add(lblStatusSummary)
            pnlBottom.Controls.Add(btnClose)

            ' 4. DataGrid Container
            Dim pnlGrid As New Panel With {
                .Dock = DockStyle.Fill,
                .Padding = New Padding(16, 10, 16, 10),
                .BackColor = Color.Transparent
            }

            dgvCategories = New DataGridView With {
                .Dock = DockStyle.Fill,
                .AllowUserToAddRows = False,
                .AllowUserToDeleteRows = False,
                .ReadOnly = True,
                .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                .MultiSelect = False,
                .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                .BackgroundColor = ThemeManager.Background,
                .RightToLeft = RightToLeft.Yes
            }
            UIStyleHelper.ApplyDataGridStyle(dgvCategories)
            AddHandler dgvCategories.CellClick, AddressOf OnGridRowSelected
            AddHandler dgvCategories.CellDoubleClick, AddressOf OnGridRowSelected

            pnlGrid.Controls.Add(dgvCategories)

            ' Add to Form in proper docking order
            Me.Controls.Add(pnlGrid)
            Me.Controls.Add(pnlBottom)
            Me.Controls.Add(pnlForm)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub LoadCategories()
            Dim cats = _repo.GetAllCategories(activeOnly:=False)

            dgvCategories.DataSource = Nothing
            dgvCategories.Columns.Clear()
            dgvCategories.AutoGenerateColumns = False

            dgvCategories.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Id", .DataPropertyName = "Id", .HeaderText = "كود", .FillWeight = 40})
            dgvCategories.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Name", .DataPropertyName = "Name", .HeaderText = "اسم قسم المصروف", .FillWeight = 160})
            dgvCategories.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "DisplayOrder", .DataPropertyName = "DisplayOrder", .HeaderText = "الترتيب", .FillWeight = 50})
            dgvCategories.Columns.Add(New DataGridViewCheckBoxColumn With {.Name = "IsActive", .DataPropertyName = "IsActive", .HeaderText = "نشط", .FillWeight = 50})
            dgvCategories.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CreatedAt", .DataPropertyName = "CreatedAt", .HeaderText = "تاريخ الإضافة", .FillWeight = 90, .DefaultCellStyle = New DataGridViewCellStyle With {.Format = "yyyy-MM-dd"}})

            dgvCategories.DataSource = cats

            Dim activeCount = cats.FindAll(Function(c) c.IsActive).Count
            lblStatusSummary.Text = $"إجمالي الأقسام: {cats.Count} | النشطة: {activeCount}"
        End Sub

        Private Sub OnGridRowSelected(sender As Object, e As DataGridViewCellEventArgs)
            If e.RowIndex >= 0 Then
                Dim row = dgvCategories.Rows(e.RowIndex)
                _selectedCatId = Convert.ToInt32(row.Cells("Id").Value)
                txtCatName.Text = row.Cells("Name").Value.ToString()
                txtDisplayOrder.Text = row.Cells("DisplayOrder").Value.ToString()
                chkActive.Checked = Convert.ToBoolean(row.Cells("IsActive").Value)

                btnSave.Text = "✏️ حفظ التعديل"
                btnDelete.Visible = True
            End If
        End Sub

        Private Sub ClearForm(sender As Object, e As EventArgs)
            _selectedCatId = 0
            txtCatName.Clear()
            txtDisplayOrder.Text = (dgvCategories.Rows.Count + 1).ToString()
            chkActive.Checked = True
            btnSave.Text = "+ إضافة قسم جديد"
            btnDelete.Visible = False
        End Sub

        Private Sub OnSaveClicked(sender As Object, e As EventArgs)
            Dim catName = txtCatName.Text.Trim()
            If String.IsNullOrWhiteSpace(catName) Then
                MessageBox.Show("يرجى كتابة اسم قسم المصروف أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtCatName.Focus()
                Return
            End If

            Dim dispOrder As Integer = 1
            Integer.TryParse(txtDisplayOrder.Text, dispOrder)

            Dim cat As New ExpenseCategory With {
                .Id = _selectedCatId,
                .Name = catName,
                .DisplayOrder = dispOrder,
                .IsActive = chkActive.Checked
            }

            Try
                _repo.SaveCategory(cat)
                MessageBox.Show("تم حفظ قسم المصروف بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information)
                ClearForm(Nothing, Nothing)
                LoadCategories()
            Catch ex As Exception
                MessageBox.Show($"تعذر حفظ القسم: {ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Sub

        Private Sub OnDeleteClicked(sender As Object, e As EventArgs)
            If _selectedCatId <= 0 Then Return

            Dim confirm = MessageBox.Show($"هل أنت متأكد من رغبتك في حذف / إيقاف القسم '{txtCatName.Text}'؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            If confirm = DialogResult.Yes Then
                Try
                    Dim hardDeleted = _repo.DeleteCategory(_selectedCatId)
                    If hardDeleted Then
                        MessageBox.Show("تم حذف قسم المصروف نهائياً لعدم وجود حركات سابقة مرتبطة به.", "تم الحذف", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Else
                        MessageBox.Show("تم إيقاف تفعيل القسم (تعطيله) بنجاح للحفاظ على سجل المصروفات السابقة المسجلة به.", "تم التعطيل", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    End If
                    ClearForm(Nothing, Nothing)
                    LoadCategories()
                Catch ex As Exception
                    MessageBox.Show($"حدث خطأ أثناء المعالجة: {ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End If
        End Sub

    End Class

End Namespace

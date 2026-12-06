Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SalonPOS.Controls
Imports SalonPOS.Data
Imports SalonPOS.Data.Repositories
Imports SalonPOS.Helpers
Imports SalonPOS.Models
Imports SalonPOS.Services

Namespace SalonPOS.Forms

    Public Class FrmExpenses
        Inherits Form

        Private expRepo As New ExpenseRepository()

        Private txtAmount As ZexInputBox
        Private cboCategory As ZexComboBox
        Private btnManageCategories As Button
        Private txtNotes As ZexInputBox
        Private btnAddExpense As Button
        Private dgvExpenses As DataGridView
        Private lblTodayTotal As Label
        Private lblTodayCount As Label

        Public Sub New()
            UIStyleHelper.ApplyFormDefaults(Me)
            Me.Text = "إدارة المصروفات اليومية"
            InitializeLayout()
            LoadCategoriesToCombo()
            LoadExpenses()
        End Sub

        Private Sub InitializeLayout()
            Me.Controls.Clear()
            Me.BackColor = ThemeManager.Background

            ' 1. Luxury Header Card with Stats Badges
            Dim pnlHeader As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 56,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(16, 8, 16, 8)
            }

            Dim lblTitle As New Label With {
                .Dock = DockStyle.Right,
                .Width = 320,
                .Text = "تسجيل وإدارة المصروفات اليومية",
                .Font = KufamFontManager.GetBold(13.0F),
                .ForeColor = ThemeManager.AmberGlow,
                .TextAlign = ContentAlignment.MiddleRight
            }

            Dim pnlStats As New FlowLayoutPanel With {
                .Dock = DockStyle.Left,
                .Width = 420,
                .Height = 40,
                .FlowDirection = FlowDirection.LeftToRight,
                .RightToLeft = RightToLeft.Yes,
                .BackColor = Color.Transparent
            }

            lblTodayTotal = New Label With {
                .Height = 36,
                .Width = 220,
                .Font = KufamFontManager.GetBold(11.0F),
                .ForeColor = ThemeManager.Accent,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Text = "إجمالي اليوم: 0.00 ج.م"
            }

            lblTodayCount = New Label With {
                .Height = 36,
                .Width = 160,
                .Font = KufamFontManager.GetRegular(10.5F),
                .ForeColor = ThemeManager.TextMuted,
                .TextAlign = ContentAlignment.MiddleLeft,
                .Text = "العمليات: 0"
            }

            pnlStats.Controls.Add(lblTodayTotal)
            pnlStats.Controls.Add(lblTodayCount)

            pnlHeader.Controls.Add(pnlStats)
            pnlHeader.Controls.Add(lblTitle)

            ' 2. Clean Flow Entry Panel (Right-To-Left Flow)
            Dim pnlEntryCard As New Panel With {
                .Dock = DockStyle.Top,
                .Height = 92,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(14, 8, 14, 8)
            }

            Dim flowEntry As New FlowLayoutPanel With {
                .Dock = DockStyle.Fill,
                .RightToLeft = RightToLeft.Yes,
                .FlowDirection = FlowDirection.LeftToRight,
                .WrapContents = False,
                .AutoScroll = False,
                .BackColor = ThemeManager.Surface
            }

            ' Group 1: Amount (المبلغ)
            Dim pnlA As New Panel With {.Width = 130, .Height = 72, .BackColor = Color.Transparent}
            Dim lblA As New Label With {.Text = "المبلغ (ج.م):", .Dock = DockStyle.Top, .Height = 24, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted}
            txtAmount = New ZexInputBox With {.Dock = DockStyle.Top, .Height = 38, .Placeholder = "0.0"}
            pnlA.Controls.Add(txtAmount)
            pnlA.Controls.Add(lblA)

            ' Group 2: Category (نوع المصروف) + Manage Button
            Dim pnlC As New Panel With {.Width = 320, .Height = 72, .Margin = New Padding(10, 0, 10, 0), .BackColor = Color.Transparent}
            
            Dim pnlCatHeader As New Panel With {.Dock = DockStyle.Top, .Height = 26, .BackColor = Color.Transparent}
            Dim lblC As New Label With {.Text = "نوع المصروف:", .Dock = DockStyle.Right, .Width = 100, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted, .TextAlign = ContentAlignment.MiddleRight}
            
            btnManageCategories = New Button With {
                .Dock = DockStyle.Left,
                .Width = 135,
                .Height = 24,
                .Text = "⚙ إدارة الأقسام",
                .Font = KufamFontManager.GetRegular(9.5F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyButtonFlatWithBorder(btnManageCategories, ThemeManager.SurfaceElevated, ThemeManager.AmberGlow, ThemeManager.BorderColor, 1)
            AddHandler btnManageCategories.Click, AddressOf OnManageCategoriesClicked

            pnlCatHeader.Controls.Add(lblC)
            pnlCatHeader.Controls.Add(btnManageCategories)

            cboCategory = New ZexComboBox With {
                .Dock = DockStyle.Top,
                .Height = 38,
                .Placeholder = "اختر قسم المصروف..."
            }
            pnlC.Controls.Add(cboCategory)
            pnlC.Controls.Add(pnlCatHeader)

            ' Group 3: Notes (ملاحظات وتفاصيل)
            Dim pnlN As New Panel With {.Width = 330, .Height = 72, .Margin = New Padding(10, 0, 10, 0), .BackColor = Color.Transparent}
            Dim lblN As New Label With {.Text = "ملاحظات وتفاصيل:", .Dock = DockStyle.Top, .Height = 24, .Font = KufamFontManager.GetSemiBold(10.5F), .ForeColor = ThemeManager.TextMuted}
            txtNotes = New ZexInputBox With {.Dock = DockStyle.Top, .Height = 38, .Placeholder = "تفاصيل الفاتورة أو المستلزمات..."}
            pnlN.Controls.Add(txtNotes)
            pnlN.Controls.Add(lblN)

            ' Group 4: Add Button
            Dim pnlB As New Panel With {.Width = 160, .Height = 72, .Margin = New Padding(10, 0, 10, 0), .BackColor = Color.Transparent}
            btnAddExpense = New Button With {
                .Text = "+ إضافة مصروف",
                .Dock = DockStyle.Bottom,
                .Height = 38,
                .Font = KufamFontManager.GetSemiBold(11.0F),
                .Cursor = Cursors.Hand
            }
            UIStyleHelper.ApplyPillButton(btnAddExpense, ThemeManager.Accent, ThemeManager.TextDarkOnAccent, 50)
            AddHandler btnAddExpense.Click, AddressOf OnAddExpenseClicked
            pnlB.Controls.Add(btnAddExpense)

            flowEntry.Controls.Add(pnlA)
            flowEntry.Controls.Add(pnlC)
            flowEntry.Controls.Add(pnlN)
            flowEntry.Controls.Add(pnlB)
            pnlEntryCard.Controls.Add(flowEntry)

            ' 3. Grid Container (100% Full-Width)
            Dim pnlGridContainer As New Panel With {
                .Dock = DockStyle.Fill,
                .Padding = New Padding(14),
                .BackColor = Color.Transparent
            }

            dgvExpenses = New DataGridView With {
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
            UIStyleHelper.ApplyDataGridStyle(dgvExpenses)
            pnlGridContainer.Controls.Add(dgvExpenses)

            Me.Controls.Add(pnlGridContainer)
            Me.Controls.Add(pnlEntryCard)
            Me.Controls.Add(pnlHeader)
        End Sub

        Private Sub LoadCategoriesToCombo()
            Dim curText = cboCategory.Text
            cboCategory.Items.Clear()

            Dim catNames = expRepo.GetActiveCategoryNames()
            If catNames.Count = 0 Then
                ' Default fallback
                catNames = New List(Of String)(New String() {"أدوات ومستلزمات", "مياه وكهرباء", "شاي وقهوة وضيافة", "صيانة ونظافة", "إيجار ومرافق", "مصروفات إدارية", "أخرى"})
            End If

            For Each c In catNames
                cboCategory.Items.Add(c)
            Next

            If Not String.IsNullOrEmpty(curText) AndAlso cboCategory.Items.Contains(curText) Then
                cboCategory.Text = curText
            ElseIf cboCategory.Items.Count > 0 Then
                cboCategory.SelectedIndex = 0
            End If
        End Sub

        Private Sub LoadExpenses()
            Using conn = DbConnectionFactory.CreateConnection()
                Using cmd = conn.CreateCommand()
                    cmd.CommandText = "
                        SELECT Id AS 'الكود',
                               Category AS 'نوع المصروف',
                               Amount AS 'المبلغ (ج.م)',
                               Notes AS 'ملاحظات',
                               CreatedAt AS 'التاريخ والوقت'
                        FROM Expenses
                        WHERE date(CreatedAt) = date('now', 'localtime')
                        ORDER BY Id DESC;
                    "
                    Dim dt As New System.Data.DataTable()
                    dt.Load(cmd.ExecuteReader())
                    dgvExpenses.DataSource = dt

                    ' Format columns
                    If dgvExpenses.Columns.Contains("الكود") Then
                        dgvExpenses.Columns("الكود").FillWeight = 40
                    End If
                    If dgvExpenses.Columns.Contains("المبلغ (ج.م)") Then
                        dgvExpenses.Columns("المبلغ (ج.م)").DefaultCellStyle.Format = "N2"
                        dgvExpenses.Columns("المبلغ (ج.م)").DefaultCellStyle.ForeColor = ThemeManager.AmberGlow
                        dgvExpenses.Columns("المبلغ (ج.م)").FillWeight = 70
                    End If
                    If dgvExpenses.Columns.Contains("نوع المصروف") Then
                        dgvExpenses.Columns("نوع المصروف").FillWeight = 110
                    End If
                    If dgvExpenses.Columns.Contains("ملاحظات") Then
                        dgvExpenses.Columns("ملاحظات").FillWeight = 180
                    End If
                    If dgvExpenses.Columns.Contains("التاريخ والوقت") Then
                        dgvExpenses.Columns("التاريخ والوقت").FillWeight = 90
                    End If

                    ' Calculate summary
                    Dim total As Double = 0.0
                    For Each row As System.Data.DataRow In dt.Rows
                        If row("المبلغ (ج.م)") IsNot DBNull.Value Then
                            total += Convert.ToDouble(row("المبلغ (ج.م)"))
                        End If
                    Next

                    lblTodayTotal.Text = $"إجمالي اليوم: {total:N2} ج.م"
                    lblTodayCount.Text = $"العمليات: {dt.Rows.Count}"
                End Using
            End Using
        End Sub

        Private Sub OnManageCategoriesClicked(sender As Object, e As EventArgs)
            Using frm As New FrmExpenseCategories()
                If frm.ShowDialog(Me) = DialogResult.OK Then
                    Dim prev = cboCategory.Text
                    LoadCategoriesToCombo()
                    If Not String.IsNullOrEmpty(prev) AndAlso cboCategory.Items.Contains(prev) Then
                        cboCategory.Text = prev
                    End If
                End If
            End Using
        End Sub

        Private Sub OnAddExpenseClicked(sender As Object, e As EventArgs)
            Dim amt As Double = 0
            If Not Double.TryParse(txtAmount.Text, amt) OrElse amt <= 0 Then
                MessageBox.Show("يرجى إدخال مبلغ صحيح أكبر من الصفر.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                txtAmount.Focus()
                Return
            End If

            If cboCategory.SelectedItem Is Nothing AndAlso String.IsNullOrWhiteSpace(cboCategory.Text) Then
                MessageBox.Show("يرجى تحديد أو اختيار نوع المصروف أولاً.", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                cboCategory.Focus()
                Return
            End If

            Dim activeShift = AuthService.CurrentShift
            Dim shiftId As Integer = If(activeShift IsNot Nothing, activeShift.Id, 1)
            Dim userId As Integer = If(AuthService.CurrentUser IsNot Nothing, AuthService.CurrentUser.Id, 1)

            Dim catName As String = If(cboCategory.SelectedItem IsNot Nothing, cboCategory.SelectedItem.ToString(), cboCategory.Text.Trim())
            Dim noteStr As String = txtNotes.Text.Trim()
            Dim userName As String = If(AuthService.CurrentUser IsNot Nothing, AuthService.CurrentUser.DisplayName, "مستخدم")

            expRepo.AddExpense(New Expense With {
                .Amount = amt,
                .Category = catName,
                .Notes = noteStr,
                .ShiftId = shiftId,
                .CreatedByUserId = userId
            })

            ActivityLogRepository.Log(userId, userName, "تسجيل مصروف", $"تم إضافة مصروف بقيمة {amt:N2} ج.م (البند: {catName} - ملاحظات: {noteStr})")

            txtAmount.Text = ""
            txtNotes.Text = ""
            MessageBox.Show("تم تسجيل المصروف بنجاح!", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information)
            LoadExpenses()
        End Sub

    End Class

End Namespace

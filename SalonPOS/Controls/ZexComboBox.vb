Imports System
Imports System.Collections
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Text
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Pure-GDI+ ZEX DropDown ComboBox.
    ''' Eliminates WinForms native white ComboBox rectangles completely.
    ''' Features: Rounded pill/box shape, translucent dark obsidian background,
    ''' blurred neon orange/amber glow on hover and focus, custom gold chevron,
    ''' native Arabic RTL alignment with Kufam typography, and a custom dark popup menu.
    ''' </summary>
    Public Class ZexComboBox
        Inherits UserControl

        Private _items As ZexComboBoxItemCollection
        Private _selectedIndex As Integer = -1
        Private _isHovered As Boolean = False
        Private _isFocused As Boolean = False
        Private _isDroppedDown As Boolean = False
        Private _cornerRadius As Integer = 50
        Private _placeholder As String = "اختر من القائمة..."
        Private _glowColor As Color = Color.FromArgb(230, 81, 0)
        Private _amberColor As Color = Color.FromArgb(194, 65, 12)
        Private _dropDown As ToolStripDropDown

        Public Event SelectedIndexChanged As EventHandler
        Public Event DropDownOpened As EventHandler
        Public Event DropDownClosed As EventHandler

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw Or ControlStyles.Selectable Or ControlStyles.SupportsTransparentBackColor, True)
            Me.DoubleBuffered = True
            Me.Height = 38
            Me.Width = 220
            Me.BackColor = Color.Transparent
            Me.RightToLeft = RightToLeft.Yes
            Me.Cursor = Cursors.Hand
            Me.Font = KufamFontManager.GetRegular(10.5F)

            _items = New ZexComboBoxItemCollection(Me)
            InitializeDropDown()
        End Sub

        Private Sub InitializeDropDown()
            _dropDown = New ToolStripDropDown With {
                .AutoClose = True,
                .RightToLeft = RightToLeft.Yes,
                .DropShadowEnabled = True,
                .BackColor = ThemeManager.Surface,
                .Padding = New Padding(4),
                .Margin = Padding.Empty
            }
            _dropDown.Renderer = New ZexMenuRenderer()

            AddHandler _dropDown.Opened, Sub(s, e)
                                             _isDroppedDown = True
                                             Me.Invalidate()
                                             RaiseEvent DropDownOpened(Me, EventArgs.Empty)
                                         End Sub

            AddHandler _dropDown.Closed, Sub(s, e)
                                             _isDroppedDown = False
                                             Me.Invalidate()
                                             RaiseEvent DropDownClosed(Me, EventArgs.Empty)
                                         End Sub
        End Sub

        Public Property CornerRadius As Integer
            Get
                Return _cornerRadius
            End Get
            Set(value As Integer)
                _cornerRadius = Math.Max(2, value)
                Me.Invalidate()
            End Set
        End Property

        Public Property Placeholder As String
            Get
                Return _placeholder
            End Get
            Set(value As String)
                _placeholder = value
                Me.Invalidate()
            End Set
        End Property

        Public ReadOnly Property Items As ZexComboBoxItemCollection
            Get
                Return _items
            End Get
        End Property

        Public Property SelectedIndex As Integer
            Get
                Return _selectedIndex
            End Get
            Set(value As Integer)
                If value < -1 OrElse value >= _items.Count Then value = -1
                If _selectedIndex <> value Then
                    _selectedIndex = value
                    Me.Invalidate()
                    RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
                End If
            End Set
        End Property

        Public Property SelectedItem As Object
            Get
                If _selectedIndex >= 0 AndAlso _selectedIndex < _items.Count Then
                    Return _items(_selectedIndex)
                End If
                Return Nothing
            End Get
            Set(value As Object)
                If value Is Nothing Then
                    Me.SelectedIndex = -1
                Else
                    Dim idx = _items.IndexOf(value)
                    If idx >= 0 Then
                        Me.SelectedIndex = idx
                    Else
                        ' Try match by string
                        For i As Integer = 0 To _items.Count - 1
                            If String.Equals(_items(i).ToString(), value.ToString(), StringComparison.OrdinalIgnoreCase) Then
                                Me.SelectedIndex = i
                                Return
                            End If
                        Next
                        Me.SelectedIndex = -1
                    End If
                End If
            End Set
        End Property

        Public Overrides Property Text As String
            Get
                If Me.SelectedItem IsNot Nothing Then
                    Return Me.SelectedItem.ToString()
                End If
                Return ""
            End Get
            Set(value As String)
                If String.IsNullOrEmpty(value) Then
                    Me.SelectedIndex = -1
                Else
                    For i As Integer = 0 To _items.Count - 1
                        If String.Equals(_items(i).ToString(), value, StringComparison.OrdinalIgnoreCase) Then
                            Me.SelectedIndex = i
                            Return
                        End If
                    Next
                    ' Not found in list: keep index -1 but redraw
                    _selectedIndex = -1
                    Me.Invalidate()
                End If
            End Set
        End Property

        Public Function FindString(str As String) As Integer
            If String.IsNullOrEmpty(str) Then Return -1
            For i As Integer = 0 To _items.Count - 1
                If _items(i).ToString().StartsWith(str, StringComparison.OrdinalIgnoreCase) Then
                    Return i
                End If
            Next
            Return -1
        End Function

        Public Function FindStringExact(str As String) As Integer
            If String.IsNullOrEmpty(str) Then Return -1
            For i As Integer = 0 To _items.Count - 1
                If String.Equals(_items(i).ToString(), str, StringComparison.OrdinalIgnoreCase) Then
                    Return i
                End If
            Next
            Return -1
        End Function

        ' Compatibility shim
        Public ReadOnly Property InnerComboBox As ComboBox
            Get
                Return Nothing
            End Get
        End Property

        ' =========================================================================
        ' DROPDOWN LOGIC
        ' =========================================================================

        Public Sub ShowDropDown()
            If _items.Count = 0 Then Return

            Dim targetWidth As Integer = Math.Max(Me.Width - 6, 180)
            _dropDown.Items.Clear()
            For i As Integer = 0 To _items.Count - 1
                Dim itemObj = _items(i)
                Dim itemText = If(itemObj IsNot Nothing, itemObj.ToString(), "")
                Dim isSelected = (i = _selectedIndex)

                Dim menuItem As New ToolStripMenuItem With {
                    .Text = itemText,
                    .Font = If(isSelected, KufamFontManager.GetBold(10.5F), KufamFontManager.GetRegular(10.5F)),
                    .ForeColor = If(isSelected, _amberColor, ThemeManager.TextColor),
                    .RightToLeft = RightToLeft.Yes,
                    .AutoSize = False,
                    .Height = 36,
                    .Width = targetWidth - 8,
                    .Tag = i,
                    .TextAlign = ContentAlignment.MiddleLeft,
                    .Padding = New Padding(10, 4, 10, 4)
                }

                Dim capturedIndex = i
                AddHandler menuItem.Click, Sub(s, e)
                                               Me.SelectedIndex = capturedIndex
                                           End Sub

                _dropDown.Items.Add(menuItem)
            Next

            _dropDown.MinimumSize = New Size(targetWidth, 0)
            Dim screenPt = Me.PointToScreen(New Point(3, Me.Height - 1))
            _dropDown.Show(screenPt, ToolStripDropDownDirection.BelowRight)
        End Sub

        Public Sub CloseDropDown()
            If _dropDown IsNot Nothing AndAlso _dropDown.Visible Then
                _dropDown.Close()
            End If
        End Sub

        ' =========================================================================
        ' MOUSE & KEYBOARD EVENTS
        ' =========================================================================

        Protected Overrides Sub OnClick(e As EventArgs)
            MyBase.OnClick(e)
            Me.Focus()
            If _isDroppedDown Then
                CloseDropDown()
            Else
                ShowDropDown()
            End If
        End Sub

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            _isHovered = False
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnGotFocus(e As EventArgs)
            MyBase.OnGotFocus(e)
            _isFocused = True
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnLostFocus(e As EventArgs)
            MyBase.OnLostFocus(e)
            _isFocused = False
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            Select Case e.KeyCode
                Case Keys.Down
                    If e.Alt Then
                        ShowDropDown()
                    ElseIf _selectedIndex < _items.Count - 1 Then
                        Me.SelectedIndex += 1
                    End If
                    e.Handled = True
                Case Keys.Up
                    If _selectedIndex > 0 Then
                        Me.SelectedIndex -= 1
                    End If
                    e.Handled = True
                Case Keys.Enter, Keys.Space
                    ShowDropDown()
                    e.Handled = True
                Case Keys.Escape
                    CloseDropDown()
                    e.Handled = True
            End Select
        End Sub

        ' =========================================================================
        ' PAINTING
        ' =========================================================================

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit

            Dim glowMargin = 3
            Dim drawRect = New Rectangle(glowMargin, glowMargin, Me.Width - (glowMargin * 2) - 1, Me.Height - (glowMargin * 2) - 1)
            Dim rad = Math.Min(_cornerRadius, drawRect.Height \ 2)

            Using path = GetRoundedPath(drawRect, rad)
                ' 1. Fill Contrast Dark Surface Background
                Using brFill As New SolidBrush(ThemeManager.Surface)
                    g.FillPath(brFill, path)
                End Using

                ' 2. Border & Glow
                If _isFocused OrElse _isDroppedDown Then
                    ' Firm Active Glow
                    Using pBlur1 As New Pen(Color.FromArgb(45, _glowColor), 6.0F)
                        g.DrawPath(pBlur1, path)
                    End Using
                    Using pBlur2 As New Pen(Color.FromArgb(110, _amberColor), 3.0F)
                        g.DrawPath(pBlur2, path)
                    End Using
                    Using pSharp As New Pen(_glowColor, 1.8F)
                        g.DrawPath(pSharp, path)
                    End Using
                ElseIf _isHovered Then
                    ' Hover Glow
                    Using pBlur1 As New Pen(Color.FromArgb(35, _glowColor), 5.0F)
                        g.DrawPath(pBlur1, path)
                    End Using
                    Using pBlur2 As New Pen(Color.FromArgb(85, _amberColor), 2.5F)
                        g.DrawPath(pBlur2, path)
                    End Using
                    Using pEdge As New Pen(Color.FromArgb(220, _glowColor), 1.2F)
                        g.DrawPath(pEdge, path)
                    End Using
                Else
                    ' Clean Inactive Border
                    Using pNormal As New Pen(ThemeManager.BorderColor, 1.0F)
                        g.DrawPath(pNormal, path)
                    End Using
                End If

                ' 3. Draw Text (Right-To-Left)
                Dim displayStr = If(_selectedIndex >= 0 AndAlso _selectedIndex < _items.Count, _items(_selectedIndex).ToString(), _placeholder)
                Dim isPlaceholder = (_selectedIndex < 0)
                Dim textColor = If(isPlaceholder, ThemeManager.TextMuted, ThemeManager.TextColor)

                ' Text area: between chevron on left and right edge
                Dim leftArrowWidth = 36
                Dim textX = drawRect.X + leftArrowWidth
                Dim textWidth = drawRect.Width - leftArrowWidth - Math.Max(12, rad \ 2)
                Dim textRect = New Rectangle(textX, drawRect.Y, textWidth, drawRect.Height)

                Using brText As New SolidBrush(textColor),
                      sf As New StringFormat With {
                          .Alignment = StringAlignment.Far,
                          .LineAlignment = StringAlignment.Center,
                          .FormatFlags = StringFormatFlags.NoWrap,
                          .Trimming = StringTrimming.EllipsisCharacter
                      }
                    Dim fontToUse = If(isPlaceholder, KufamFontManager.GetRegular(10.0F), KufamFontManager.GetSemiBold(10.5F))
                    g.DrawString(displayStr, fontToUse, brText, textRect, sf)
                End Using

                ' 4. Draw Custom Gold Chevron Arrow (On the Left side in RTL)
                Dim arrowCenterX = drawRect.X + (leftArrowWidth \ 2)
                Dim arrowCenterY = drawRect.Y + (drawRect.Height \ 2)

                Using pArrow As New Pen(_amberColor, 2.0F)
                    pArrow.StartCap = LineCap.Round
                    pArrow.EndCap = LineCap.Round
                    If _isDroppedDown Then
                        ' Arrow pointing UP
                        g.DrawLine(pArrow, arrowCenterX - 5, arrowCenterY + 2, arrowCenterX, arrowCenterY - 3)
                        g.DrawLine(pArrow, arrowCenterX, arrowCenterY - 3, arrowCenterX + 5, arrowCenterY + 2)
                    Else
                        ' Arrow pointing DOWN
                        g.DrawLine(pArrow, arrowCenterX - 5, arrowCenterY - 3, arrowCenterX, arrowCenterY + 2)
                        g.DrawLine(pArrow, arrowCenterX, arrowCenterY + 2, arrowCenterX + 5, arrowCenterY - 3)
                    End If
                End Using
            End Using
        End Sub

        Private Function GetRoundedPath(rect As Rectangle, radius As Integer) As GraphicsPath
            Dim path As New GraphicsPath()
            Dim d As Integer = radius * 2
            If d > rect.Height Then d = rect.Height
            If d > rect.Width Then d = rect.Width

            path.AddArc(rect.X, rect.Y, d, d, 180, 90)
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90)
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90)
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90)
            path.CloseFigure()
            Return path
        End Function

    End Class

    ' =========================================================================
    ' LUXURY ZEX MENU RENDERER
    ' =========================================================================

    Public Class ZexMenuRenderer
        Inherits ToolStripProfessionalRenderer

        Public Sub New()
            MyBase.New(New ZexColorTable())
        End Sub

        Protected Overrides Sub OnRenderToolStripBorder(e As ToolStripRenderEventArgs)
            Using pBorder As New Pen(Color.FromArgb(230, 81, 0), 1.5F)
                Dim r = e.AffectedBounds
                e.Graphics.DrawRectangle(pBorder, 0, 0, r.Width - 1, r.Height - 1)
            End Using
        End Sub

        Protected Overrides Sub OnRenderMenuItemBackground(e As ToolStripItemRenderEventArgs)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            Dim rect = New Rectangle(2, 1, e.Item.Width - 4, e.Item.Height - 2)

            If e.Item.Selected OrElse e.Item.Pressed Then
                ' Rich Warm Amber Glow on Hover
                Using brHover As New SolidBrush(Color.FromArgb(255, 237, 213)),
                      pHoverBorder As New Pen(Color.FromArgb(180, 230, 81, 0), 1.0F)
                    g.FillRectangle(brHover, rect)
                    g.DrawRectangle(pHoverBorder, rect)
                End Using
            Else
                Using brNormal As New SolidBrush(ThemeManager.Surface)
                    g.FillRectangle(brNormal, rect)
                End Using
            End If
        End Sub

        Protected Overrides Sub OnRenderItemText(e As ToolStripItemTextRenderEventArgs)
            e.TextColor = If(e.Item.Selected, Color.FromArgb(194, 65, 12), ThemeManager.TextColor)
            MyBase.OnRenderItemText(e)
        End Sub
    End Class

    Public Class ZexColorTable
        Inherits ProfessionalColorTable

        Public Overrides ReadOnly Property ToolStripDropDownBackground As Color
            Get
                Return ThemeManager.Surface
            End Get
        End Property

        Public Overrides ReadOnly Property MenuBorder As Color
            Get
                Return Color.FromArgb(230, 81, 0)
            End Get
        End Property

        Public Overrides ReadOnly Property MenuItemBorder As Color
            Get
                Return Color.FromArgb(230, 81, 0)
            End Get
        End Property

        Public Overrides ReadOnly Property MenuItemSelected As Color
            Get
                Return Color.FromArgb(255, 237, 213)
            End Get
        End Property

        Public Overrides ReadOnly Property MenuItemSelectedGradientBegin As Color
            Get
                Return Color.FromArgb(255, 237, 213)
            End Get
        End Property

        Public Overrides ReadOnly Property MenuItemSelectedGradientEnd As Color
            Get
                Return Color.FromArgb(255, 237, 213)
            End Get
        End Property
    End Class

    ' =========================================================================
    ' COLLECTION SUPPORT
    ' =========================================================================

    Public Class ZexComboBoxItemCollection
        Implements IList

        Private _owner As ZexComboBox
        Private _innerList As New List(Of Object)()

        Public Sub New(owner As ZexComboBox)
            _owner = owner
        End Sub

        Public ReadOnly Property Count As Integer Implements ICollection.Count
            Get
                Return _innerList.Count
            End Get
        End Property

        Public ReadOnly Property IsReadOnly As Boolean Implements IList.IsReadOnly
            Get
                Return False
            End Get
        End Property

        Public ReadOnly Property IsFixedSize As Boolean Implements IList.IsFixedSize
            Get
                Return False
            End Get
        End Property

        Public ReadOnly Property IsSynchronized As Boolean Implements ICollection.IsSynchronized
            Get
                Return False
            End Get
        End Property

        Public ReadOnly Property SyncRoot As Object Implements ICollection.SyncRoot
            Get
                Return Me
            End Get
        End Property

        Default Public Property Item(index As Integer) As Object Implements IList.Item
            Get
                Return _innerList(index)
            End Get
            Set(value As Object)
                _innerList(index) = value
                _owner.Invalidate()
            End Set
        End Property

        Public Function Add(item As Object) As Integer Implements IList.Add
            _innerList.Add(item)
            _owner.Invalidate()
            Return _innerList.Count - 1
        End Function

        Public Sub AddRange(items As Object())
            If items IsNot Nothing Then
                _innerList.AddRange(items)
                _owner.Invalidate()
            End If
        End Sub

        Public Sub AddRange(items As IEnumerable)
            If items IsNot Nothing Then
                For Each itm In items
                    _innerList.Add(itm)
                Next
                _owner.Invalidate()
            End If
        End Sub

        Public Sub Clear() Implements IList.Clear
            _innerList.Clear()
            _owner.SelectedIndex = -1
            _owner.Invalidate()
        End Sub

        Public Function Contains(value As Object) As Boolean Implements IList.Contains
            Return _innerList.Contains(value)
        End Function

        Public Function IndexOf(value As Object) As Integer Implements IList.IndexOf
            Return _innerList.IndexOf(value)
        End Function

        Public Sub Insert(index As Integer, value As Object) Implements IList.Insert
            _innerList.Insert(index, value)
            _owner.Invalidate()
        End Sub

        Public Sub Remove(value As Object) Implements IList.Remove
            Dim idx = _innerList.IndexOf(value)
            If idx >= 0 Then
                RemoveAt(idx)
            End If
        End Sub

        Public Sub RemoveAt(index As Integer) Implements IList.RemoveAt
            _innerList.RemoveAt(index)
            If _owner.SelectedIndex = index Then
                _owner.SelectedIndex = -1
            ElseIf _owner.SelectedIndex > index Then
                _owner.SelectedIndex -= 1
            End If
            _owner.Invalidate()
        End Sub

        Public Sub CopyTo(array As Array, index As Integer) Implements ICollection.CopyTo
            DirectCast(_innerList, ICollection).CopyTo(array, index)
        End Sub

        Public Function GetEnumerator() As IEnumerator Implements IEnumerable.GetEnumerator
            Return _innerList.GetEnumerator()
        End Function
    End Class

End Namespace

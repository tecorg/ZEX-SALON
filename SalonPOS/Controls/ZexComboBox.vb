Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Pill-Shaped DropDown ComboBox for ZEX SALON.
    ''' Features: All Corner Radius 50px (pill shape), translucent dark background,
    ''' blurred neon orange glow on hover, firm neon glow on focus,
    ''' custom dark dropdown items, and custom gold arrow.
    ''' Eliminates white backgrounds and white strokes completely.
    ''' </summary>
    Public Class ZexComboBox
        Inherits UserControl

        Private WithEvents _innerCombo As ComboBox
        Private _isHovered As Boolean = False
        Private _isFocused As Boolean = False
        Private _cornerRadius As Integer = 50
        Private _glowColor As Color = Color.FromArgb(230, 81, 0)
        Private _amberColor As Color = Color.FromArgb(255, 184, 77)

        Public Event SelectedIndexChanged As EventHandler

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Height = 38
            Me.Width = 220
            Me.BackColor = Color.Transparent
            Me.RightToLeft = RightToLeft.Yes
            Me.Padding = New Padding(18, 5, 34, 5)

            _innerCombo = New ComboBox With {
                .DropDownStyle = ComboBoxStyle.DropDownList,
                .FlatStyle = FlatStyle.Flat,
                .BackColor = Color.FromArgb(22, 22, 26),
                .ForeColor = ThemeManager.TextColor,
                .Font = KufamFontManager.GetRegular(11.0F),
                .RightToLeft = RightToLeft.Yes,
                .Dock = DockStyle.Fill,
                .DrawMode = DrawMode.OwnerDrawFixed,
                .ItemHeight = 28
            }

            AddHandler _innerCombo.MouseEnter, AddressOf OnInnerMouseEnter
            AddHandler _innerCombo.MouseLeave, AddressOf OnInnerMouseLeave
            AddHandler _innerCombo.GotFocus, AddressOf OnInnerGotFocus
            AddHandler _innerCombo.LostFocus, AddressOf OnInnerLostFocus
            AddHandler _innerCombo.SelectedIndexChanged, AddressOf OnInnerSelectedIndexChanged
            AddHandler _innerCombo.DrawItem, AddressOf OnInnerDrawItem

            Me.Controls.Add(_innerCombo)
        End Sub

        Public Property CornerRadius As Integer
            Get
                Return _cornerRadius
            End Get
            Set(value As Integer)
                _cornerRadius = Math.Max(4, value)
                Me.Invalidate()
            End Set
        End Property

        Public ReadOnly Property Items As ComboBox.ObjectCollection
            Get
                Return _innerCombo.Items
            End Get
        End Property

        Public Property SelectedIndex As Integer
            Get
                Return _innerCombo.SelectedIndex
            End Get
            Set(value As Integer)
                _innerCombo.SelectedIndex = value
                Me.Invalidate()
            End Set
        End Property

        Public Property SelectedItem As Object
            Get
                Return _innerCombo.SelectedItem
            End Get
            Set(value As Object)
                _innerCombo.SelectedItem = value
                Me.Invalidate()
            End Set
        End Property

        Public Overrides Property Text As String
            Get
                Return _innerCombo.Text
            End Get
            Set(value As String)
                _innerCombo.Text = value
                Me.Invalidate()
            End Set
        End Property

        Public ReadOnly Property InnerComboBox As ComboBox
            Get
                Return _innerCombo
            End Get
        End Property

        Protected Overrides Sub OnMouseEnter(e As EventArgs)
            MyBase.OnMouseEnter(e)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnMouseLeave(e As EventArgs)
            MyBase.OnMouseLeave(e)
            If Not Me.ClientRectangle.Contains(Me.PointToClient(Cursor.Position)) Then
                _isHovered = False
                Me.Invalidate()
            End If
        End Sub

        Private Sub OnInnerMouseEnter(sender As Object, e As EventArgs)
            _isHovered = True
            Me.Invalidate()
        End Sub

        Private Sub OnInnerMouseLeave(sender As Object, e As EventArgs)
            If Not Me.ClientRectangle.Contains(Me.PointToClient(Cursor.Position)) Then
                _isHovered = False
                Me.Invalidate()
            End If
        End Sub

        Private Sub OnInnerGotFocus(sender As Object, e As EventArgs)
            _isFocused = True
            Me.Invalidate()
        End Sub

        Private Sub OnInnerLostFocus(sender As Object, e As EventArgs)
            _isFocused = False
            Me.Invalidate()
        End Sub

        Private Sub OnInnerSelectedIndexChanged(sender As Object, e As EventArgs)
            RaiseEvent SelectedIndexChanged(Me, EventArgs.Empty)
            Me.Invalidate()
        End Sub

        Private Sub OnInnerDrawItem(sender As Object, e As DrawItemEventArgs)
            If e.Index < 0 Then Return

            Dim isSelected = (e.State And DrawItemState.Selected) = DrawItemState.Selected
            Dim bgCol = If(isSelected, Color.FromArgb(55, 35, 20), Color.FromArgb(26, 26, 30))
            Dim fgCol = If(isSelected, ThemeManager.AmberGlow, ThemeManager.TextColor)

            Using brBg As New SolidBrush(bgCol),
                  brFg As New SolidBrush(fgCol),
                  sf As New StringFormat With {.Alignment = StringAlignment.Far, .LineAlignment = StringAlignment.Center}
                e.Graphics.FillRectangle(brBg, e.Bounds)
                Dim itemText = _innerCombo.Items(e.Index).ToString()
                Dim textRect = New Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 16, e.Bounds.Height)
                e.Graphics.DrawString(itemText, KufamFontManager.GetRegular(10.5F), brFg, textRect, sf)
            End Using
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If _innerCombo Is Nothing Then Return
            Dim rad = Math.Min(_cornerRadius, Me.Height \ 2)
            Me.Padding = New Padding(rad + 4, Math.Max(2, (Me.Height - _innerCombo.Height) \ 2), rad + 18, Math.Max(2, (Me.Height - _innerCombo.Height) \ 2))
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality

            Dim glowMargin = 3
            Dim drawRect = New Rectangle(glowMargin, glowMargin, Me.Width - (glowMargin * 2) - 1, Me.Height - (glowMargin * 2) - 1)
            Dim rad = Math.Min(_cornerRadius, drawRect.Height \ 2)

            Using path = GetRoundedPath(drawRect, rad)
                ' 1. Fill Translucent Dark Background
                Using brFill As New SolidBrush(Color.FromArgb(200, 22, 22, 26))
                    g.FillPath(brFill, path)
                End Using

                ' 2. Border & Neon Illumination
                If _isFocused Then
                    ' تثبيت النيون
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
                    ' مرور الماوس بتمويه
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
                    Using pNormal As New Pen(Color.FromArgb(60, 60, 68), 1.0F)
                        g.DrawPath(pNormal, path)
                    End Using
                End If

                ' 3. Custom Gold Dropdown Arrow (Left side in RTL)
                Dim arrowX = drawRect.X + rad - 2
                Dim arrowY = drawRect.Y + (drawRect.Height \ 2) - 3
                Using pArrow As New Pen(ThemeManager.AmberGlow, 2.0F)
                    g.DrawLine(pArrow, arrowX, arrowY, arrowX + 5, arrowY + 5)
                    g.DrawLine(pArrow, arrowX + 5, arrowY + 5, arrowX + 10, arrowY)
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

End Namespace
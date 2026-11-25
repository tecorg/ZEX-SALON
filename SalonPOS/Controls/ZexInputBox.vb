Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Pill-Shaped Input Box for ZEX SALON.
    ''' Features: All Corner Radius 50px (pill shape), translucent dark background,
    ''' blurred neon orange glow on mouse hover, and persistent neon glow when active/focused.
    ''' Eliminates harsh white strokes completely.
    ''' </summary>
    Public Class ZexInputBox
        Inherits UserControl

        Private WithEvents _innerBox As TextBox
        Private _isHovered As Boolean = False
        Private _isFocused As Boolean = False
        Private _cornerRadius As Integer = 50
        Private _placeholder As String = ""
        Private _glowColor As Color = Color.FromArgb(230, 81, 0)
        Private _amberColor As Color = Color.FromArgb(255, 184, 77)

        Public Event InputTextChanged As EventHandler
        Public Event InputKeyDown As KeyEventHandler

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Height = 38
            Me.Width = 200
            Me.BackColor = Color.Transparent
            Me.RightToLeft = RightToLeft.Yes
            Me.Padding = New Padding(16, 7, 16, 7)

            _innerBox = New TextBox With {
                .BorderStyle = BorderStyle.None,
                .BackColor = Color.FromArgb(22, 22, 26),
                .ForeColor = ThemeManager.TextColor,
                .Font = KufamFontManager.GetRegular(11.0F),
                .RightToLeft = RightToLeft.Yes,
                .TextAlign = HorizontalAlignment.Right,
                .Dock = DockStyle.Fill
            }

            AddHandler _innerBox.MouseEnter, AddressOf OnInnerMouseEnter
            AddHandler _innerBox.MouseLeave, AddressOf OnInnerMouseLeave
            AddHandler _innerBox.GotFocus, AddressOf OnInnerGotFocus
            AddHandler _innerBox.LostFocus, AddressOf OnInnerLostFocus
            AddHandler _innerBox.TextChanged, AddressOf OnInnerTextChanged
            AddHandler _innerBox.KeyDown, AddressOf OnInnerKeyDown

            Me.Controls.Add(_innerBox)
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

        Public Overrides Property Text As String
            Get
                Return _innerBox.Text
            End Get
            Set(value As String)
                _innerBox.Text = value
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

        Public Property ReadOnlyBox As Boolean
            Get
                Return _innerBox.ReadOnly
            End Get
            Set(value As Boolean)
                _innerBox.ReadOnly = value
            End Set
        End Property

        Public ReadOnly Property InnerTextBox As TextBox
            Get
                Return _innerBox
            End Get
        End Property

        Public Sub Clear()
            _innerBox.Clear()
        End Sub

        Public Shadows Sub Focus()
            _innerBox.Focus()
        End Sub

        Public Sub SelectAll()
            _innerBox.SelectAll()
        End Sub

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

        Private Sub OnInnerTextChanged(sender As Object, e As EventArgs)
            RaiseEvent InputTextChanged(Me, EventArgs.Empty)
            Me.Invalidate()
        End Sub

        Private Sub OnInnerKeyDown(sender As Object, e As KeyEventArgs)
            RaiseEvent InputKeyDown(Me, e)
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If _innerBox Is Nothing Then Return
            ' Ensure inner box has proportional padding based on capsule radius
            Dim rad = Math.Min(_cornerRadius, Me.Height \ 2)
            Me.Padding = New Padding(rad + 4, Math.Max(2, (Me.Height - _innerBox.Height) \ 2), rad + 4, Math.Max(2, (Me.Height - _innerBox.Height) \ 2))
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnPaint(e As PaintEventArgs)
            MyBase.OnPaint(e)
            Dim g = e.Graphics
            g.SmoothingMode = SmoothingMode.AntiAlias
            g.PixelOffsetMode = PixelOffsetMode.HighQuality

            ' Calculate capsule rounded rectangle bounds (leaving 3px margin for outer glow blur)
            Dim glowMargin = 3
            Dim drawRect = New Rectangle(glowMargin, glowMargin, Me.Width - (glowMargin * 2) - 1, Me.Height - (glowMargin * 2) - 1)
            Dim rad = Math.Min(_cornerRadius, drawRect.Height \ 2)

            Using path = GetRoundedPath(drawRect, rad)
                ' 1. Fill Translucent Dark Background (وتخلي الشيب شفاف)
                Using brFill As New SolidBrush(Color.FromArgb(200, 22, 22, 26))
                    g.FillPath(brFill, path)
                End Using

                ' 2. Border & Neon Illumination
                If _isFocused Then
                    ' حالة التثبيت: تثبيت النيون البرتقالي عالي السطوع على مستوى البرنامج
                    ' Outer Blur Pass 1
                    Using pBlur1 As New Pen(Color.FromArgb(45, _glowColor), 6.0F)
                        g.DrawPath(pBlur1, path)
                    End Using
                    ' Mid Blur Pass 2
                    Using pBlur2 As New Pen(Color.FromArgb(110, _amberColor), 3.0F)
                        g.DrawPath(pBlur2, path)
                    End Using
                    ' Sharp Neon Line
                    Using pSharp As New Pen(_glowColor, 1.8F)
                        g.DrawPath(pSharp, path)
                    End Using

                ElseIf _isHovered Then
                    ' مرور الماوس: إضاءة برتقالية ناعمة بتمويه (Blur Glow)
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
                    ' الوضع الطبيعي: ستروك داكن ناعم يمنع الستروك الأبيض تماماً
                    Using pNormal As New Pen(Color.FromArgb(60, 60, 68), 1.0F)
                        g.DrawPath(pNormal, path)
                    End Using
                End If

                ' 3. Placeholder Watermark if text is empty
                If String.IsNullOrEmpty(_innerBox.Text) AndAlso Not String.IsNullOrEmpty(_placeholder) AndAlso Not _isFocused Then
                    Using brText As New SolidBrush(Color.FromArgb(140, ThemeManager.TextMuted)),
                          sf As New StringFormat With {.Alignment = StringAlignment.Far, .LineAlignment = StringAlignment.Center}
                        Dim textRect = New Rectangle(drawRect.X + rad, drawRect.Y, drawRect.Width - (rad * 2), drawRect.Height)
                        g.DrawString(_placeholder, _innerBox.Font, brText, textRect, sf)
                    End Using
                End If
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
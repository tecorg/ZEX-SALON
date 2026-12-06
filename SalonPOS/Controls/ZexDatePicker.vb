Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports SalonPOS.Helpers

Namespace SalonPOS.Controls

    ''' <summary>
    ''' Luxury Pill-Shaped DateTimePicker wrapper for ZEX SALON.
    ''' Eliminates white borders and white strokes.
    ''' Features: All Corner Radius 50px (pill shape), translucent dark background,
    ''' blurred neon orange glow on hover, and persistent neon glow on focus.
    ''' </summary>
    Public Class ZexDatePicker
        Inherits UserControl

        Private WithEvents _innerDtp As DateTimePicker
        Private _isHovered As Boolean = False
        Private _isFocused As Boolean = False
        Private _cornerRadius As Integer = 50
        Private _glowColor As Color = Color.FromArgb(230, 81, 0)
        Private _amberColor As Color = Color.FromArgb(255, 184, 77)

        Public Event ValueChanged As EventHandler

        Public Sub New()
            SetStyle(ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint Or ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
            Me.DoubleBuffered = True
            Me.Height = 38
            Me.Width = 160
            Me.BackColor = Color.Transparent
            Me.RightToLeft = RightToLeft.Yes
            Me.Padding = New Padding(14, 5, 14, 5)

            _innerDtp = New DateTimePicker With {
                .Font = KufamFontManager.GetRegular(10.5F),
                .Format = DateTimePickerFormat.Short,
                .RightToLeft = RightToLeft.Yes,
                .Dock = DockStyle.Fill
            }

            AddHandler _innerDtp.MouseEnter, AddressOf OnInnerMouseEnter
            AddHandler _innerDtp.MouseLeave, AddressOf OnInnerMouseLeave
            AddHandler _innerDtp.GotFocus, AddressOf OnInnerGotFocus
            AddHandler _innerDtp.LostFocus, AddressOf OnInnerLostFocus
            AddHandler _innerDtp.ValueChanged, AddressOf OnInnerValueChanged

            Me.Controls.Add(_innerDtp)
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

        Public Property Value As DateTime
            Get
                Return _innerDtp.Value
            End Get
            Set(value As DateTime)
                _innerDtp.Value = value
            End Set
        End Property

        Public Property CustomFormat As String
            Get
                Return _innerDtp.CustomFormat
            End Get
            Set(value As String)
                _innerDtp.CustomFormat = value
            End Set
        End Property

        Public Property Format As DateTimePickerFormat
            Get
                Return _innerDtp.Format
            End Get
            Set(value As DateTimePickerFormat)
                _innerDtp.Format = value
            End Set
        End Property

        Public ReadOnly Property InnerDtp As DateTimePicker
            Get
                Return _innerDtp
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

        Private Sub OnInnerValueChanged(sender As Object, e As EventArgs)
            RaiseEvent ValueChanged(Me, EventArgs.Empty)
            Me.Invalidate()
        End Sub

        Protected Overrides Sub OnResize(e As EventArgs)
            MyBase.OnResize(e)
            If _innerDtp Is Nothing Then Return
            Dim rad = Math.Min(_cornerRadius, Me.Height \ 2)
            Me.Padding = New Padding(rad + 4, Math.Max(2, (Me.Height - _innerDtp.Height) \ 2), rad + 4, Math.Max(2, (Me.Height - _innerDtp.Height) \ 2))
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
                ' Fill Translucent Background
                Using brFill As New SolidBrush(ThemeManager.Surface)
                    g.FillPath(brFill, path)
                End Using

                If _isFocused Then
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
                    Using pNormal As New Pen(ThemeManager.BorderColor, 1.0F)
                        g.DrawPath(pNormal, path)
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
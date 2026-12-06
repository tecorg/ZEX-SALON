Imports System
Imports System.Drawing
Imports System.Windows.Forms

Namespace SalonPOS.Helpers

    ''' <summary>
    ''' Central Executive Theme Controller for ZEX SALON Luxury Identity.
    ''' Defines strict color system (#0B0B0B background, #1A1A1D surface, #E65100 accent, #FFB84D amber glow, #F5F2EB text).
    ''' Enforces strict zero blue and zero green rule across entire application.
    ''' Provides live Accent color switching without application restart or memory leakage.
    ''' </summary>
    Public NotInheritable Class ThemeManager

        ' Core Palette - Luxury Light Beige Palette
        Public Shared Property Background As Color = Color.FromArgb(245, 240, 232)      ' #F5F0E8 Warm Light Beige
        Public Shared Property Surface As Color = Color.FromArgb(255, 253, 249)         ' #FFFDF9 Cream / Off-White
        Public Shared Property SurfaceLight As Color = Color.FromArgb(238, 232, 222)    ' #EEE8DE Warm Light Accent
        Public Shared Property SurfaceElevated As Color = Color.FromArgb(238, 232, 222) ' #EEE8DE
        Public Shared Property SurfaceHover As Color = Color.FromArgb(228, 220, 208)    ' #E4DCD0
        Public Shared Property TextColor As Color = Color.FromArgb(28, 28, 30)          ' #1C1C1E Deep Charcoal
        Public Shared Property TextMuted As Color = Color.FromArgb(115, 105, 95)        ' #73695F Warm Muted Text
        Public Shared Property TextDarkOnAccent As Color = Color.FromArgb(255, 255, 255)' White text on high-contrast orange
        Public Shared Property Accent As Color = Color.FromArgb(230, 81, 0)          ' #E65100 (Executive Orange)
        Public Shared Property AmberGlow As Color = Color.FromArgb(195, 90, 0)      ' Warm Amber / Bronze #C35A00
        Public Shared Property BorderColor As Color = Color.FromArgb(220, 212, 200)     ' #DCD4C8 Warm Border
        Public Shared Property DangerColor As Color = Color.FromArgb(180, 40, 30)       ' #B4281E (Restricted to danger/deletion only)

        ' Feature Flags
        Public Shared Property GlowEnabled As Boolean = True

        ' Event raised when theme or accent changes dynamically
        Public Shared Event ThemeChanged(sender As Object, e As EventArgs)

        ''' <summary>
        ''' Switches the primary accent color dynamically (e.g. from Orange #E65100 to Amber #FFB84D or vice versa).
        ''' Clears tinted cache, raises ThemeChanged, and forces immediate repaint of all open forms.
        ''' </summary>
        Public Shared Sub SetAccentColor(newAccent As Color)
            If Accent <> newAccent Then
                Accent = newAccent

                ' Clear asset cache to regenerate tinted masks
                ZexAssetManager.ClearCache()

                ' Raise event
                RaiseEvent ThemeChanged(Nothing, EventArgs.Empty)

                ' Refresh all active forms
                For Each frm As Form In Application.OpenForms
                    Try
                        frm.Invalidate(True)
                        frm.Refresh()
                    Catch
                    End Try
                Next
            End If
        End Sub

        ''' <summary>
        ''' Calculates relative luminance and contrast ratio (WCAG 2.1 compliance).
        ''' </summary>
        Public Shared Function GetContrastRatio(c1 As Color, c2 As Color) As Double
            Dim l1 As Double = GetLuminance(c1)
            Dim l2 As Double = GetLuminance(c2)
            Return (Math.Max(l1, l2) + 0.05) / (Math.Min(l1, l2) + 0.05)
        End Function

        Private Shared Function GetLuminance(c As Color) As Double
            Dim r As Double = GetNormalizedChannel(c.R)
            Dim g As Double = GetNormalizedChannel(c.G)
            Dim b As Double = GetNormalizedChannel(c.B)
            Return 0.2126 * r + 0.7152 * g + 0.0722 * b
        End Function

        Private Shared Function GetNormalizedChannel(val As Byte) As Double
            Dim c As Double = val / 255.0
            If c <= 0.03928 Then
                Return c / 12.92
            Else
                Return Math.Pow((c + 0.055) / 1.055, 2.4)
            End If
        End Function

        ''' <summary>
        ''' Chooses dark text (#0B0B0B) or light text (#F5F2EB) based on background to ensure >= 4.5:1 ratio.
        ''' </summary>
        Public Shared Function GetAccessibleTextColor(bg As Color) As Color
            Dim ratioDark As Double = GetContrastRatio(bg, TextDarkOnAccent)
            If ratioDark >= 4.5 Then
                Return TextDarkOnAccent
            Else
                Return TextColor
            End If
        End Function

    End Class

End Namespace

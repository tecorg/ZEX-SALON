Imports System
Imports System.Drawing
Imports System.Drawing.Text
Imports System.IO
Imports System.Windows.Forms

Namespace SalonPOS.Helpers

    ''' <summary>
    ''' Centralized Font Engine for authentic Kufam typography across ZEX SALON.
    ''' Loads Kufam directly from local Resources/Fonts/Kufam.ttf via PrivateFontCollection.
    ''' Provides DPI-aware fonts for Content (Regular 400), Inputs (Medium 500), Buttons (SemiBold 600), and Titles (Bold 700).
    ''' Gracefully falls back to Tajawal / Segoe UI if local file is missing or unreadable.
    ''' </summary>
    Public NotInheritable Class KufamFontManager

        Private Shared _pfc As PrivateFontCollection
        Private Shared _isLoaded As Boolean = False
        Private Shared _fontFamilyRegular As FontFamily = Nothing
        Private Shared _fontFamilyMedium As FontFamily = Nothing
        Private Shared _fontFamilySemiBold As FontFamily = Nothing
        Private Shared _fontFamilyBold As FontFamily = Nothing
        Private Shared _fallbackFontName As String = "Tajawal"

        Shared Sub New()
            InitializeFontEngine()
        End Sub

        Private Shared Sub InitializeFontEngine()
            Try
                _pfc = New PrivateFontCollection()

                ' Locate font file in multiple search paths (bin output directory, parent project directory)
                Dim possiblePaths As String() = {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "Fonts", "Kufam.ttf"),
                    Path.Combine(Application.StartupPath, "Resources", "Fonts", "Kufam.ttf"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "Resources", "Fonts", "Kufam.ttf"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "SalonPOS", "Resources", "Fonts", "Kufam.ttf")
                }

                Dim targetPath As String = Nothing
                For Each p In possiblePaths
                    If File.Exists(p) Then
                        targetPath = Path.GetFullPath(p)
                        Exit For
                    End If
                Next

                If targetPath IsNot Nothing AndAlso File.Exists(targetPath) Then
                    _pfc.AddFontFile(targetPath)

                    For Each ff In _pfc.Families
                        Dim name As String = ff.Name.Trim().ToLowerInvariant()
                        If name = "kufam medium" Then
                            _fontFamilyMedium = ff
                        ElseIf name = "kufam semibold" Then
                            _fontFamilySemiBold = ff
                        ElseIf name = "kufam" Then
                            _fontFamilyRegular = ff
                            _fontFamilyBold = ff
                        End If
                    Next

                    ' If specific weights were not split into separate families, default to base family
                    If _fontFamilyMedium Is Nothing Then _fontFamilyMedium = _fontFamilyRegular
                    If _fontFamilySemiBold Is Nothing Then _fontFamilySemiBold = _fontFamilyRegular
                    If _fontFamilyBold Is Nothing Then _fontFamilyBold = _fontFamilyRegular

                    If _fontFamilyRegular IsNot Nothing Then
                        _isLoaded = True
                    End If
                End If

            Catch ex As Exception
                ' Document fallback if loading fails
                _isLoaded = False
            End Try

            ' Determine available fallback font
            If Not _isLoaded Then
                Try
                    Using testFont As New Font("Tajawal", 12.0F)
                        If testFont.Name.Equals("Tajawal", StringComparison.OrdinalIgnoreCase) Then
                            _fallbackFontName = "Tajawal"
                        Else
                            _fallbackFontName = "Segoe UI"
                        End If
                    End Using
                Catch
                    _fallbackFontName = "Segoe UI"
                End Try
            End If
        End Sub

        Public Shared ReadOnly Property IsKufamLoaded As Boolean
            Get
                Return _isLoaded
            End Get
        End Property

        Public Shared ReadOnly Property ActiveFontFamilyName As String
            Get
                If _isLoaded AndAlso _fontFamilyRegular IsNot Nothing Then
                    Return _fontFamilyRegular.Name
                End If
                Return _fallbackFontName
            End Get
        End Property

        ''' <summary>
        ''' Regular 400 for general content, table cells, and descriptions.
        ''' </summary>
        Public Shared Function GetRegular(size As Single) As Font
            If _isLoaded AndAlso _fontFamilyRegular IsNot Nothing Then
                Try
                    Return New Font(_fontFamilyRegular, size, FontStyle.Regular, GraphicsUnit.Point)
                Catch
                End Try
            End If
            Return New Font(_fallbackFontName, size, FontStyle.Regular, GraphicsUnit.Point)
        End Function

        ''' <summary>
        ''' Medium 500 for input fields, textboxes, comboboxes, and form labels.
        ''' </summary>
        Public Shared Function GetMedium(size As Single) As Font
            If _isLoaded AndAlso _fontFamilyMedium IsNot Nothing Then
                Try
                    Return New Font(_fontFamilyMedium, size, FontStyle.Regular, GraphicsUnit.Point)
                Catch
                End Try
            End If
            Return New Font(_fallbackFontName, size, FontStyle.Regular, GraphicsUnit.Point)
        End Function

        ''' <summary>
        ''' SemiBold 600 for action buttons, navigation tabs, and badge highlights.
        ''' </summary>
        Public Shared Function GetSemiBold(size As Single) As Font
            If _isLoaded AndAlso _fontFamilySemiBold IsNot Nothing Then
                Try
                    Return New Font(_fontFamilySemiBold, size, FontStyle.Regular, GraphicsUnit.Point)
                Catch
                End Try
            End If
            If _isLoaded AndAlso _fontFamilyRegular IsNot Nothing Then
                Try
                    Return New Font(_fontFamilyRegular, size, FontStyle.Bold, GraphicsUnit.Point)
                Catch
                End Try
            End If
            Return New Font(_fallbackFontName, size, FontStyle.Bold, GraphicsUnit.Point)
        End Function

        ''' <summary>
        ''' Bold 700 for main headers, modal titles, KPI metrics, and summary amounts.
        ''' </summary>
        Public Shared Function GetBold(size As Single) As Font
            If _isLoaded AndAlso _fontFamilyBold IsNot Nothing Then
                Try
                    Return New Font(_fontFamilyBold, size, FontStyle.Bold, GraphicsUnit.Point)
                Catch
                End Try
            End If
            Return New Font(_fallbackFontName, size, FontStyle.Bold, GraphicsUnit.Point)
        End Function

    End Class

End Namespace

' File: GlobalShared/Helpers/GridPdfExport.vb
' ============================================================
' D15: PDF ng kung ano ang nakikita sa grid ng isang report (DevExpress printing).
'   * Landscape, at pinapaliit para kumasya ang LAHAT ng column sa lapad ng isang pahina.
'   * Header: company, title (may DRAFT kapag hindi pa Posted), period. Footer: petsa at "Page x of y".
'   * Kasama ang grouping, group footers at totals ng grid (parehong itsura ng screen).
' Tawagin sa UI thread, PAGKATAPOS ng SaveFileDialog, at HINDI habang nakabukas ang loading overlay.
' ============================================================
Imports DevExpress.XtraPrinting

Namespace GlobalShared.Helpers

    Public NotInheritable Class GridPdfExport

        Private Sub New()
        End Sub

        Public Shared Sub Export(grid As DevExpress.XtraGrid.GridControl, path As String,
                                 companyName As String, title As String, subtitle As String,
                                 Optional landscape As Boolean = True)
            If grid Is Nothing Then Throw New ArgumentNullException(NameOf(grid))
            If String.IsNullOrWhiteSpace(path) Then Throw New ArgumentException("No file name.", NameOf(path))

            Using ps As New PrintingSystem()
                Using link As New PrintableComponentLink(ps)
                    link.Component = grid
                    link.Landscape = landscape

                    Dim header As New PageHeaderArea()
                    header.Content.AddRange(New String() {
                        If(companyName, ""),
                        If(title, ""),
                        If(subtitle, "")})
                    header.LineAlignment = BrickAlignment.Near

                    Dim footer As New PageFooterArea()
                    footer.Content.AddRange(New String() {
                        "Printed " & DateTime.Now.ToString("MMM d, yyyy h:mm tt", Globalization.CultureInfo.InvariantCulture),
                        "",
                        "Page [Page #] of [Pages #]"})
                    footer.LineAlignment = BrickAlignment.Far

                    link.PageHeaderFooter = New PageHeaderFooter(header, footer)
                    link.CreateDocument()
                    ' Lahat ng column sa isang pahina ang lapad (lumiliit ang font kapag maraming column).
                    ps.Document.AutoFitToPagesWidth = 1
                    link.ExportToPdf(path)
                End Using
            End Using
        End Sub

    End Class

End Namespace

''' <summary>
''' D22: para sa View na naka-cache ng NavigationService (isang beses lang ang LoadFormAsync bawat login).
''' Kapag binuksan ULIT ang screen, tinatawag ang RefreshOnShowAsync para i-refresh ang mga listahang galing
''' sa ibang module (hal. mga code ng Compensation/Deduction sa General Settings) - hindi na kailangang mag-logout.
''' Dapat HINDI nito binubura ang hindi pa naka-save na input ng user.
''' </summary>
Public Interface IRefreshOnShow
    Function RefreshOnShowAsync() As Task
End Interface

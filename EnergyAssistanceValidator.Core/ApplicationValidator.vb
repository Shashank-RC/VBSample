Public Class ApplicationValidator

    Public Function Validate(application As AssistanceApplication) As List(Of String)
        Dim errors As New List(Of String)

        If application Is Nothing Then
            errors.Add("Application record was not provided.")
            Return errors
        End If

        If String.IsNullOrWhiteSpace(application.ApplicantName) Then
            errors.Add("Applicant name must not be empty.")
        End If

        If application.HouseholdSize <= 0 Then
            errors.Add("Household size must be greater than zero.")
        End If

        If application.AnnualIncome < 0D Then
            errors.Add("Annual income cannot be negative.")
        End If

        If application.IncomeVerified AndAlso Not application.VerificationDate.HasValue Then
            errors.Add("Income is marked as verified, but the verification date is missing.")
        End If

        If Not application.IncomeVerified AndAlso application.VerificationDate.HasValue Then
            errors.Add("Income is not verified, but a verification date is present.")
        End If

        Select Case application.Status
            Case "Pending", "Under Review", "Approved", "Rejected"
            Case Else
                errors.Add("Application status must be Pending, Under Review, Approved, or Rejected.")
        End Select

        Return errors
    End Function

End Class

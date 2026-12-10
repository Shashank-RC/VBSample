Imports System

Module Program

    Private ReadOnly Repository As New ApplicationRepository()
    Private ReadOnly Validator As New ApplicationValidator()

    Sub Main(args As String())
        Dim keepRunning As Boolean = True

        While keepRunning
            DisplayMenu()

            Dim selection As String = Console.ReadLine()
            If selection Is Nothing Then
                Exit While
            End If

            Select Case selection.Trim()
                Case "1"
                    ViewAllApplications()
                Case "2"
                    SearchApplications()
                Case "3"
                    CreateApplication()
                Case "4"
                    UpdateApplication()
                Case "5"
                    ValidateApplication()
                Case "6"
                    FindInconsistentApplications()
                Case "7"
                    ChangeApplicationStatus()
                Case "8"
                    MarkIncomeVerified()
                Case "9"
                    CorrectVerificationIssue()
                Case "10"
                    ViewAuditHistory()
                Case "11"
                    keepRunning = False
                    WriteSection("Exiting. In-memory changes and audit entries will be lost on the next run.")
                Case Else
                    WriteSection("Invalid selection. Please choose 1 through 11.")
            End Select

            If keepRunning Then
                PauseForUser()
            End If
        End While
    End Sub

    Private Sub DisplayMenu()
        Console.WriteLine()
        Console.WriteLine("========================================")
        Console.WriteLine(" ENERGY ASSISTANCE WORKFLOW VALIDATOR")
        Console.WriteLine("========================================")
        Console.WriteLine()
        Console.WriteLine("1.  View all applications")
        Console.WriteLine("2.  Search applications")
        Console.WriteLine("3.  Create application")
        Console.WriteLine("4.  Update application")
        Console.WriteLine("5.  Validate an application")
        Console.WriteLine("6.  Find inconsistent applications")
        Console.WriteLine("7.  Change application status")
        Console.WriteLine("8.  Mark income verified")
        Console.WriteLine("9.  Correct verification issue")
        Console.WriteLine("10. View audit history")
        Console.WriteLine("11. Exit")
        Console.WriteLine()
        Console.Write("Select an option: ")
    End Sub

    Private Sub ViewAllApplications()
        WriteSection("All Applications")

        For Each application In Repository.GetAllApplications()
            DisplayApplication(application)
            Console.WriteLine()
        Next
    End Sub

    Private Sub SearchApplications()
        WriteSection("Search Applications")
        Console.WriteLine("1. Search by application ID")
        Console.WriteLine("2. Search by status")
        Console.Write("Select a search type: ")

        Dim searchType As String = Console.ReadLine()
        If searchType Is Nothing Then
            Return
        End If

        Select Case searchType.Trim()
            Case "1"
                Dim applicationId As Integer
                If Not TryReadApplicationId(applicationId) Then
                    Return
                End If

                Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
                If application Is Nothing Then
                    WriteSection($"Application {applicationId} was not found.")
                    Return
                End If

                Console.WriteLine()
                DisplayApplication(application)

            Case "2"
                Console.WriteLine()
                Console.Write("Enter status (Pending, Under Review, Approved, Rejected): ")
                Dim status As String = Console.ReadLine()
                If status Is Nothing Then
                    Return
                End If

                Dim matches As List(Of AssistanceApplication) = Repository.SearchByStatus(status.Trim())
                Console.WriteLine()
                If matches.Count = 0 Then
                    Console.WriteLine("No applications matched that status.")
                    Return
                End If

                For Each application In matches
                    DisplayApplication(application)
                    Console.WriteLine()
                Next

            Case Else
                WriteSection("Invalid search type.")
        End Select
    End Sub

    Private Sub CreateApplication()
        WriteSection("Create Application")

        Console.Write("Applicant name: ")
        Dim name As String = Console.ReadLine()
        If name Is Nothing Then
            Return
        End If

        Dim householdSize As Integer
        If Not TryReadInteger("Household size: ", householdSize) Then
            Return
        End If

        Dim annualIncome As Decimal
        If Not TryReadDecimal("Annual income: ", annualIncome) Then
            Return
        End If

        Dim result As OperationResult = Repository.CreateApplication(name.Trim(), householdSize, annualIncome)
        WriteSection(result.Message)
        Console.WriteLine($"Reason code: {result.Reason}")
    End Sub

    Private Sub UpdateApplication()
        Dim applicationId As Integer
        If Not TryReadApplicationId(applicationId) Then
            Return
        End If

        Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
        If application Is Nothing Then
            WriteSection($"Application {applicationId} was not found.")
            Return
        End If

        Console.WriteLine()
        DisplayApplication(application)

        Console.WriteLine()
        Console.WriteLine("Enter the updated values.")

        Console.Write("Applicant name: ")
        Dim name As String = Console.ReadLine()
        If name Is Nothing Then
            Return
        End If

        Dim householdSize As Integer
        If Not TryReadInteger("Household size: ", householdSize) Then
            Return
        End If

        Dim annualIncome As Decimal
        If Not TryReadDecimal("Annual income: ", annualIncome) Then
            Return
        End If

        Dim result As OperationResult = Repository.UpdateApplication(
            applicationId,
            name.Trim(),
            householdSize,
            annualIncome)

        WriteSection(result.Message)
        Console.WriteLine($"Reason code: {result.Reason}")
    End Sub

    Private Sub ValidateApplication()
        Dim applicationId As Integer
        If Not TryReadApplicationId(applicationId) Then
            Return
        End If

        Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
        If application Is Nothing Then
            WriteSection($"Application {applicationId} was not found.")
            Return
        End If

        Console.WriteLine()
        DisplayApplication(application)
        DisplayValidationResult(Validator.Validate(application))
    End Sub

    Private Sub FindInconsistentApplications()
        WriteSection("Inconsistent Applications")
        Console.WriteLine("Scanning all records for data consistency problems...")
        Console.WriteLine()

        Dim foundIssue As Boolean = False

        For Each application In Repository.GetAllApplications()
            Dim errors As List(Of String) = Validator.Validate(application)
            If errors.Count = 0 Then
                Continue For
            End If

            foundIssue = True
            DisplayApplication(application)
            Console.WriteLine("Issues:")
            For Each errorMessage In errors
                Console.WriteLine($"  - {errorMessage}")
            Next
            Console.WriteLine()
        Next

        If Not foundIssue Then
            Console.WriteLine("No inconsistent applications were found.")
        End If
    End Sub

    Private Sub ChangeApplicationStatus()
        Dim applicationId As Integer
        If Not TryReadApplicationId(applicationId) Then
            Return
        End If

        Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
        If application Is Nothing Then
            WriteSection($"Application {applicationId} was not found.")
            Return
        End If

        Console.WriteLine()
        DisplayApplication(application)
        Console.WriteLine()
        Console.WriteLine("Allowed examples: Pending -> Under Review, Under Review -> Approved/Rejected")
        Console.Write("Enter new status: ")

        Dim newStatus As String = Console.ReadLine()
        If newStatus Is Nothing Then
            Return
        End If

        Dim result As OperationResult = Repository.ChangeStatus(applicationId, newStatus.Trim())
        WriteSection(result.Message)
        Console.WriteLine($"Reason code: {result.Reason}")
    End Sub

    Private Sub MarkIncomeVerified()
        Dim applicationId As Integer
        If Not TryReadApplicationId(applicationId) Then
            Return
        End If

        Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
        If application Is Nothing Then
            WriteSection($"Application {applicationId} was not found.")
            Return
        End If

        Console.WriteLine()
        DisplayApplication(application)

        Dim result As OperationResult = Repository.MarkIncomeVerified(applicationId)
        WriteSection(result.Message)
        Console.WriteLine($"Reason code: {result.Reason}")

        If result.Success Then
            Console.WriteLine()
            DisplayApplication(application)
        End If
    End Sub

    Private Sub CorrectVerificationIssue()
        Dim applicationId As Integer
        If Not TryReadApplicationId(applicationId) Then
            Return
        End If

        Dim application As AssistanceApplication = Repository.GetApplicationById(applicationId)
        If application Is Nothing Then
            WriteSection($"Application {applicationId} was not found.")
            Return
        End If

        Console.WriteLine()
        DisplayApplication(application)

        If application.Status = "Approved" OrElse application.Status = "Rejected" Then
            WriteSection("This application is finalized and cannot be modified.")
            Return
        End If

        Dim hasInconsistency As Boolean =
            application.IncomeVerified AndAlso Not application.VerificationDate.HasValue

        If Not hasInconsistency Then
            WriteSection("This application does not have the verification inconsistency")
            Console.WriteLine("(IncomeVerified = True with a missing VerificationDate).")
            Console.WriteLine("No changes were made.")
            Return
        End If

        Console.WriteLine()
        Console.WriteLine("Detected inconsistency: IncomeVerified = True, VerificationDate = Missing")
        Console.WriteLine("Proposed correction: reset IncomeVerified to False.")
        Console.WriteLine("A verification date will NOT be invented.")
        Console.Write("Proceed with this correction? (Y/N): ")

        Dim confirmation As String = Console.ReadLine()
        If confirmation Is Nothing Then
            Return
        End If

        If Not String.Equals(confirmation.Trim(), "Y", StringComparison.OrdinalIgnoreCase) Then
            WriteSection("Correction cancelled. The record was left unchanged.")
            Return
        End If

        Dim result As OperationResult = Repository.CorrectVerificationIssue(applicationId)
        WriteSection(If(result.Success, "CORRECTION SUCCESSFUL", result.Message))
        Console.WriteLine(result.Message)
        Console.WriteLine($"Reason code: {result.Reason}")

        If result.Success Then
            Console.WriteLine()
            Console.WriteLine($"Income Verified: {application.IncomeVerified}")
            Console.WriteLine($"Verification Date: {FormatVerificationDate(application.VerificationDate)}")
            Console.WriteLine()
            Console.WriteLine("An audit entry was added. Use Mark income verified after documents are reviewed.")
        End If
    End Sub

    Private Sub ViewAuditHistory()
        WriteSection("Audit History")

        Dim logEntries As List(Of AuditLogEntry) = Repository.GetAuditLog()
        If logEntries.Count = 0 Then
            Console.WriteLine("No audited changes have been made in this session.")
            Return
        End If

        For Each entry In logEntries
            Console.WriteLine($"Application ID: {entry.ApplicationId}")
            Console.WriteLine($"Action: {entry.Action}")
            Console.WriteLine($"Changed At: {entry.ChangedAt}")
            Console.WriteLine($"Old Value: {entry.OldValue}")
            Console.WriteLine($"New Value: {entry.NewValue}")
            Console.WriteLine($"Reason: {entry.Reason}")
            Console.WriteLine()
        Next
    End Sub

    Private Function TryReadApplicationId(ByRef applicationId As Integer) As Boolean
        Return TryReadInteger("Enter application ID: ", applicationId)
    End Function

    Private Function TryReadInteger(prompt As String, ByRef value As Integer) As Boolean
        Console.WriteLine()
        Console.Write(prompt)

        Dim input As String = Console.ReadLine()
        If input Is Nothing Then
            Return False
        End If

        If Not Integer.TryParse(input.Trim(), value) Then
            WriteSection("Invalid number. Please enter a whole number.")
            Return False
        End If

        Return True
    End Function

    Private Function TryReadDecimal(prompt As String, ByRef value As Decimal) As Boolean
        Console.WriteLine()
        Console.Write(prompt)

        Dim input As String = Console.ReadLine()
        If input Is Nothing Then
            Return False
        End If

        If Not Decimal.TryParse(input.Trim(), value) Then
            WriteSection("Invalid amount. Please enter a numeric value.")
            Return False
        End If

        Return True
    End Function

    Private Sub DisplayApplication(application As AssistanceApplication)
        Console.WriteLine($"Application ID: {application.ApplicationId}")
        Console.WriteLine($"Applicant: {application.ApplicantName}")
        Console.WriteLine($"Household Size: {application.HouseholdSize}")
        Console.WriteLine($"Annual Income: {application.AnnualIncome:C}")
        Console.WriteLine($"Income Verified: {application.IncomeVerified}")
        Console.WriteLine($"Verification Date: {FormatVerificationDate(application.VerificationDate)}")
        Console.WriteLine($"Status: {application.Status}")
    End Sub

    Private Sub DisplayValidationResult(errors As List(Of String))
        Console.WriteLine()
        If errors.Count = 0 Then
            Console.WriteLine("VALIDATION PASSED")
            Console.WriteLine()
            Console.WriteLine("The application data is internally consistent.")
            Console.WriteLine("This does not mean the applicant is eligible for assistance.")
        Else
            Console.WriteLine("VALIDATION FAILED")
            Console.WriteLine()
            For Each errorMessage In errors
                Console.WriteLine($"- {errorMessage}")
            Next
        End If
    End Sub

    Private Function FormatVerificationDate(verificationDate As Nullable(Of DateTime)) As String
        If verificationDate.HasValue Then
            Return verificationDate.Value.ToShortDateString()
        End If

        Return "Missing"
    End Function

    Private Sub WriteSection(message As String)
        Console.WriteLine()
        Console.WriteLine(message)
    End Sub

    Private Sub PauseForUser()
        Console.WriteLine()
        Console.Write("Press Enter to continue...")
        Console.ReadLine()
    End Sub

End Module

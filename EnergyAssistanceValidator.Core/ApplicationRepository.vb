Public Class ApplicationRepository

    Private ReadOnly _applications As List(Of AssistanceApplication)
    Private ReadOnly _auditLog As List(Of AuditLogEntry)
    Private ReadOnly _validator As ApplicationValidator
    Private ReadOnly _workflow As ApplicationWorkflow

    Public Sub New()
        _auditLog = New List(Of AuditLogEntry)()
        _validator = New ApplicationValidator()
        _workflow = New ApplicationWorkflow(_validator)

        _applications = New List(Of AssistanceApplication) From {
            New AssistanceApplication With {
                .ApplicationId = 1001,
                .ApplicantName = "John Smith",
                .HouseholdSize = 2,
                .AnnualIncome = 18500D,
                .IncomeVerified = False,
                .VerificationDate = Nothing,
                .Status = "Pending"
            },
            New AssistanceApplication With {
                .ApplicationId = 1002,
                .ApplicantName = "Jane Doe",
                .HouseholdSize = 3,
                .AnnualIncome = 24000D,
                .IncomeVerified = True,
                .VerificationDate = Nothing,
                .Status = "Under Review"
            },
            New AssistanceApplication With {
                .ApplicationId = 1003,
                .ApplicantName = "Maria Garcia",
                .HouseholdSize = 4,
                .AnnualIncome = 31200D,
                .IncomeVerified = True,
                .VerificationDate = New DateTime(2024, 11, 15),
                .Status = "Under Review"
            },
            New AssistanceApplication With {
                .ApplicationId = 1004,
                .ApplicantName = "Robert Johnson",
                .HouseholdSize = 1,
                .AnnualIncome = 15200D,
                .IncomeVerified = True,
                .VerificationDate = New DateTime(2024, 10, 2),
                .Status = "Approved"
            },
            New AssistanceApplication With {
                .ApplicationId = 1005,
                .ApplicantName = "Alex Chen",
                .HouseholdSize = 2,
                .AnnualIncome = -500D,
                .IncomeVerified = False,
                .VerificationDate = Nothing,
                .Status = "Pending"
            }
        }
    End Sub

    Public Function GetAllApplications() As List(Of AssistanceApplication)
        Return _applications
    End Function

    Public Function GetApplicationById(applicationId As Integer) As AssistanceApplication
        For Each application In _applications
            If application.ApplicationId = applicationId Then
                Return application
            End If
        Next

        Return Nothing
    End Function

    Public Function SearchByStatus(status As String) As List(Of AssistanceApplication)
        Dim matches As New List(Of AssistanceApplication)()

        For Each application In _applications
            If String.Equals(application.Status, status, StringComparison.OrdinalIgnoreCase) Then
                matches.Add(application)
            End If
        Next

        Return matches
    End Function

    Public Function GetAuditLog() As List(Of AuditLogEntry)
        Return _auditLog
    End Function

    Public Function CreateApplication(
        applicantName As String,
        householdSize As Integer,
        annualIncome As Decimal) As OperationResult

        Dim application As New AssistanceApplication With {
            .ApplicationId = GetNextApplicationId(),
            .ApplicantName = applicantName,
            .HouseholdSize = householdSize,
            .AnnualIncome = annualIncome,
            .IncomeVerified = False,
            .VerificationDate = Nothing,
            .Status = "Pending"
        }

        Dim errors As List(Of String) = _validator.Validate(application)
        If errors.Count > 0 Then
            Return CreateResult(False, "ValidationFailed", JoinErrors(errors))
        End If

        _applications.Add(application)
        AddAudit(
            application.ApplicationId,
            "Created",
            "(none)",
            $"Status=Pending; Name={application.ApplicantName}",
            "New application created.")

        Return CreateResult(True, "Created", $"Application {application.ApplicationId} was created.")
    End Function

    Public Function UpdateApplication(
        applicationId As Integer,
        applicantName As String,
        householdSize As Integer,
        annualIncome As Decimal) As OperationResult

        Dim application As AssistanceApplication = GetApplicationById(applicationId)
        If application Is Nothing Then
            Return CreateResult(False, "NotFound", "Application was not found.")
        End If

        If _workflow.IsFinalStatus(application.Status) Then
            Return CreateResult(False, "Finalized", "Finalized applications cannot be updated.")
        End If

        Dim originalName As String = application.ApplicantName
        Dim originalHouseholdSize As Integer = application.HouseholdSize
        Dim originalIncome As Decimal = application.AnnualIncome

        application.ApplicantName = applicantName
        application.HouseholdSize = householdSize
        application.AnnualIncome = annualIncome

        Dim errors As List(Of String) = _validator.Validate(application)
        If errors.Count > 0 Then
            application.ApplicantName = originalName
            application.HouseholdSize = originalHouseholdSize
            application.AnnualIncome = originalIncome
            Return CreateResult(False, "ValidationFailed", JoinErrors(errors))
        End If

        AddAudit(
            application.ApplicationId,
            "Updated",
            $"Name={originalName}; Household={originalHouseholdSize}; Income={originalIncome}",
            $"Name={application.ApplicantName}; Household={application.HouseholdSize}; Income={application.AnnualIncome}",
            "Application details were updated.")

        Return CreateResult(True, "Updated", $"Application {application.ApplicationId} was updated.")
    End Function

    Public Function ChangeStatus(applicationId As Integer, newStatus As String) As OperationResult
        Dim application As AssistanceApplication = GetApplicationById(applicationId)
        If application Is Nothing Then
            Return CreateResult(False, "NotFound", "Application was not found.")
        End If

        Dim evaluation As OperationResult = _workflow.EvaluateTransition(application, newStatus)
        If Not evaluation.Success Then
            Return evaluation
        End If

        Dim oldStatus As String = application.Status
        application.Status = newStatus

        AddAudit(
            application.ApplicationId,
            "StatusChanged",
            oldStatus,
            newStatus,
            evaluation.Message)

        Return CreateResult(True, "StatusChanged", $"Status changed from {oldStatus} to {newStatus}.")
    End Function

    Public Function MarkIncomeVerified(applicationId As Integer) As OperationResult
        Dim application As AssistanceApplication = GetApplicationById(applicationId)
        If application Is Nothing Then
            Return CreateResult(False, "NotFound", "Application was not found.")
        End If

        If _workflow.IsFinalStatus(application.Status) Then
            Return CreateResult(False, "Finalized", "Finalized applications cannot be modified.")
        End If

        If application.IncomeVerified AndAlso application.VerificationDate.HasValue Then
            Return CreateResult(False, "AlreadyVerified", "Income is already verified.")
        End If

        If application.IncomeVerified AndAlso Not application.VerificationDate.HasValue Then
            Return CreateResult(
                False,
                "InconsistentData",
                "Income is marked verified without a date. Use the verification correction first.")
        End If

        Dim oldValue As String =
            $"IncomeVerified={application.IncomeVerified}; VerificationDate=Missing"

        application.IncomeVerified = True
        application.VerificationDate = DateTime.Today

        AddAudit(
            application.ApplicationId,
            "IncomeVerified",
            oldValue,
            $"IncomeVerified=True; VerificationDate={application.VerificationDate.Value:d}",
            "Income verification completed through the normal workflow.")

        Return CreateResult(True, "IncomeVerified", "Income was marked verified with today's date.")
    End Function

    Public Function CorrectVerificationIssue(applicationId As Integer) As OperationResult
        Dim application As AssistanceApplication = GetApplicationById(applicationId)

        If application Is Nothing Then
            Return CreateResult(False, "NotFound", "Application was not found.")
        End If

        If _workflow.IsFinalStatus(application.Status) Then
            Return CreateResult(False, "Finalized", "Finalized applications cannot be modified.")
        End If

        If Not (application.IncomeVerified AndAlso Not application.VerificationDate.HasValue) Then
            Return CreateResult(
                False,
                "NoInconsistency",
                "This application does not have the verification inconsistency.")
        End If

        Dim previousIncomeVerified As Boolean = application.IncomeVerified
        application.IncomeVerified = False

        AddAudit(
            application.ApplicationId,
            "VerificationCorrected",
            $"IncomeVerified={previousIncomeVerified}; VerificationDate=Missing",
            "IncomeVerified=False; VerificationDate=Missing",
            "Reset IncomeVerified because verification date was missing.")

        Return CreateResult(
            True,
            "Corrected",
            "IncomeVerified was reset to False. Income verification must still be completed.")
    End Function

    Private Function GetNextApplicationId() As Integer
        Dim maxId As Integer = 1000

        For Each application In _applications
            If application.ApplicationId > maxId Then
                maxId = application.ApplicationId
            End If
        Next

        Return maxId + 1
    End Function

    Private Sub AddAudit(
        applicationId As Integer,
        action As String,
        oldValue As String,
        newValue As String,
        reason As String)

        _auditLog.Add(New AuditLogEntry With {
            .ApplicationId = applicationId,
            .Action = action,
            .ChangedAt = DateTime.Now,
            .OldValue = oldValue,
            .NewValue = newValue,
            .Reason = reason
        })
    End Sub

    Private Function JoinErrors(errors As List(Of String)) As String
        Return String.Join(" ", errors)
    End Function

    Private Function CreateResult(success As Boolean, reason As String, message As String) As OperationResult
        Return New OperationResult With {
            .Success = success,
            .Reason = reason,
            .Message = message
        }
    End Function

End Class

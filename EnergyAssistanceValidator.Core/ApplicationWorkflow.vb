Public Class ApplicationWorkflow

    Private ReadOnly _validator As ApplicationValidator

    Public Sub New()
        _validator = New ApplicationValidator()
    End Sub

    Public Sub New(validator As ApplicationValidator)
        _validator = validator
    End Sub

    Public Function EvaluateTransition(application As AssistanceApplication, newStatus As String) As OperationResult
        If application Is Nothing Then
            Return CreateResult(False, "NotFound", "Application was not found.")
        End If

        If IsFinalStatus(application.Status) Then
            Return CreateResult(False, "Finalized", "Finalized applications cannot change status.")
        End If

        If String.Equals(application.Status, newStatus, StringComparison.OrdinalIgnoreCase) Then
            Return CreateResult(False, "NoChange", "The application is already in that status.")
        End If

        Dim validationErrors As List(Of String) = _validator.Validate(application)
        If validationErrors.Count > 0 Then
            Return CreateResult(
                False,
                "ValidationFailed",
                "The application has data inconsistencies that block this workflow move.")
        End If

        Select Case application.Status
            Case "Pending"
                If newStatus = "Under Review" Then
                    Return CreateResult(True, "Allowed", "Pending applications may move to Under Review.")
                End If

                If newStatus = "Rejected" Then
                    Return CreateResult(True, "Allowed", "Pending applications may be rejected.")
                End If

            Case "Under Review"
                If newStatus = "Approved" Then
                    If Not application.IncomeVerified Then
                        Return CreateResult(
                            False,
                            "NotVerified",
                            "Income must be verified before an application can be approved.")
                    End If

                    Return CreateResult(True, "Allowed", "Under Review applications may be approved when income is verified.")
                End If

                If newStatus = "Rejected" Then
                    Return CreateResult(True, "Allowed", "Under Review applications may be rejected.")
                End If
        End Select

        Return CreateResult(
            False,
            "InvalidTransition",
            $"Cannot move from {application.Status} to {newStatus}.")
    End Function

    Public Function IsFinalStatus(status As String) As Boolean
        Return status = "Approved" OrElse status = "Rejected"
    End Function

    Private Function CreateResult(success As Boolean, reason As String, message As String) As OperationResult
        Return New OperationResult With {
            .Success = success,
            .Reason = reason,
            .Message = message
        }
    End Function

End Class

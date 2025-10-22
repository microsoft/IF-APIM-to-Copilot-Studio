/**
 * Error View Model
 *
 * Model for displaying error information to users.
 * Used by the Error view to show diagnostic information in development mode.
 */

namespace CopilotChatApp.Models;

public class ErrorViewModel
{
    /// <summary>
    /// The unique identifier for the request that caused the error.
    /// Used for tracing and debugging issues.
    /// </summary>
    public string? RequestId { get; set; }

    /// <summary>
    /// Determines whether to display the Request ID in the error view.
    /// Returns true if RequestId is not null or empty.
    /// </summary>
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}

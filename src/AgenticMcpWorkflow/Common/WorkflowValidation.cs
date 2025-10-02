using System.ComponentModel.DataAnnotations;

namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Custom exception types for workflow operations
/// </summary>
public class WorkflowException : Exception
{
    public string? ErrorCode { get; }
    public string? WorkflowId { get; }

    public WorkflowException(string message, string? errorCode = null, string? workflowId = null) 
        : base(message)
    {
        ErrorCode = errorCode;
        WorkflowId = workflowId;
    }

    public WorkflowException(string message, Exception innerException, string? errorCode = null, string? workflowId = null) 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        WorkflowId = workflowId;
    }
}

public class WorkflowValidationException : WorkflowException
{
    public Dictionary<string, string[]> ValidationErrors { get; }

    public WorkflowValidationException(Dictionary<string, string[]> validationErrors, string? workflowId = null)
        : base("Workflow validation failed", "VALIDATION_FAILED", workflowId)
    {
        ValidationErrors = validationErrors;
    }
}

public class WorkflowNotFoundException : WorkflowException
{
    public WorkflowNotFoundException(string workflowId)
        : base($"Workflow not found: {workflowId}", "WORKFLOW_NOT_FOUND", workflowId)
    {
    }
}

public class OpenApiParsingException : WorkflowException
{
    public string? FilePath { get; }

    public OpenApiParsingException(string filePath, string message)
        : base($"Failed to parse OpenAPI contract '{filePath}': {message}", "OPENAPI_PARSING_FAILED")
    {
        FilePath = filePath;
    }

    public OpenApiParsingException(string filePath, string message, Exception innerException)
        : base($"Failed to parse OpenAPI contract '{filePath}': {message}", innerException, "OPENAPI_PARSING_FAILED")
    {
        FilePath = filePath;
    }
}

/// <summary>
/// Validation helpers for workflow operations
/// </summary>
public static class WorkflowValidation
{
    /// <summary>
    /// Validates workflow configuration
    /// </summary>
    public static ValidationResult ValidateWorkflowConfiguration(WorkflowConfiguration config)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(config.WorkflowId))
            errors.Add("WorkflowId is required");

        if (string.IsNullOrWhiteSpace(config.OpenApiContractPath))
            errors.Add("OpenApiContractPath is required");
        else if (!File.Exists(config.OpenApiContractPath))
            errors.Add($"OpenAPI contract file not found: {config.OpenApiContractPath}");

        if (string.IsNullOrWhiteSpace(config.OutputDirectory))
            errors.Add("OutputDirectory is required");

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }

    /// <summary>
    /// Validates that required parameters are provided for tool execution
    /// </summary>
    public static ValidationResult ValidateToolParameters(Dictionary<string, object?> parameters, 
        params string[] requiredParameters)
    {
        var errors = new List<string>();

        foreach (var required in requiredParameters)
        {
            if (!parameters.ContainsKey(required) || 
                parameters[required] == null ||
                (parameters[required] is string str && string.IsNullOrWhiteSpace(str)))
            {
                errors.Add($"Parameter '{required}' is required");
            }
        }

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }

    /// <summary>
    /// Validates file path parameters
    /// </summary>
    public static ValidationResult ValidateFilePath(string parameterName, string? filePath, 
        bool mustExist = true, params string[] allowedExtensions)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            errors.Add($"Parameter '{parameterName}' cannot be empty");
            return new ValidationResult { IsValid = false, Errors = errors };
        }

        if (mustExist && !File.Exists(filePath))
        {
            errors.Add($"File not found: {filePath}");
        }

        if (allowedExtensions.Any())
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
            {
                errors.Add($"File must have one of these extensions: {string.Join(", ", allowedExtensions)}");
            }
        }

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }

    /// <summary>
    /// Validates directory path parameters
    /// </summary>
    public static ValidationResult ValidateDirectoryPath(string parameterName, string? directoryPath, 
        bool createIfNotExists = false)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(directoryPath))
        {
            errors.Add($"Parameter '{parameterName}' cannot be empty");
            return new ValidationResult { IsValid = false, Errors = errors };
        }

        try
        {
            if (!Directory.Exists(directoryPath))
            {
                if (createIfNotExists)
                {
                    Directory.CreateDirectory(directoryPath);
                }
                else
                {
                    errors.Add($"Directory not found: {directoryPath}");
                }
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Invalid directory path '{directoryPath}': {ex.Message}");
        }

        return new ValidationResult
        {
            IsValid = !errors.Any(),
            Errors = errors
        };
    }
}

/// <summary>
/// Represents the result of a validation operation
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    public McpToolResult ToMcpToolResult()
    {
        if (IsValid)
        {
            var result = McpToolResult.CreateSuccess();
            if (Warnings.Any())
            {
                result.Metadata["warnings"] = Warnings;
            }
            return result;
        }

        return McpToolResult.CreateError(
            string.Join("; ", Errors), 
            "VALIDATION_FAILED");
    }
}
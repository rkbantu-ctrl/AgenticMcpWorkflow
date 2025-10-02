using System.Text.Json;

namespace AgenticMcpWorkflow.Common;

/// <summary>
/// Utility class for common operations across workflow tools
/// </summary>
public static class WorkflowUtilities
{
    /// <summary>
    /// Validates that a file exists and is readable
    /// </summary>
    public static bool ValidateFilePath(string filePath, out string errorMessage)
    {
        errorMessage = string.Empty;
        
        if (string.IsNullOrWhiteSpace(filePath))
        {
            errorMessage = "File path cannot be empty";
            return false;
        }
        
        if (!File.Exists(filePath))
        {
            errorMessage = $"File not found: {filePath}";
            return false;
        }
        
        try
        {
            using var _ = File.OpenRead(filePath);
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Cannot read file: {ex.Message}";
            return false;
        }
    }
    
    /// <summary>
    /// Creates a directory if it doesn't exist
    /// </summary>
    public static bool EnsureDirectoryExists(string directoryPath, out string errorMessage)
    {
        errorMessage = string.Empty;
        
        try
        {
            if (!Directory.Exists(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }
            return true;
        }
        catch (Exception ex)
        {
            errorMessage = $"Cannot create directory: {ex.Message}";
            return false;
        }
    }
    
    /// <summary>
    /// Serializes an object to JSON with proper formatting
    /// </summary>
    public static string SerializeToJson(object obj)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        
        return JsonSerializer.Serialize(obj, options);
    }
    
    /// <summary>
    /// Generates a unique workflow ID
    /// </summary>
    public static string GenerateWorkflowId()
    {
        return $"workflow_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}";
    }
}